using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/security-operations")]
public sealed class SecurityOperationsController(AccountingDbContext db) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private Task<bool> IsCompanyAdmin(Guid companyId, CancellationToken ct) =>
        db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId &&
            x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin", ct);

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(Guid companyId, [FromQuery] int days = 30, CancellationToken ct = default)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        days = Math.Clamp(days, 1, 90);
        var since = DateTime.UtcNow.AddDays(-days);
        var events = db.SecurityOperationsEvents.AsNoTracking().Where(x => x.CompanyId == companyId && x.OccurredAtUtc >= since);
        var logins = db.LoginSecurityEvents.AsNoTracking().Where(x => x.CompanyId == companyId && x.OccurredAtUtc >= since);
        var incidents = db.SecurityIncidents.AsNoTracking().Where(x => x.CompanyId == companyId);
        return Ok(new
        {
            days,
            accessDenials = await events.CountAsync(x => x.Outcome == "Denied", ct),
            highSeverityEvents = await events.CountAsync(x => x.Severity == "High" || x.Severity == "Critical", ct),
            failedLogins = await logins.CountAsync(x => x.Outcome == "Failed", ct),
            highRiskLogins = await logins.CountAsync(x => x.RiskScore >= 70, ct),
            openIncidents = await incidents.CountAsync(x => x.Status == "Open" || x.Status == "Investigating", ct),
            criticalIncidents = await incidents.CountAsync(x => x.Severity == "Critical" && x.Status != "Resolved", ct)
        });
    }


    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(Guid companyId, [FromQuery] int days = 30, CancellationToken ct = default)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        days = Math.Clamp(days, 1, 90);
        var since = DateTime.UtcNow.AddDays(-days);
        var events = db.SecurityOperationsEvents.AsNoTracking().Where(x => x.CompanyId == companyId && x.OccurredAtUtc >= since);
        var incidents = db.SecurityIncidents.AsNoTracking().Where(x => x.CompanyId == companyId);
        var runs = db.SecurityDetectionRuns.AsNoTracking().Where(x => x.CompanyId == companyId && x.StartedAtUtc >= since);
        var daily = await events.GroupBy(x => x.OccurredAtUtc.Date)
            .Select(g => new { date = g.Key, total = g.Count(), denied = g.Count(x => x.Outcome == "Denied"), detected = g.Count(x => x.Outcome == "Detected") })
            .OrderBy(x => x.date).ToListAsync(ct);
        var severity = await incidents.Where(x => x.Status != "Resolved").GroupBy(x => x.Severity)
            .Select(g => new { severity = g.Key, count = g.Count() }).ToListAsync(ct);
        return Ok(new {
            days,
            totals = new {
                events = await events.CountAsync(ct),
                denied = await events.CountAsync(x => x.Outcome == "Denied", ct),
                detected = await events.CountAsync(x => x.Outcome == "Detected", ct),
                openIncidents = await incidents.CountAsync(x => x.Status != "Resolved", ct),
                criticalIncidents = await incidents.CountAsync(x => x.Severity == "Critical" && x.Status != "Resolved", ct),
                detectionRuns = await runs.CountAsync(ct)
            },
            daily, severity,
            latestIncidents = await incidents.OrderByDescending(x => x.CreatedAtUtc).Take(8)
                .Select(x => new { x.Id, x.Title, x.Severity, x.Status, x.CreatedAtUtc }).ToListAsync(ct)
        });
    }



    [HttpPost("users/{targetUserId:guid}/revoke-sessions")]
    public async Task<IActionResult> RevokeUserSessions(Guid companyId, Guid targetUserId,
        RevokeCompanyUserSessionsRequest request, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        if (!request.Confirm) return BadRequest(new { message = "Explicit confirmation is required." });
        var isMember = await db.CompanyMemberships.AnyAsync(x => x.CompanyId == companyId &&
            x.UserId == targetUserId && x.IsActive && x.Company.IsActive, ct);
        if (!isMember) return NotFound();
        var now = DateTime.UtcNow;
        var query = db.RefreshTokens.Where(x => x.UserId == targetUserId && x.CompanyId == companyId && x.RevokedAtUtc == null);
        var revoked = await query.ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAtUtc, now), ct);
        db.SecurityOperationsEvents.Add(new SecurityOperationsEvent
        {
            CompanyId = companyId, UserId = UserId, OccurredAtUtc = now,
            Category = "Response", EventType = "CompanyUserSessionsRevoked",
            Severity = "High", Outcome = "Completed", RemoteIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
            RequestPath = HttpContext.Request.Path.Value,
            Details = $"Company administrator revoked {revoked} refresh session(s) for user {targetUserId}."
        });
        await db.SaveChangesAsync(ct);
        return Ok(new { targetUserId, revokedSessions = revoked, revokedAtUtc = now,
            note = "Existing access JWTs remain valid until their expiry; refresh sessions are revoked." });
    }

    [HttpGet("events")]
    public async Task<IActionResult> Events(Guid companyId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        [FromQuery] string? severity = null, CancellationToken ct = default)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.SecurityOperationsEvents.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (!string.IsNullOrWhiteSpace(severity)) query = query.Where(x => x.Severity == severity);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.OccurredAtUtc).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.OccurredAtUtc, x.Category, x.EventType, x.Severity, x.Outcome, x.RemoteIp, x.RequestPath, x.Details })
            .ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }

    [HttpGet("incidents")]
    public async Task<IActionResult> Incidents(Guid companyId, [FromQuery] string? status = null, CancellationToken ct = default)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        var query = db.SecurityIncidents.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).Take(200)
            .Select(x => new { x.Id, x.Title, x.Severity, x.Status, x.AssignedTo, x.ResolutionNote, x.CreatedAtUtc, x.UpdatedAtUtc, x.ResolvedAtUtc, x.DueAtUtc, x.FirstResponseAtUtc })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("incidents")]
    public async Task<IActionResult> CreateIncident(Guid companyId, CreateSecurityIncidentRequest request, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 200 ||
            !new[] { "Low", "Medium", "High", "Critical" }.Contains(request.Severity))
            return BadRequest(new { message = "A title (max 200 chars) and valid severity are required." });
        if (request.SourceEventId.HasValue)
        {
            var sourceExists = await db.SecurityOperationsEvents.AnyAsync(x => x.Id == request.SourceEventId && x.CompanyId == companyId, ct);
            if (!sourceExists) return BadRequest(new { message = "Source event was not found in this company." });
            var existing = await db.SecurityIncidents.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.SourceEventId == request.SourceEventId, ct);
            if (existing is not null) return Ok(new { existing.Id, existing.Status, duplicate = true });
        }
        var item = new SecurityIncident { CompanyId = companyId, SourceEventId = request.SourceEventId,
            Title = request.Title.Trim(), Severity = request.Severity, AssignedTo = request.AssignedTo?.Trim(),
            DueAtUtc = request.DueAtUtc };
        db.SecurityIncidents.Add(item); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Incidents), new { companyId }, new { item.Id, item.Status, item.CreatedAtUtc });
    }

    [HttpPatch("incidents/{incidentId:guid}")]
    public async Task<IActionResult> UpdateIncident(Guid companyId, Guid incidentId, UpdateSecurityIncidentRequest request, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        if (!new[] { "Open", "Investigating", "Resolved" }.Contains(request.Status))
            return BadRequest(new { message = "Status must be Open, Investigating, or Resolved." });
        var item = await db.SecurityIncidents.FirstOrDefaultAsync(x => x.Id == incidentId && x.CompanyId == companyId, ct);
        if (item is null) return NotFound();
        item.Status = request.Status; item.AssignedTo = request.AssignedTo?.Trim();
        item.ResolutionNote = request.ResolutionNote?.Trim();
        if (request.DueAtUtc.HasValue) item.DueAtUtc = request.DueAtUtc;
        if (request.Status == "Investigating" && item.FirstResponseAtUtc == null) item.FirstResponseAtUtc = DateTime.UtcNow;
        item.UpdatedAtUtc = DateTime.UtcNow;
        item.ResolvedAtUtc = request.Status == "Resolved" ? DateTime.UtcNow : null;
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.Status, item.AssignedTo, item.ResolutionNote, item.UpdatedAtUtc, item.ResolvedAtUtc, item.DueAtUtc, item.FirstResponseAtUtc });
    }

    [HttpGet("incidents/{incidentId:guid}/activities")]
    public async Task<IActionResult> IncidentActivities(Guid companyId, Guid incidentId, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        var exists = await db.SecurityIncidents.AnyAsync(x => x.CompanyId == companyId && x.Id == incidentId, ct);
        if (!exists) return NotFound();
        return Ok(await db.SecurityIncidentActivities.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IncidentId == incidentId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.ActivityType, x.Content, x.ActorUserId, x.CreatedAtUtc }).ToListAsync(ct));
    }

    [HttpPost("incidents/{incidentId:guid}/activities")]
    public async Task<IActionResult> AddIncidentActivity(Guid companyId, Guid incidentId,
        CreateSecurityIncidentActivityRequest request, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        if (!new[] { "Comment", "Evidence", "Decision" }.Contains(request.ActivityType) ||
            string.IsNullOrWhiteSpace(request.Content) || request.Content.Length > 4000)
            return BadRequest(new { message = "Activity type must be Comment, Evidence or Decision; content is required (max 4000)." });
        var incident = await db.SecurityIncidents.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == incidentId, ct);
        if (incident == null) return NotFound();
        var activity = new SecurityIncidentActivity { CompanyId = companyId, IncidentId = incidentId,
            ActorUserId = UserId, ActivityType = request.ActivityType, Content = request.Content.Trim() };
        db.SecurityIncidentActivities.Add(activity);
        db.SecurityOperationsEvents.Add(new SecurityOperationsEvent {
            CompanyId = companyId, UserId = UserId, OccurredAtUtc = DateTime.UtcNow,
            Category = "IncidentResponse", EventType = "IncidentActivityAdded",
            Severity = incident.Severity, Outcome = "Completed",
            RequestPath = HttpContext.Request.Path.Value, RemoteIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
            Details = $"Activity {request.ActivityType} added to incident {incidentId}."
        });
        incident.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { activity.Id, activity.ActivityType, activity.Content, activity.CreatedAtUtc });
    }

    [HttpGet("incident-sla/policy")]
    public async Task<IActionResult> GetIncidentSlaPolicy(Guid companyId, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        var policy = await db.SecurityIncidentSlaPolicies.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId, ct);
        return Ok(policy ?? new SecurityIncidentSlaPolicy { CompanyId = companyId });
    }

    [HttpPut("incident-sla/policy")]
    public async Task<IActionResult> SaveIncidentSlaPolicy(Guid companyId,
        SaveSecurityIncidentSlaPolicyRequest request, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        if (request.WarningLeadHours < 0 || request.WarningLeadHours > 168 ||
            request.EscalateAfterOverdueHours < 0 || request.EscalateAfterOverdueHours > 720)
            return BadRequest(new { message = "Warning lead must be 0-168 hours and escalation delay 0-720 hours." });
        var policy = await db.SecurityIncidentSlaPolicies.FirstOrDefaultAsync(x => x.CompanyId == companyId, ct);
        if (policy == null) { policy = new SecurityIncidentSlaPolicy { CompanyId = companyId }; db.SecurityIncidentSlaPolicies.Add(policy); }
        policy.WarningLeadHours = request.WarningLeadHours;
        policy.EscalateAfterOverdueHours = request.EscalateAfterOverdueHours;
        policy.NotifyCompanyAdmins = request.NotifyCompanyAdmins;
        policy.AutoEscalateSeverity = request.AutoEscalateSeverity;
        policy.UpdatedAtUtc = DateTime.UtcNow; policy.UpdatedByUserId = UserId;
        await db.SaveChangesAsync(ct);
        return Ok(policy);
    }

    [HttpGet("incident-sla/overview")]
    public async Task<IActionResult> IncidentSlaOverview(Guid companyId, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        var now = DateTime.UtcNow;
        var active = db.SecurityIncidents.AsNoTracking().Where(x => x.CompanyId == companyId && x.Status != "Resolved");
        return Ok(new
        {
            active = await active.CountAsync(ct),
            dueSoon = await active.CountAsync(x => x.DueAtUtc != null && x.DueAtUtc > now && x.DueAtUtc <= now.AddHours(24), ct),
            overdue = await active.CountAsync(x => x.DueAtUtc != null && x.DueAtUtc < now, ct),
            missingDueDate = await active.CountAsync(x => x.DueAtUtc == null, ct),
            responded = await active.CountAsync(x => x.FirstResponseAtUtc != null, ct)
        });
    }
}

public sealed record CreateSecurityIncidentRequest(string Title, string Severity, Guid? SourceEventId, string? AssignedTo, DateTime? DueAtUtc = null);
public sealed record UpdateSecurityIncidentRequest(string Status, string? AssignedTo, string? ResolutionNote, DateTime? DueAtUtc = null);

public sealed record RevokeCompanyUserSessionsRequest(bool Confirm);

public sealed record CreateSecurityIncidentActivityRequest(string ActivityType, string Content);

public sealed record SaveSecurityIncidentSlaPolicyRequest(int WarningLeadHours, int EscalateAfterOverdueHours, bool NotifyCompanyAdmins, bool AutoEscalateSeverity);
