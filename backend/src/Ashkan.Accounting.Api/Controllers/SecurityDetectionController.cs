using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/security-detection")]
public sealed class SecurityDetectionController(AccountingDbContext db) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private Task<bool> IsAdmin(Guid companyId, CancellationToken ct) =>
        db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId &&
            x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin", ct);

    [HttpGet("rules")]
    public async Task<IActionResult> Rules(Guid companyId, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        return Ok(await db.SecurityDetectionRules.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Name).ToListAsync(ct));
    }

    [HttpPost("rules")]
    public async Task<IActionResult> CreateRule(Guid companyId, CreateDetectionRuleRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 160 ||
            request.RuleType != "FailedLoginBurst" || request.Threshold < 3 || request.Threshold > 100 ||
            request.WindowMinutes < 1 || request.WindowMinutes > 1440 ||
            !new[] { "Low", "Medium", "High", "Critical" }.Contains(request.Severity))
            return BadRequest(new { message = "Invalid rule. Supported type: FailedLoginBurst; threshold 3-100; window 1-1440 minutes." });
        var item = new SecurityDetectionRule { CompanyId = companyId, Name = request.Name.Trim(),
            RuleType = request.RuleType, Threshold = request.Threshold, WindowMinutes = request.WindowMinutes,
            Severity = request.Severity, IsEnabled = request.IsEnabled };
        db.SecurityDetectionRules.Add(item); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Rules), new { companyId }, item);
    }

    [HttpPatch("rules/{ruleId:guid}")]
    public async Task<IActionResult> ToggleRule(Guid companyId, Guid ruleId, ToggleDetectionRuleRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var rule = await db.SecurityDetectionRules.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == ruleId, ct);
        if (rule is null) return NotFound();
        rule.IsEnabled = request.IsEnabled; rule.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { rule.Id, rule.IsEnabled, rule.UpdatedAtUtc });
    }

    [HttpPost("evaluate")]
    public async Task<IActionResult> Evaluate(Guid companyId, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var rules = await db.SecurityDetectionRules.Where(x => x.CompanyId == companyId && x.IsEnabled).ToListAsync(ct);
        var results = new List<object>();
        foreach (var rule in rules)
        {
            var started = DateTime.UtcNow;
            var since = started.AddMinutes(-rule.WindowMinutes);
            var failed = await db.LoginSecurityEvents.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.Outcome == "Failed" &&
                    x.OccurredAtUtc >= since && x.IpAddress != null)
                .GroupBy(x => x.IpAddress!)
                .Select(g => new { Ip = g.Key, Count = g.Count(), Latest = g.Max(x => x.OccurredAtUtc) })
                .Where(x => x.Count >= rule.Threshold).ToListAsync(ct);

            var created = 0;
            foreach (var signal in failed)
            {
                var source = new SecurityOperationsEvent
                {
                    CompanyId = companyId, OccurredAtUtc = started, Category = "ThreatDetection",
                    EventType = "FailedLoginBurstDetected", Severity = rule.Severity,
                    Outcome = "Detected", RemoteIp = signal.Ip,
                    Details = $"Rule '{rule.Name}' detected {signal.Count} failed logins in {rule.WindowMinutes} minutes."
                };
                db.SecurityOperationsEvents.Add(source);
                await db.SaveChangesAsync(ct);

                var existing = await db.SecurityIncidents.AnyAsync(x => x.CompanyId == companyId &&
                    x.SourceEventId == source.Id, ct);
                if (!existing)
                {
                    db.SecurityIncidents.Add(new SecurityIncident
                    {
                        CompanyId = companyId, SourceEventId = source.Id,
                        Title = $"Repeated failed logins from {signal.Ip}",
                        Severity = rule.Severity, Status = "Open"
                    });
                    created++;
                }
            }

            var run = new SecurityDetectionRun
            {
                CompanyId = companyId, RuleId = rule.Id, StartedAtUtc = started,
                SignalsDetected = failed.Count, IncidentsCreated = created,
                Summary = $"Evaluated {rule.Name}; detected {failed.Count} source IP signal(s)."
            };
            db.SecurityDetectionRuns.Add(run);
            await db.SaveChangesAsync(ct);
            results.Add(new { rule.Id, rule.Name, signalsDetected = failed.Count, incidentsCreated = created, run.Id });
        }
        return Ok(new { evaluatedRules = rules.Count, results, evaluatedAtUtc = DateTime.UtcNow });
    }

    [HttpGet("runs")]
    public async Task<IActionResult> Runs(Guid companyId, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        return Ok(await db.SecurityDetectionRuns.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.StartedAtUtc).Take(100)
            .Select(x => new { x.Id, x.RuleId, x.StartedAtUtc, x.SignalsDetected, x.IncidentsCreated, x.Status, x.Summary })
            .ToListAsync(ct));
    }
}

public sealed record CreateDetectionRuleRequest(string Name, string RuleType, int Threshold, int WindowMinutes, string Severity, bool IsEnabled);
public sealed record ToggleDetectionRuleRequest(bool IsEnabled);
