using System.Net.Mail;
using System.Text.RegularExpressions;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/email-management")]
public sealed class EmailManagementController(AccountingDbContext db) : ControllerBase
{
    private static readonly Regex TokenPattern = new(@"\\{\\{([a-zA-Z][a-zA-Z0-9_]*)\\}\\}", RegexOptions.Compiled);
    private static readonly HashSet<string> AllowedTokens = new(StringComparer.Ordinal)
        { "displayName", "companyName", "period", "actionUrl" };

    private async Task<(Guid UserId, bool IsAdmin)?> Access(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var uid) ||
            !await CompanyAccess.IsMemberAsync(db, uid, companyId, ct)) return null;
        return (uid, await CompanyAccess.IsCompanyAdminAsync(db, uid, companyId, ct));
    }

    [HttpGet("templates")]
    public async Task<IActionResult> Templates(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        return Ok(await db.ManagedEmailTemplates.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Key).ThenBy(x => x.Language).ToListAsync(ct));
    }

    [HttpPost("templates")]
    public async Task<IActionResult> CreateTemplate(Guid companyId, EmailTemplateRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Key) || request.Key.Length > 100 ||
            string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 160 ||
            request.Language is not ("fa" or "en") ||
            string.IsNullOrWhiteSpace(request.SubjectTemplate) || request.SubjectTemplate.Length > 250 ||
            string.IsNullOrWhiteSpace(request.BodyTemplate) || request.BodyTemplate.Length > 12000 ||
            !TokensAreAllowed(request.SubjectTemplate + " " + request.BodyTemplate))
            return BadRequest(new { message = "Template is invalid. Supported placeholders: displayName, companyName, period, actionUrl." });

        var key = request.Key.Trim();
        if (await db.ManagedEmailTemplates.AnyAsync(x => x.CompanyId == companyId &&
            x.Key == key && x.Language == request.Language, ct))
            return Conflict(new { message = "A template with this key and language already exists." });

        var row = new ManagedEmailTemplate { CompanyId = companyId, Key = key, Name = request.Name.Trim(),
            Language = request.Language, SubjectTemplate = request.SubjectTemplate.Trim(),
            BodyTemplate = request.BodyTemplate.Trim() };
        db.ManagedEmailTemplates.Add(row);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Templates), new { companyId }, row);
    }

    [HttpPatch("templates/{id:guid}/enabled")]
    public async Task<IActionResult> SetTemplateEnabled(Guid companyId, Guid id, [FromBody] bool enabled, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        var row = await db.ManagedEmailTemplates.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (row is null) return NotFound();
        row.IsEnabled = enabled; row.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { row.Id, row.IsEnabled });
    }

    [HttpPost("templates/preview")]
    public async Task<IActionResult> Preview(Guid companyId, EmailTemplatePreviewRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (string.IsNullOrWhiteSpace(request.SubjectTemplate) || string.IsNullOrWhiteSpace(request.BodyTemplate) ||
            !TokensAreAllowed(request.SubjectTemplate + " " + request.BodyTemplate))
            return BadRequest(new { message = "Template content or placeholders are invalid." });
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["displayName"] = request.SampleDisplayName ?? "Sample User",
            ["companyName"] = request.SampleCompanyName ?? "Sample Company",
            ["period"] = request.SamplePeriod ?? "2026",
            ["actionUrl"] = request.SampleActionUrl ?? "https://example.invalid/action"
        };
        var subject = ReplaceTokens(request.SubjectTemplate, values);
        var body = ReplaceTokens(request.BodyTemplate, values);
        return Ok(new { subject, body, language = request.Language is "fa" or "en" ? request.Language : "en",
            direction = request.Language == "fa" ? "rtl" : "ltr" });
    }

    [HttpPost("suppressions")]
    public async Task<IActionResult> Suppress(Guid companyId, SuppressionRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        if (!MailAddress.TryCreate(request.Email, out var parsed) ||
            request.Reason is not ("UserRequest" or "HardBounce" or "Complaint" or "Administrative"))
            return BadRequest(new { message = "Email or suppression reason is invalid." });
        var email = parsed.Address.Trim().ToLowerInvariant();
        var exists = await db.EmailSuppressions.AnyAsync(x => x.CompanyId == companyId && x.Email == email, ct);
        if (exists) return Conflict(new { message = "This address is already suppressed." });
        var row = new EmailSuppression { CompanyId = companyId, Email = email, Reason = request.Reason };
        db.EmailSuppressions.Add(row);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Suppressions), new { companyId }, new { row.Id, row.Email, row.Reason, row.CreatedAtUtc });
    }

    [HttpGet("suppressions")]
    public async Task<IActionResult> Suppressions(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        return Ok(await db.EmailSuppressions.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(500).ToListAsync(ct));
    }

    [HttpDelete("suppressions/{id:guid}")]
    public async Task<IActionResult> RemoveSuppression(Guid companyId, Guid id, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        var row = await db.EmailSuppressions.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (row is null) return NotFound();
        db.EmailSuppressions.Remove(row);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("delivery-metrics")]
    public async Task<IActionResult> DeliveryMetrics(Guid companyId, [FromQuery] int days = 30, CancellationToken ct = default)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        days = Math.Clamp(days, 1, 90);
        var since = DateTime.UtcNow.AddDays(-days);
        var deliveries = await db.EmailDeliveries.AsNoTracking().Where(x =>
            x.CompanyId == companyId && x.CreatedAtUtc >= since)
            .GroupBy(x => x.Status).Select(g => new { status = g.Key.ToString(), count = g.Count() }).ToListAsync(ct);
        var recipients = await db.EmailCampaignRecipients.AsNoTracking().Where(x =>
            x.CompanyId == companyId && x.QueuedAtUtc >= since)
            .GroupBy(x => x.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);
        return Ok(new { periodDays = days, sinceUtc = since, deliveryStatuses = deliveries, campaignRecipientStatuses = recipients });
    }

    [HttpGet("deliveries")]
    public async Task<IActionResult> Deliveries(Guid companyId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25, [FromQuery] string? status = null, CancellationToken ct = default)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        page = Math.Clamp(page, 1, 100000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.EmailDeliveries.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<EmailDeliveryStatus>(status, true, out var parsed))
            query = query.Where(x => x.Status == parsed);
        else if (!string.IsNullOrWhiteSpace(status))
            return BadRequest(new { message = "Unknown delivery status." });
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize)
            .Take(pageSize).ToListAsync(ct);
        return Ok(new { page, pageSize, total, pages = (int)Math.Ceiling(total / (double)pageSize), items = rows });
    }

    private static bool TokensAreAllowed(string content) =>
        TokenPattern.Matches(content).All(m => AllowedTokens.Contains(m.Groups[1].Value)) &&
        content.Replace("{{", "").Replace("}}", "").Count(c => c == '{' || c == '}') == 0;

    private static string ReplaceTokens(string content, IReadOnlyDictionary<string, string> values) =>
        TokenPattern.Replace(content, m => values[m.Groups[1].Value]);
}

public sealed record EmailTemplateRequest(string Key, string Name, string Language, string SubjectTemplate, string BodyTemplate);
public sealed record EmailTemplatePreviewRequest(string SubjectTemplate, string BodyTemplate, string Language = "en",
    string? SampleDisplayName = null, string? SampleCompanyName = null, string? SamplePeriod = null, string? SampleActionUrl = null);
public sealed record SuppressionRequest(string Email, string Reason = "UserRequest");
