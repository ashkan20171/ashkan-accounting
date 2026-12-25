using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using System.Text.Json;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/notifications")]
public sealed class NotificationCenterController(AccountingDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid companyId, [FromQuery] bool unreadOnly = false, CancellationToken ct = default)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        var query = db.InAppNotifications.AsNoTracking().Where(x => x.CompanyId == companyId && x.UserId == userId);
        if (unreadOnly) query = query.Where(x => x.ReadAtUtc == null);
        return Ok(await query.OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct));
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        return Ok(new { count = await db.InAppNotifications.CountAsync(x => x.CompanyId == companyId && x.UserId == userId && x.ReadAtUtc == null, ct) });
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid companyId, Guid id, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        var row = await db.InAppNotifications.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.UserId == userId && x.Id == id, ct);
        if (row is null) return NotFound();
        row.ReadAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { row.Id, row.ReadAtUtc });
    }

    [HttpPut("preferences")]
    public async Task<IActionResult> SetPreference(Guid companyId, NotificationPreferenceRequest request, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        if (request.Channel is not ("InApp" or "Email" or "Webhook")) return BadRequest(new { message = "Unsupported channel." });
        var row = await db.NotificationPreferences.SingleOrDefaultAsync(x => x.CompanyId == companyId &&
            x.UserId == userId && x.Channel == request.Channel, ct);
        if (row is null) { row = new NotificationPreference { CompanyId = companyId, UserId = userId, Channel = request.Channel }; db.NotificationPreferences.Add(row); }
        row.IsEnabled = request.Enabled; row.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { row.Channel, row.IsEnabled });
    }

    [HttpGet("preferences")]
    public async Task<IActionResult> Preferences(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        return Ok(await db.NotificationPreferences.AsNoTracking().Where(x => x.CompanyId == companyId && x.UserId == userId).ToListAsync(ct));
    }

    [HttpPost("email-me")]
    public async Task<IActionResult> EmailMe(Guid companyId, EmailMeRequest request, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 160 ||
            string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 2000 ||
            request.Language is not ("fa" or "en")) return BadRequest(new { message = "Email content is invalid." });
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == userId && x.IsActive, ct);
        if (user is null || string.IsNullOrWhiteSpace(user.Email) || !MailAddress.TryCreate(user.Email, out _))
            return BadRequest(new { message = "A valid account email address is required." });
        var enabled = await db.NotificationPreferences.AnyAsync(x => x.CompanyId == companyId &&
            x.UserId == userId && x.Channel == "Email" && x.IsEnabled, ct);
        if (!enabled) return Conflict(new { message = "Email notifications are disabled in your preferences." });
        var normalizedEmail = user.Email.Trim().ToLowerInvariant();
        if (await db.EmailSuppressions.AnyAsync(x => x.CompanyId == companyId && x.Email == normalizedEmail, ct))
            return Conflict(new { message = "This email address is suppressed and cannot receive company email notifications." });
        if (!string.IsNullOrWhiteSpace(request.TemplateKey))
        {
            if (request.TemplateKey.Length > 100) return BadRequest(new { message = "Template key is invalid." });
            var templateExists = await db.ManagedEmailTemplates.AnyAsync(x => x.CompanyId == companyId &&
                x.Key == request.TemplateKey && x.Language == request.Language && x.IsEnabled, ct);
            if (!templateExists) return BadRequest(new { message = "An enabled template for this language was not found." });
        }
        var companyName = await db.Companies.Where(x => x.Id == companyId).Select(x => x.Name).SingleAsync(ct);
        var payload = JsonSerializer.Serialize(new { recipient = user.Email, title = request.Title.Trim(),
            message = request.Message.Trim(), language = request.Language, templateKey = request.TemplateKey,
            displayName = user.DisplayName, companyName });
        var row = new AccountingOutboxMessage { CompanyId = companyId, EventType = "EmailNotificationRequested",
            AggregateId = userId, PayloadJson = payload };
        db.AccountingOutboxMessages.Add(row);
        await db.SaveChangesAsync(ct);
        return Accepted(new { row.Id, status = "Queued" });
    }

    [HttpPost("email-unsubscribe")]
    public async Task<IActionResult> UnsubscribeFromEmail(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        var row = await db.NotificationPreferences.SingleOrDefaultAsync(x => x.CompanyId == companyId &&
            x.UserId == userId && x.Channel == "Email", ct);
        if (row is null)
        {
            row = new NotificationPreference { CompanyId = companyId, UserId = userId, Channel = "Email", IsEnabled = false };
            db.NotificationPreferences.Add(row);
        }
        else { row.IsEnabled = false; row.UpdatedAtUtc = DateTime.UtcNow; }
        await db.SaveChangesAsync(ct);
        return Ok(new { channel = "Email", subscribed = false });
    }

    [HttpGet("email-deliveries")]
    public async Task<IActionResult> EmailDeliveries(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        var email = await db.Users.Where(x => x.Id == userId).Select(x => x.Email).SingleOrDefaultAsync(ct);
        return Ok(await db.EmailDeliveries.AsNoTracking().Where(x => x.CompanyId == companyId && x.Recipient == email)
            .OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct));
    }

}
public sealed record EmailMeRequest(string Title, string Message, string Language = "en", string? TemplateKey = null);
public sealed record NotificationPreferenceRequest(string Channel, bool Enabled);
