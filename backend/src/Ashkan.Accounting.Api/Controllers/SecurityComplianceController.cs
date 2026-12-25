using System.Security.Claims;
using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/security-compliance")]
public sealed class SecurityComplianceController(AccountingDbContext db) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private Task<bool> IsCompanyAdmin(Guid companyId, CancellationToken ct) =>
        db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId &&
            x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin", ct);

    [HttpPost("evaluate")]
    public async Task<IActionResult> Evaluate(Guid companyId, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();

        var policy = await db.CompanyAccessPolicies.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId, ct);
        var adminCount = await db.CompanyMemberships.CountAsync(x =>
            x.CompanyId == companyId && x.IsActive && x.Role == "CompanyAdmin", ct);
        var openIncidents = await db.SecurityIncidents.CountAsync(x =>
            x.CompanyId == companyId && x.Status != "Resolved", ct);
        var criticalIncidents = await db.SecurityIncidents.CountAsync(x =>
            x.CompanyId == companyId && x.Status != "Resolved" && x.Severity == "Critical", ct);
        var failedLogins = await db.LoginSecurityEvents.CountAsync(x =>
            x.CompanyId == companyId && x.Outcome == "Failed" &&
            x.OccurredAtUtc >= DateTime.UtcNow.AddDays(-7), ct);
        var activeRules = await db.SecurityDetectionRules.CountAsync(x =>
            x.CompanyId == companyId && x.IsEnabled, ct);
        var recentDetectionRun = await db.SecurityDetectionRuns.AnyAsync(x =>
            x.CompanyId == companyId && x.StartedAtUtc >= DateTime.UtcNow.AddDays(-1), ct);
        var trustedDevices = await db.TrustedDevices.CountAsync(x =>
            x.RevokedAtUtc == null && x.ExpiresAtUtc > DateTime.UtcNow &&
            db.CompanyMemberships.Any(m => m.CompanyId == companyId && m.UserId == x.UserId && m.IsActive), ct);

        var checks = new List<(string Code, string Title, string Status, string Evidence, string Recommendation)>
        {
            ("ADMIN_MFA_POLICY", "Require MFA for administrators",
                policy?.RequireMfaForAdmins == true ? "Pass" : "Fail",
                policy?.RequireMfaForAdmins == true ? "Company policy requires MFA for administrators." : "The company policy does not require MFA for administrators.",
                "Enable the administrator MFA requirement in Access Governance."),
            ("IP_ALLOWLIST", "Network access restriction",
                !string.IsNullOrWhiteSpace(policy?.AllowedIpRangesJson) && policy.AllowedIpRangesJson != "[]" ? "Pass" : "Warning",
                string.IsNullOrWhiteSpace(policy?.AllowedIpRangesJson) || policy.AllowedIpRangesJson == "[]" ? "No IP allowlist is configured." : "An IP allowlist is configured.",
                "Review and maintain trusted corporate network ranges where operationally appropriate."),
            ("SESSION_POLICY", "Session lifetime controls",
                policy != null && policy.SessionIdleMinutes <= 60 && policy.MaximumSessionHours <= 12 ? "Pass" :
                policy == null ? "Fail" : "Warning",
                policy == null ? "No company access policy exists." : $"Idle timeout: {policy.SessionIdleMinutes} minutes; maximum session: {policy.MaximumSessionHours} hours.",
                "Configure a practical idle timeout and maximum session lifetime."),
            ("DETECTION_RULES", "Active threat detection rules",
                activeRules > 0 ? "Pass" : "Fail",
                $"{activeRules} enabled detection rule(s) found.",
                "Enable at least one suitable threat detection rule."),
            ("DETECTION_FRESHNESS", "Recent detection execution",
                recentDetectionRun ? "Pass" : "Warning",
                recentDetectionRun ? "A detection run was recorded in the last 24 hours." : "No detection run was recorded in the last 24 hours.",
                "Check the detection worker, enabled rules and scheduler health."),
            ("INCIDENT_BACKLOG", "Unresolved security incidents",
                criticalIncidents == 0 && openIncidents <= 5 ? "Pass" : criticalIncidents > 0 ? "Fail" : "Warning",
                $"{openIncidents} unresolved incident(s), including {criticalIncidents} critical.",
                "Triage critical incidents immediately and assign owners to the remaining backlog."),
            ("LOGIN_FAILURES", "Failed login activity",
                failedLogins < 20 ? "Pass" : failedLogins < 100 ? "Warning" : "Fail",
                $"{failedLogins} failed login event(s) recorded in the last 7 days.",
                "Review login intelligence for repeated sources and apply appropriate account protections."),
            ("ADMIN_MEMBERSHIP", "Administrator membership inventory",
                adminCount > 0 ? "Pass" : "Warning",
                $"{adminCount} active CompanyAdmin membership(s) found.",
                "Review administrator membership regularly and remove unnecessary privileges.")
        };

        var score = (int)Math.Round(checks.Sum(x => x.Status == "Pass" ? 100m : x.Status == "Warning" ? 50m : 0m) / checks.Count);
        var overall = checks.Any(x => x.Status == "Fail") ? "Fail" :
            checks.Any(x => x.Status == "Warning") ? "Warning" : "Pass";
        var evaluation = new SecurityComplianceEvaluation
        {
            CompanyId = companyId, EvaluatedByUserId = UserId, Score = score,
            OverallStatus = overall,
            Summary = $"Evaluated {checks.Count} internal security controls; {checks.Count(x => x.Status == "Pass")} passed, {checks.Count(x => x.Status == "Warning")} warnings, {checks.Count(x => x.Status == "Fail")} failed."
        };
        db.SecurityComplianceEvaluations.Add(evaluation);
        db.SecurityComplianceCheckResults.AddRange(checks.Select(x => new SecurityComplianceCheckResult
        {
            EvaluationId = evaluation.Id, CompanyId = companyId, CheckCode = x.Code,
            Title = x.Title, Status = x.Status, Evidence = x.Evidence, Recommendation = x.Recommendation
        }));
        await db.SaveChangesAsync(ct);
        return Ok(new { evaluation.Id, evaluation.EvaluatedAtUtc, evaluation.Score, evaluation.OverallStatus, evaluation.Summary,
            checks = checks.Select(x => new { code = x.Code, title = x.Title, status = x.Status, evidence = x.Evidence, recommendation = x.Recommendation }) });
    }

    [HttpGet("history")]
    public async Task<IActionResult> History(Guid companyId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.SecurityComplianceEvaluations.AsNoTracking().Where(x => x.CompanyId == companyId);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.EvaluatedAtUtc).Skip((page - 1) * pageSize)
            .Take(pageSize).Select(x => new { x.Id, x.EvaluatedAtUtc, x.Score, x.OverallStatus, x.Summary }).ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }

    [HttpGet("{evaluationId:guid}")]
    public async Task<IActionResult> Get(Guid companyId, Guid evaluationId, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        var evaluation = await db.SecurityComplianceEvaluations.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Id == evaluationId)
            .Select(x => new { x.Id, x.EvaluatedAtUtc, x.Score, x.OverallStatus, x.Summary })
            .FirstOrDefaultAsync(ct);
        if (evaluation == null) return NotFound();
        var checks = await db.SecurityComplianceCheckResults.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.EvaluationId == evaluationId)
            .OrderBy(x => x.CheckCode)
            .Select(x => new { x.CheckCode, x.Title, x.Status, x.Evidence, x.Recommendation }).ToListAsync(ct);
        return Ok(new { evaluation, checks });
    }
}
