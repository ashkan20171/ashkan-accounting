using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/data-retention")]
public sealed class DataRetentionController(AccountingDbContext db) : ControllerBase
{
    private async Task<Guid?> Admin(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct) ||
            !await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct)) return null;
        return userId;
    }

    [HttpGet("policies")]
    public async Task<IActionResult> Policies(Guid companyId, CancellationToken ct)
    {
        if (await Admin(companyId, ct) is null) return NotFound();
        return Ok(await db.DataRetentionPolicies.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.DataCategory).ToListAsync(ct));
    }

    [HttpPut("policies/{category}")]
    public async Task<IActionResult> SavePolicy(Guid companyId, string category,
        [FromBody] SaveRetentionPolicy request, CancellationToken ct)
    {
        var userId = await Admin(companyId, ct);
        if (userId is null) return NotFound();
        if (category != "EmailDelivery" || request.RetentionDays is < 30 or > 3650)
            return BadRequest(new { message = "Only EmailDelivery is supported in this phase; retention must be 30–3650 days." });
        var item = await db.DataRetentionPolicies.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.DataCategory == category, ct);
        if (item is null)
        {
            item = new DataRetentionPolicy { CompanyId = companyId, DataCategory = category };
            db.DataRetentionPolicies.Add(item);
        }
        item.RetentionDays = request.RetentionDays;
        item.AnonymizeAfterRetention = request.AnonymizeAfterRetention;
        item.IsEnabled = request.IsEnabled;
        item.UpdatedAtUtc = DateTime.UtcNow;
        item.UpdatedByUserId = userId.Value;
        await db.SaveChangesAsync(ct);
        return Ok(item);
    }

    [HttpGet("preview")]
    public async Task<IActionResult> Preview(Guid companyId, CancellationToken ct)
    {
        if (await Admin(companyId, ct) is null) return NotFound();
        var policy = await db.DataRetentionPolicies.AsNoTracking().SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.DataCategory == "EmailDelivery", ct);
        var days = policy?.RetentionDays ?? 365;
        var cutoff = DateTime.UtcNow.AddDays(-days);
        var count = await db.EmailDeliveries.CountAsync(x => x.CompanyId == companyId &&
            x.CreatedAtUtc < cutoff && x.Recipient != "[ANONYMIZED]", ct);
        return Ok(new { category = "EmailDelivery", policyExists = policy is not null,
            retentionDays = days, enabled = policy?.IsEnabled ?? false,
            anonymizationEnabled = policy?.AnonymizeAfterRetention ?? false,
            cutoffUtc = cutoff, eligibleRecords = count,
            message = "Preview only. No data has been changed." });
    }

    [HttpPost("execute")]
    public IActionResult Execute(Guid companyId, [FromBody] ExecuteRetentionRequest request, CancellationToken ct)
        => Conflict(new { message = "Direct anonymization is disabled. Create a dual-control approval in privacy-security first." });

    [HttpGet("executions")]
    public async Task<IActionResult> Executions(Guid companyId, CancellationToken ct)
    {
        if (await Admin(companyId, ct) is null) return NotFound();
        return Ok(await db.DataRetentionExecutions.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.ExecutedAtUtc).Take(100).ToListAsync(ct));
    }

    public sealed record SaveRetentionPolicy(int RetentionDays, bool AnonymizeAfterRetention, bool IsEnabled);
    public sealed record ExecuteRetentionRequest(string Confirmation);
}
