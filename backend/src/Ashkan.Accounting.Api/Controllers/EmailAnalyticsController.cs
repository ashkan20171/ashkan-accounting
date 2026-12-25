using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/email-management/analytics")]
public sealed class EmailAnalyticsController(AccountingDbContext db) : ControllerBase
{
    private async Task<(Guid UserId, bool IsAdmin)?> Access(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var uid) ||
            !await CompanyAccess.IsMemberAsync(db, uid, companyId, ct)) return null;
        return (uid, await CompanyAccess.IsCompanyAdminAsync(db, uid, companyId, ct));
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(Guid companyId, [FromQuery] int days = 30, CancellationToken ct = default)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        days = Math.Clamp(days, 1, 365);
        var from = DateTime.UtcNow.AddDays(-days);

        var deliveries = db.EmailDeliveries.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.CreatedAtUtc >= from);
        var total = await deliveries.CountAsync(ct);
        var statusCounts = await deliveries.GroupBy(x => x.Status)
            .Select(g => new { status = g.Key.ToString(), count = g.Count() }).ToListAsync(ct);
        var counts = statusCounts.ToDictionary(x => x.status, x => x.count);
        int Count(string key) => counts.TryGetValue(key, out var value) ? value : 0;

        var sent = Count(nameof(EmailDeliveryStatus.Sent)) + Count(nameof(EmailDeliveryStatus.Delivered)) +
                   Count(nameof(EmailDeliveryStatus.Bounced)) + Count(nameof(EmailDeliveryStatus.Complained)) +
                   Count(nameof(EmailDeliveryStatus.SoftBounced));
        var delivered = Count(nameof(EmailDeliveryStatus.Delivered));
        var hardBounce = Count(nameof(EmailDeliveryStatus.Bounced));
        var softBounce = Count(nameof(EmailDeliveryStatus.SoftBounced));
        var complaint = Count(nameof(EmailDeliveryStatus.Complained));
        var failed = Count(nameof(EmailDeliveryStatus.Failed));
        var terminal = sent + failed;
        double Rate(int numerator) => terminal == 0 ? 0 : Math.Round(numerator * 100d / terminal, 2);

        var eventQuery = db.EmailProviderEvents.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.ReceivedAtUtc >= from);
        var eventCounts = await eventQuery.GroupBy(x => x.EventType)
            .Select(g => new { eventType = g.Key, count = g.Count() }).ToListAsync(ct);

        var daily = await deliveries.GroupBy(x => x.CreatedAtUtc.Date)
            .Select(g => new
            {
                date = g.Key,
                total = g.Count(),
                delivered = g.Count(x => x.Status == EmailDeliveryStatus.Delivered),
                bounced = g.Count(x => x.Status == EmailDeliveryStatus.Bounced ||
                                       x.Status == EmailDeliveryStatus.SoftBounced),
                complained = g.Count(x => x.Status == EmailDeliveryStatus.Complained),
                failed = g.Count(x => x.Status == EmailDeliveryStatus.Failed)
            }).OrderBy(x => x.date).ToListAsync(ct);

        var providers = await deliveries.GroupBy(x => x.Provider ?? "Unknown")
            .Select(g => new { provider = g.Key, total = g.Count(),
                delivered = g.Count(x => x.Status == EmailDeliveryStatus.Delivered),
                bounced = g.Count(x => x.Status == EmailDeliveryStatus.Bounced ||
                                       x.Status == EmailDeliveryStatus.SoftBounced),
                complaints = g.Count(x => x.Status == EmailDeliveryStatus.Complained) })
            .OrderByDescending(x => x.total).ToListAsync(ct);

        var campaigns = await db.EmailCampaignRecipients.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.QueuedAtUtc >= from)
            .GroupBy(x => x.CampaignId)
            .Select(g => new { campaignId = g.Key, recipients = g.Count(),
                sent = g.Count(x => x.Status == "Sent"),
                failed = g.Count(x => x.Status == "Failed"),
                suppressed = g.Count(x => x.Status == "Suppressed") })
            .OrderByDescending(x => x.recipients).Take(20).ToListAsync(ct);

        return Ok(new
        {
            periodDays = days,
            fromUtc = from,
            toUtc = DateTime.UtcNow,
            totals = new { created = total, acceptedOrSent = sent, delivered, hardBounce,
                softBounce, complaint, failed, pending = Count(nameof(EmailDeliveryStatus.Pending)),
                deliveryRatePercent = Rate(delivered), hardBounceRatePercent = Rate(hardBounce),
                softBounceRatePercent = Rate(softBounce), complaintRatePercent = Rate(complaint),
                failureRatePercent = Rate(failed) },
            statusBreakdown = statusCounts,
            providerEvents = eventCounts,
            daily,
            providers,
            campaigns
        });
    }

    [HttpGet("events")]
    public async Task<IActionResult> Events(Guid companyId, [FromQuery] int days = 30,
        [FromQuery] string? eventType = null, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        days = Math.Clamp(days, 1, 365);
        page = Math.Clamp(page, 1, 100000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var from = DateTime.UtcNow.AddDays(-days);
        var query = db.EmailProviderEvents.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.ReceivedAtUtc >= from);
        if (!string.IsNullOrWhiteSpace(eventType))
            query = query.Where(x => x.EventType == eventType);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.ReceivedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.ProviderEventId, x.EventType, x.OutboxMessageId,
                x.Recipient, x.ProviderOccurredAtUtc, x.ReceivedAtUtc, x.Detail })
            .ToListAsync(ct);
        return Ok(new { page, pageSize, total,
            pages = (int)Math.Ceiling(total / (double)pageSize), items });
    }
}
