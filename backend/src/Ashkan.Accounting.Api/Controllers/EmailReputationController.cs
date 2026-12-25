using System.Net.Mail;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/email-management")]
public sealed class EmailReputationController(AccountingDbContext db) : ControllerBase
{
    private async Task<bool> IsAdmin(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return false;
        return await CompanyAccess.IsMemberAsync(db, userId, companyId, ct) &&
               await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct);
    }

    [HttpGet("reputation")]
    public async Task<IActionResult> Reputation(Guid companyId, [FromQuery] int days = 30, CancellationToken ct = default)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        days = Math.Clamp(days, 1, 90);
        var from = DateTime.UtcNow.AddDays(-days);
        var query = db.EmailDeliveries.AsNoTracking().Where(x => x.CompanyId == companyId && x.CreatedAtUtc >= from);
        var total = await query.CountAsync(ct);
        var delivered = await query.CountAsync(x => x.Status == EmailDeliveryStatus.Delivered, ct);
        var hard = await query.CountAsync(x => x.Status == EmailDeliveryStatus.Bounced, ct);
        var soft = await query.CountAsync(x => x.Status == EmailDeliveryStatus.SoftBounced, ct);
        var complaints = await query.CountAsync(x => x.Status == EmailDeliveryStatus.Complained, ct);
        var terminal = delivered + hard + soft + complaints + await query.CountAsync(x => x.Status == EmailDeliveryStatus.Failed, ct);
        double rate(int value) => terminal == 0 ? 0 : Math.Round(value * 100d / terminal, 2);

        var hardRate = rate(hard);
        var complaintRate = rate(complaints);
        var deliveryRate = rate(delivered);
        var score = terminal == 0 ? 100 : Math.Clamp((int)Math.Round(100 - hardRate * 5 - complaintRate * 25 - rate(soft) * 1.5 - (100-deliveryRate)*0.25), 0, 100);
        var suppressions = await db.EmailSuppressions.AsNoTracking().CountAsync(x => x.CompanyId == companyId, ct);
        var allowlisted = await db.EmailAllowlists.AsNoTracking().CountAsync(x => x.CompanyId == companyId, ct);
        var alerts = new List<object>();
        if (complaintRate >= 0.3) alerts.Add(new { level = "critical", code = "HIGH_COMPLAINT_RATE", message = "Complaint rate is at or above 0.30%." });
        else if (complaintRate >= 0.1) alerts.Add(new { level = "warning", code = "ELEVATED_COMPLAINT_RATE", message = "Complaint rate is elevated (0.10%+)." });
        if (hardRate >= 2) alerts.Add(new { level = "critical", code = "HIGH_HARD_BOUNCE_RATE", message = "Hard bounce rate is at or above 2%." });
        else if (hardRate >= 1) alerts.Add(new { level = "warning", code = "ELEVATED_HARD_BOUNCE_RATE", message = "Hard bounce rate is elevated (1%+)." });
        return Ok(new { periodDays = days, score, band = score >= 90 ? "Healthy" : score >= 75 ? "Watch" : "AtRisk",
            totals = new { total, terminal, delivered, hardBounce = hard, softBounce = soft, complaints, deliveryRatePercent = deliveryRate, hardBounceRatePercent = hardRate, complaintRatePercent = complaintRate, suppressions, allowlisted },
            alerts, calculatedAtUtc = DateTime.UtcNow });
    }

    [HttpGet("suppressions")]
    public async Task<IActionResult> Suppressions(Guid companyId, [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        page = Math.Clamp(page, 1, 100000); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.EmailSuppressions.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Email.Contains(search));
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).Skip((page-1)*pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.Email, x.Reason, x.CreatedAtUtc }).ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }

    [HttpPost("suppressions")]
    public async Task<IActionResult> AddSuppression(Guid companyId, [FromBody] EmailAddressRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        if (!TryNormalize(request.Email, out var email)) return BadRequest(new { message = "A valid email address is required." });
        if (await db.EmailSuppressions.AnyAsync(x => x.CompanyId == companyId && x.Email == email, ct))
            return Conflict(new { message = "This address is already suppressed." });
        var item = new EmailSuppression { CompanyId = companyId, Email = email, Reason = "Manual" };
        db.EmailSuppressions.Add(item); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Suppressions), new { companyId }, new { item.Id, item.Email, item.Reason, item.CreatedAtUtc });
    }

    [HttpDelete("suppressions/{id:guid}")]
    public async Task<IActionResult> RemoveSuppression(Guid companyId, Guid id, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        var item = await db.EmailSuppressions.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.Reason is "HardBounce" or "Complaint")
            return Conflict(new { message = "Provider reputation suppressions cannot be removed manually. Resolve the provider event or use the provider's verified recovery process." });
        db.EmailSuppressions.Remove(item); await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("allowlist")]
    public async Task<IActionResult> Allowlists(Guid companyId, [FromQuery] string? search = null, CancellationToken ct = default)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        var query = db.EmailAllowlists.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Email.Contains(search));
        var items = await query.OrderBy(x => x.Email).Take(500).Select(x => new { x.Id, x.Email, x.Note, x.CreatedAtUtc }).ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("allowlist")]
    public async Task<IActionResult> AddAllowlist(Guid companyId, [FromBody] EmailAllowlistRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        if (!TryNormalize(request.Email, out var email)) return BadRequest(new { message = "A valid email address is required." });
        if (await db.EmailAllowlists.AnyAsync(x => x.CompanyId == companyId && x.Email == email, ct))
            return Conflict(new { message = "This address is already allowlisted." });
        if (await db.EmailSuppressions.AnyAsync(x => x.CompanyId == companyId && x.Email == email, ct))
            return Conflict(new { message = "Suppressed addresses cannot be allowlisted. Resolve suppression first." });
        var item = new EmailAllowlist { CompanyId = companyId, Email = email, Note = (request.Note ?? string.Empty).Trim() };
        if (item.Note.Length > 160) return BadRequest(new { message = "Note cannot exceed 160 characters." });
        db.EmailAllowlists.Add(item); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Allowlists), new { companyId }, new { item.Id, item.Email, item.Note, item.CreatedAtUtc });
    }

    [HttpDelete("allowlist/{id:guid}")]
    public async Task<IActionResult> RemoveAllowlist(Guid companyId, Guid id, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return NotFound();
        var item = await db.EmailAllowlists.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (item is null) return NotFound();
        db.EmailAllowlists.Remove(item); await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static bool TryNormalize(string? value, out string email)
    {
        email = string.Empty;
        if (string.IsNullOrWhiteSpace(value) || value.Length > 254 || !MailAddress.TryCreate(value.Trim(), out var parsed)) return false;
        if (!string.Equals(parsed.Address, value.Trim(), StringComparison.OrdinalIgnoreCase)) return false;
        email = parsed.Address.ToLowerInvariant();
        return true;
    }

    public sealed record EmailAddressRequest(string Email);
    public sealed record EmailAllowlistRequest(string Email, string? Note);
}
