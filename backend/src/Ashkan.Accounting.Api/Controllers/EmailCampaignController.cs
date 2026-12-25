using System.Net.Mail;
using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/email-campaigns")]
public sealed class EmailCampaignController(AccountingDbContext db) : ControllerBase
{
    private async Task<(Guid UserId, bool IsAdmin)?> Access(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var uid) ||
            !await CompanyAccess.IsMemberAsync(db, uid, companyId, ct)) return null;
        return (uid, await CompanyAccess.IsCompanyAdminAsync(db, uid, companyId, ct));
    }

    [HttpGet("audience-preview")]
    public async Task<IActionResult> AudiencePreview(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        var eligible = db.CompanyMemberships.Where(m => m.CompanyId == companyId && m.IsActive &&
            m.User.IsActive && m.User.Email != null &&
            db.NotificationPreferences.Any(p => p.CompanyId == companyId && p.UserId == m.UserId &&
                p.Channel == "Email" && p.IsEnabled) &&
            !db.EmailSuppressions.Any(s => s.CompanyId == companyId && s.Email == m.User.Email!.ToLower()) &&
            db.EmailConsents.Any(c => c.CompanyId == companyId && c.Email == m.User.Email!.ToLower() &&
                c.Purpose == "Marketing" && c.Status == EmailConsentStatus.Granted));
        var eligibleCount = await eligible.CountAsync(ct);
        var totalOptedIn = await db.CompanyMemberships.CountAsync(m => m.CompanyId == companyId && m.IsActive &&
            m.User.IsActive && m.User.Email != null &&
            db.NotificationPreferences.Any(p => p.CompanyId == companyId && p.UserId == m.UserId &&
                p.Channel == "Email" && p.IsEnabled), ct);
        return Ok(new { eligibleCount = Math.Min(eligibleCount, 500), capped = eligibleCount > 500,
            suppressedOrInvalidCount = Math.Max(0, totalOptedIn - eligibleCount),
            maximumRecipients = 500, audience = "Active company members with Email preference enabled" });
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        return Ok(await db.EmailCampaigns.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid companyId, CreateEmailCampaignRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        var now = DateTime.UtcNow;
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 160 ||
            string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Length > 160 ||
            string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 4000 ||
            request.Language is not ("fa" or "en") ||
            request.ScheduledAtUtc < now.AddMinutes(5) || request.ScheduledAtUtc > now.AddDays(30))
            return BadRequest(new { message = "Campaign details are invalid. Schedule between 5 minutes and 30 days ahead." });
        if (!string.IsNullOrWhiteSpace(request.TemplateKey))
        {
            if (request.TemplateKey.Length > 100) return BadRequest(new { message = "Template key is invalid." });
            var exists = await db.ManagedEmailTemplates.AnyAsync(x => x.CompanyId == companyId &&
                x.Key == request.TemplateKey && x.Language == request.Language && x.IsEnabled, ct);
            if (!exists) return BadRequest(new { message = "An enabled template for this language was not found." });
        }
        var eligibleQuery = db.CompanyMemberships.Where(m => m.CompanyId == companyId && m.IsActive &&
            m.User.IsActive && m.User.Email != null &&
            db.NotificationPreferences.Any(p => p.CompanyId == companyId && p.UserId == m.UserId &&
                p.Channel == "Email" && p.IsEnabled) &&
            !db.EmailSuppressions.Any(s => s.CompanyId == companyId && s.Email == m.User.Email!.ToLower()) &&
            db.EmailConsents.Any(c => c.CompanyId == companyId && c.Email == m.User.Email!.ToLower() &&
                c.Purpose == "Marketing" && c.Status == EmailConsentStatus.Granted));
        var count = await eligibleQuery.CountAsync(ct);
        if (count == 0) return Conflict(new { message = "There are no eligible opted-in recipients." });
        if (count > 500) return Conflict(new { message = "Audience exceeds the 500-recipient campaign limit. Narrow the audience before scheduling." });
        var campaign = new EmailCampaign { CompanyId = companyId, Name = request.Name.Trim(),
            Language = request.Language, Subject = request.Subject.Trim(), Message = request.Message.Trim(),
            TemplateKey = request.TemplateKey, ScheduledAtUtc = request.ScheduledAtUtc,
            RecipientCount = count, CreatedByUserId = access.Value.UserId };
        db.EmailCampaigns.Add(campaign);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(List), new { companyId }, campaign);
    }

    [HttpGet("{campaignId:guid}/recipients")]
    public async Task<IActionResult> Recipients(Guid companyId, Guid campaignId,
        [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        if (!await db.EmailCampaigns.AnyAsync(x => x.CompanyId == companyId && x.Id == campaignId, ct))
            return NotFound();
        page = Math.Clamp(page, 1, 100000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.EmailCampaignRecipients.AsNoTracking().Where(x => x.CompanyId == companyId && x.CampaignId == campaignId);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(x => x.QueuedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Ok(new { page, pageSize, total, pages = (int)Math.Ceiling(total / (double)pageSize), items = rows });
    }

    [HttpGet("{campaignId:guid}/summary")]
    public async Task<IActionResult> Summary(Guid companyId, Guid campaignId, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        var campaign = await db.EmailCampaigns.AsNoTracking().SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == campaignId, ct);
        if (campaign is null) return NotFound();
        var grouped = await db.EmailCampaignRecipients.AsNoTracking().Where(x =>
            x.CompanyId == companyId && x.CampaignId == campaignId)
            .GroupBy(x => x.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);
        return Ok(new { campaign.Id, campaign.Name, campaign.Status, campaign.RecipientCount,
            campaign.ScheduledAtUtc, campaign.QueuedAtUtc, recipients = grouped });
    }

    [HttpPost("{campaignId:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid companyId, Guid campaignId, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        var campaign = await db.EmailCampaigns.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == campaignId, ct);
        if (campaign is null) return NotFound();
        if (campaign.Status != EmailCampaignStatus.Scheduled)
            return Conflict(new { message = "Only a campaign that has not been queued can be cancelled." });
        campaign.Status = EmailCampaignStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        return Ok(new { campaign.Id, campaign.Status });
    }
}

public sealed record CreateEmailCampaignRequest(string Name, string Subject, string Message,
    string Language, DateTime ScheduledAtUtc, string? TemplateKey = null);
