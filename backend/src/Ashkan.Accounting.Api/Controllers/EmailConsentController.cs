using System.Net.Mail;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/email-management/consents")]
public sealed class EmailConsentController(AccountingDbContext db) : ControllerBase
{
    private async Task<(Guid UserId, bool IsAdmin)?> Access(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var uid) ||
            !await CompanyAccess.IsMemberAsync(db, uid, companyId, ct)) return null;
        return (uid, await CompanyAccess.IsCompanyAdminAsync(db, uid, companyId, ct));
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid companyId, [FromQuery] string? search = null,
        [FromQuery] string purpose = "Marketing", [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        page = Math.Clamp(page, 1, 100000); pageSize = Math.Clamp(pageSize, 1, 100);
        purpose = NormalizePurpose(purpose);
        var query = db.EmailConsents.AsNoTracking().Where(x => x.CompanyId == companyId && x.Purpose == purpose);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Email.Contains(search));
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.RecordedAtUtc).Skip((page-1)*pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.Email, purpose = x.Purpose, status = x.Status.ToString(),
                x.Source, x.ConsentVersion, x.EvidenceReference, x.RecordedAtUtc, x.WithdrawnAtUtc })
            .ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }

    [HttpPost("grant")]
    public async Task<IActionResult> Grant(Guid companyId, [FromBody] ConsentRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        if (!TryNormalize(request.Email, out var email) || !ValidMetadata(request))
            return BadRequest(new { message = "Email, source, consent version or evidence reference is invalid." });
        var purpose = NormalizePurpose(request.Purpose);
        var now = DateTime.UtcNow;
        var item = await db.EmailConsents.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Email == email && x.Purpose == purpose, ct);
        if (item is null)
        {
            item = new EmailConsent { CompanyId = companyId, Email = email, Purpose = purpose };
            db.EmailConsents.Add(item);
        }
        item.Status = EmailConsentStatus.Granted;
        item.Source = request.Source.Trim();
        item.ConsentVersion = request.ConsentVersion.Trim();
        item.EvidenceReference = Clean(request.EvidenceReference);
        item.RecordedAtUtc = now;
        item.WithdrawnAtUtc = null;
        db.EmailConsentAudits.Add(Audit(companyId,email,purpose,"Granted",item.Source,item.ConsentVersion,item.EvidenceReference));
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.Email, purpose, status = item.Status.ToString(), item.RecordedAtUtc });
    }

    [HttpPost("withdraw")]
    public async Task<IActionResult> Withdraw(Guid companyId, [FromBody] WithdrawConsentRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!TryNormalize(request.Email, out var email)) return BadRequest(new { message = "A valid email address is required." });
        var purpose = NormalizePurpose(request.Purpose);
        var item = await db.EmailConsents.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Email == email && x.Purpose == purpose, ct);
        if (item is null || item.Status == EmailConsentStatus.Withdrawn)
            return Ok(new { withdrawn = false, message = "No active consent was found." });

        // A member can withdraw only their own account email; CompanyAdmin can process a verified request.
        var userEmail = await db.Users.Where(x => x.Id == access.Value.UserId).Select(x => x.Email).SingleOrDefaultAsync(ct);
        if (!access.Value.IsAdmin && !string.Equals(userEmail, email, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        item.Status = EmailConsentStatus.Withdrawn;
        item.WithdrawnAtUtc = DateTime.UtcNow;
        db.EmailConsentAudits.Add(Audit(companyId,email,purpose,"Withdrawn",
            access.Value.IsAdmin ? "AdminRequest" : "SelfService",item.ConsentVersion,""));
        if (purpose == "Marketing" && !await db.EmailSuppressions.AnyAsync(x => x.CompanyId == companyId && x.Email == email, ct))
            db.EmailSuppressions.Add(new EmailSuppression { CompanyId = companyId, Email = email, Reason = "ConsentWithdrawal" });
        await db.SaveChangesAsync(ct);
        return Ok(new { withdrawn = true, item.Email, purpose, item.WithdrawnAtUtc });
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        var email = await db.Users.Where(x => x.Id == access.Value.UserId).Select(x => x.Email).SingleOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(email)) return Ok(Array.Empty<object>());
        var items = await db.EmailConsents.AsNoTracking().Where(x => x.CompanyId == companyId && x.Email == email.ToLower())
            .Select(x => new { x.Purpose, status = x.Status.ToString(), x.RecordedAtUtc, x.WithdrawnAtUtc, x.ConsentVersion })
            .ToListAsync(ct);
        return Ok(items);
    }

    private static EmailConsentAudit Audit(Guid company,string email,string purpose,string action,string source,string version,string? evidence) =>
        new() { CompanyId=company, Email=email, Purpose=purpose, Action=action, Source=source,
            ConsentVersion=version, EvidenceReference=evidence, OccurredAtUtc=DateTime.UtcNow };

    private static bool ValidMetadata(ConsentRequest r) =>
        !string.IsNullOrWhiteSpace(r.Source) && r.Source.Length <= 80 &&
        !string.IsNullOrWhiteSpace(r.ConsentVersion) && r.ConsentVersion.Length <= 80 &&
        (r.EvidenceReference?.Length ?? 0) <= 1000;

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string NormalizePurpose(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "Marketing" : value.Trim().ToLowerInvariant() switch
        { "marketing" => "Marketing", "transactional" => "Transactional", _ => "Marketing" };

    private static bool TryNormalize(string? value, out string email)
    {
        email = string.Empty;
        if (string.IsNullOrWhiteSpace(value) || value.Length > 254 || !MailAddress.TryCreate(value.Trim(), out var parsed)) return false;
        if (!string.Equals(parsed.Address, value.Trim(), StringComparison.OrdinalIgnoreCase)) return false;
        email = parsed.Address.ToLowerInvariant(); return true;
    }

    public sealed record ConsentRequest(string Email,string? Purpose,string Source,string ConsentVersion,string? EvidenceReference);
    public sealed record WithdrawConsentRequest(string Email,string? Purpose);
}
