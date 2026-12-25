using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/security-risk")]
public sealed class SecurityRiskController(AccountingDbContext db) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private Task<bool> IsAdmin(Guid companyId, CancellationToken ct) =>
        db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId &&
            x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin", ct);

    [HttpGet("policy")]
    public async Task<IActionResult> GetPolicy(Guid companyId, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var policy = await db.SecurityRiskPolicies.AsNoTracking().FirstOrDefaultAsync(x => x.CompanyId == companyId, ct);
        return Ok(policy ?? new SecurityRiskPolicy { CompanyId = companyId });
    }

    [HttpPut("policy")]
    public async Task<IActionResult> SavePolicy(Guid companyId, SaveSecurityRiskPolicyRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (request.FailedLoginWarningThreshold < 1 || request.FailedLoginCriticalThreshold <= request.FailedLoginWarningThreshold ||
            request.FailedLoginCriticalThreshold > 10000 || request.OpenIncidentWarningThreshold < 1 ||
            request.OpenIncidentWarningThreshold > 500 || request.CriticalIncidentEscalationThreshold < 1 ||
            request.CriticalIncidentEscalationThreshold > 100 || request.HighRiskLoginThreshold < 1 ||
            request.HighRiskLoginThreshold > 1000)
            return BadRequest(new { message = "Invalid risk thresholds. Critical failed-login threshold must exceed the warning threshold." });

        var policy = await db.SecurityRiskPolicies.FirstOrDefaultAsync(x => x.CompanyId == companyId, ct);
        if (policy == null) { policy = new SecurityRiskPolicy { CompanyId = companyId }; db.SecurityRiskPolicies.Add(policy); }
        policy.FailedLoginWarningThreshold = request.FailedLoginWarningThreshold;
        policy.FailedLoginCriticalThreshold = request.FailedLoginCriticalThreshold;
        policy.OpenIncidentWarningThreshold = request.OpenIncidentWarningThreshold;
        policy.CriticalIncidentEscalationThreshold = request.CriticalIncidentEscalationThreshold;
        policy.HighRiskLoginThreshold = request.HighRiskLoginThreshold;
        policy.CreateIncidentForCriticalSignals = request.CreateIncidentForCriticalSignals;
        policy.UpdatedAtUtc = DateTime.UtcNow; policy.UpdatedByUserId = UserId;
        await db.SaveChangesAsync(ct);
        return Ok(policy);
    }

    [HttpGet("assessment")]
    public async Task<IActionResult> Assessment(Guid companyId, [FromQuery] int days = 7, CancellationToken ct = default)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        days = Math.Clamp(days, 1, 90);
        var since = DateTime.UtcNow.AddDays(-days);
        var policy = await db.SecurityRiskPolicies.AsNoTracking().FirstOrDefaultAsync(x => x.CompanyId == companyId, ct)
            ?? new SecurityRiskPolicy { CompanyId = companyId };
        var failed = await db.LoginSecurityEvents.CountAsync(x => x.CompanyId == companyId && x.Outcome == "Failed" && x.OccurredAtUtc >= since, ct);
        var highRisk = await db.LoginSecurityEvents.CountAsync(x => x.CompanyId == companyId && x.RiskScore >= 70 && x.OccurredAtUtc >= since, ct);
        var open = await db.SecurityIncidents.CountAsync(x => x.CompanyId == companyId && x.Status != "Resolved", ct);
        var critical = await db.SecurityIncidents.CountAsync(x => x.CompanyId == companyId && x.Status != "Resolved" && x.Severity == "Critical", ct);
        var highSeverityEvents = await db.SecurityOperationsEvents.CountAsync(x => x.CompanyId == companyId &&
            x.OccurredAtUtc >= since && (x.Severity == "High" || x.Severity == "Critical"), ct);

        var findings = new List<object>();
        var riskPoints = 0;
        if (failed >= policy.FailedLoginCriticalThreshold) { riskPoints += 35; findings.Add(new { code="FAILED_LOGIN_CRITICAL", severity="Critical", count=failed, message="Failed login volume exceeded the critical threshold." }); }
        else if (failed >= policy.FailedLoginWarningThreshold) { riskPoints += 15; findings.Add(new { code="FAILED_LOGIN_WARNING", severity="High", count=failed, message="Failed login volume exceeded the warning threshold." }); }
        if (highRisk >= policy.HighRiskLoginThreshold) { riskPoints += 20; findings.Add(new { code="HIGH_RISK_LOGIN", severity="High", count=highRisk, message="High-risk login events exceeded the configured threshold." }); }
        if (critical >= policy.CriticalIncidentEscalationThreshold) { riskPoints += 35; findings.Add(new { code="CRITICAL_INCIDENTS", severity="Critical", count=critical, message="Unresolved critical incidents require immediate review." }); }
        if (open >= policy.OpenIncidentWarningThreshold) { riskPoints += 15; findings.Add(new { code="INCIDENT_BACKLOG", severity="Medium", count=open, message="Open incident backlog exceeded the warning threshold." }); }
        if (highSeverityEvents >= 10) { riskPoints += 10; findings.Add(new { code="HIGH_SEVERITY_EVENTS", severity="Medium", count=highSeverityEvents, message="High-severity security events are elevated." }); }
        var score = Math.Min(100, riskPoints);
        var level = score >= 70 ? "Critical" : score >= 40 ? "High" : score >= 15 ? "Medium" : "Low";
        return Ok(new { days, evaluatedAtUtc=DateTime.UtcNow, riskScore=score, riskLevel=level,
            metrics=new { failedLogins=failed, highRiskLogins=highRisk, openIncidents=open, criticalIncidents=critical, highSeverityEvents },
            thresholds=new { policy.FailedLoginWarningThreshold, policy.FailedLoginCriticalThreshold, policy.OpenIncidentWarningThreshold, policy.CriticalIncidentEscalationThreshold, policy.HighRiskLoginThreshold },
            findings });
    }

    [HttpPost("incidents/{incidentId:guid}/actions")]
    public async Task<IActionResult> RecordAction(Guid companyId, Guid incidentId, RecordSecurityResponseActionRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var allowed = new[] { "Acknowledge", "Escalate", "AssignForReview", "ContainmentRecommended", "ResolutionReview" };
        if (!allowed.Contains(request.ActionType) || string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Length > 1200)
            return BadRequest(new { message = "Unsupported action type or invalid notes." });
        var incident = await db.SecurityIncidents.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == incidentId, ct);
        if (incident == null) return NotFound();
        if (incident.Status == "Resolved" && request.ActionType != "ResolutionReview")
            return Conflict(new { message = "A resolved incident cannot receive a new operational action." });

        var action = new SecurityResponseAction { CompanyId=companyId, IncidentId=incidentId,
            PerformedByUserId=UserId, ActionType=request.ActionType, Notes=request.Notes.Trim() };
        db.SecurityResponseActions.Add(action);
        if (request.ActionType == "Escalate") incident.Severity = "Critical";
        if (request.ActionType == "Acknowledge" && incident.Status == "Open") incident.Status = "Investigating";
        incident.UpdatedAtUtc = DateTime.UtcNow;
        db.SecurityOperationsEvents.Add(new SecurityOperationsEvent {
            CompanyId=companyId, UserId=UserId, OccurredAtUtc=DateTime.UtcNow,
            Category="IncidentResponse", EventType="SecurityIncidentActionRecorded",
            Severity=request.ActionType=="Escalate"?"Critical":"Medium", Outcome="Completed",
            RequestPath=HttpContext.Request.Path.Value, RemoteIp=HttpContext.Connection.RemoteIpAddress?.ToString(),
            Details=$"Action {request.ActionType} recorded for incident {incidentId}."
        });
        await db.SaveChangesAsync(ct);
        return Ok(new { action.Id, action.IncidentId, action.ActionType, action.Notes, action.PerformedAtUtc, incident.Status, incident.Severity });
    }

    [HttpGet("incidents/{incidentId:guid}/actions")]
    public async Task<IActionResult> Actions(Guid companyId, Guid incidentId, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var exists = await db.SecurityIncidents.AnyAsync(x => x.CompanyId == companyId && x.Id == incidentId, ct);
        if (!exists) return NotFound();
        return Ok(await db.SecurityResponseActions.AsNoTracking().Where(x => x.CompanyId == companyId && x.IncidentId == incidentId)
            .OrderByDescending(x => x.PerformedAtUtc).Select(x => new { x.Id, x.ActionType, x.Notes, x.PerformedAtUtc, x.PerformedByUserId }).ToListAsync(ct));
    }
}

public sealed record SaveSecurityRiskPolicyRequest(int FailedLoginWarningThreshold, int FailedLoginCriticalThreshold,
    int OpenIncidentWarningThreshold, int CriticalIncidentEscalationThreshold, int HighRiskLoginThreshold,
    bool CreateIncidentForCriticalSignals);
public sealed record RecordSecurityResponseActionRequest(string ActionType, string Notes);
