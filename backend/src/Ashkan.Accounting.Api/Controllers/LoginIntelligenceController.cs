using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/account/login-intelligence")]
public sealed class LoginIntelligenceController(AccountingDbContext db) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("overview")]
    public async Task<IActionResult> Overview([FromQuery] int days = 30, CancellationToken ct = default)
    {
        days = Math.Clamp(days, 1, 90);
        var since = DateTime.UtcNow.AddDays(-days);
        var id = UserId;
        var rows = db.LoginSecurityEvents.AsNoTracking().Where(x => x.UserId == id && x.OccurredAtUtc >= since);
        var total = await rows.CountAsync(ct);
        var failed = await rows.CountAsync(x => x.Outcome == "Failed", ct);
        var successful = await rows.CountAsync(x => x.Outcome == "Succeeded", ct);
        var newIp = await rows.CountAsync(x => x.IsNewIp, ct);
        var highRisk = await rows.CountAsync(x => x.RiskScore >= 60, ct);
        var latest = await rows.OrderByDescending(x => x.OccurredAtUtc).Select(x => new {
            x.Id, x.OccurredAtUtc, x.Outcome, x.Reason, x.IpAddress, x.UserAgent, x.RiskScore, x.IsNewIp
        }).Take(8).ToListAsync(ct);
        return Ok(new { days, total, failed, successful, newIp, highRisk, latest });
    }

    [HttpGet("events")]
    public async Task<IActionResult> Events([FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] int days = 30, [FromQuery] string? outcome = null, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100); days = Math.Clamp(days, 1, 90);
        var query = db.LoginSecurityEvents.AsNoTracking()
            .Where(x => x.UserId == UserId && x.OccurredAtUtc >= DateTime.UtcNow.AddDays(-days));
        if (!string.IsNullOrWhiteSpace(outcome)) query = query.Where(x => x.Outcome == outcome);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.OccurredAtUtc).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.OccurredAtUtc, x.Outcome, x.Reason, x.IpAddress, x.UserAgent, x.RiskScore, x.IsNewIp })
            .ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }
}
