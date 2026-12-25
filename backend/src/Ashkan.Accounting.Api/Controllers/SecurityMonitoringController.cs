using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/security-monitoring")]
public sealed class SecurityMonitoringController(AccountingDbContext db) : ControllerBase
{
    private async Task<bool> IsAdmin(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return false;
        return await CompanyAccess.IsMemberAsync(db, userId, companyId, ct) && await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct);
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(Guid companyId, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        var since = DateTime.UtcNow.AddDays(-30);
        var approvals = await db.SensitiveOperationApprovals.AsNoTracking().Where(x => x.CompanyId == companyId && x.RequestedAtUtc >= since).ToListAsync(ct);
        var audit = await db.SensitiveOperationAudits.AsNoTracking().Where(x => x.CompanyId == companyId && x.OccurredAtUtc >= since).ToListAsync(ct);
        var alerts = BuildAlerts(approvals, audit);
        return Ok(new { periodDays = 30, generatedAtUtc = DateTime.UtcNow, totalEvents = audit.Count, pendingApprovals = approvals.Count(x => x.Status == "Pending"), executedOperations = approvals.Count(x => x.Status == "Executed"), rejectedRequests = approvals.Count(x => x.Status == "Rejected"), highRiskAlerts = alerts.Count(x => x.Severity == "High"), mediumRiskAlerts = alerts.Count(x => x.Severity == "Medium"), alerts });
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> Alerts(Guid companyId, [FromQuery] int days = 30, CancellationToken ct = default)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        days = Math.Clamp(days, 1, 90);
        var since = DateTime.UtcNow.AddDays(-days);
        var approvals = await db.SensitiveOperationApprovals.AsNoTracking().Where(x => x.CompanyId == companyId && x.RequestedAtUtc >= since).ToListAsync(ct);
        var audit = await db.SensitiveOperationAudits.AsNoTracking().Where(x => x.CompanyId == companyId && x.OccurredAtUtc >= since).ToListAsync(ct);
        return Ok(BuildAlerts(approvals, audit));
    }

    [HttpGet("events")]
    public async Task<IActionResult> Events(Guid companyId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 10, 100);
        var query = db.SensitiveOperationAudits.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.OccurredAtUtc);
        var total = await query.CountAsync(ct);
        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Ok(new { page, pageSize, total, items = rows });
    }

    private static IReadOnlyList<RiskAlert> BuildAlerts(List<SensitiveOperationApproval> approvals, List<SensitiveOperationAudit> audit)
    {
        var result = new List<RiskAlert>();
        var now = DateTime.UtcNow;
        var rejected = approvals.Count(x => x.Status == "Rejected" && x.RejectedAtUtc >= now.AddDays(-7));
        if (rejected >= 3) result.Add(new("RepeatedRejections", "Medium", "Repeated sensitive-operation rejections", $"{rejected} requests were rejected in the last 7 days.", rejected, now));
        var expiredPending = approvals.Count(x => x.Status == "Pending" && x.ExpiresAtUtc <= now);
        if (expiredPending > 0) result.Add(new("ExpiredPendingApprovals", "Medium", "Expired approvals remain pending", $"{expiredPending} pending requests have passed their expiry time.", expiredPending, now));
        var rapidExecutions = approvals.Count(x => x.Status == "Executed" && x.ExecutedAtUtc >= now.AddHours(-24));
        if (rapidExecutions >= 5) result.Add(new("ExecutionBurst", "High", "Unusual sensitive-operation volume", $"{rapidExecutions} sensitive operations were executed in 24 hours.", rapidExecutions, now));
        var recentRejectAudit = audit.Count(x => x.EventType == "Rejected" && x.OccurredAtUtc >= now.AddHours(-24));
        if (recentRejectAudit >= 5) result.Add(new("RejectionBurst", "High", "High volume of rejected sensitive requests", $"{recentRejectAudit} rejections were recorded in 24 hours.", recentRejectAudit, now));
        if (result.Count == 0) result.Add(new("NoThresholdsTriggered", "Info", "No configured risk thresholds triggered", "No threshold-based alert was detected for the selected period. This is not a guarantee that the environment is secure.", 0, now));
        return result.OrderByDescending(x => x.Severity == "High" ? 3 : x.Severity == "Medium" ? 2 : 1).ToArray();
    }
    private sealed record RiskAlert(string Code, string Severity, string Title, string Description, int SignalCount, DateTime EvaluatedAtUtc);
}
