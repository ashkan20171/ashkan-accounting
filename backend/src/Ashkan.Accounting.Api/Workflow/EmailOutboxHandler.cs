using System.Text.Json;
using System.Text.RegularExpressions;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Notifications;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public sealed class EmailOutboxHandler(AccountingDbContext db, IEmailSender sender,
    EmailTemplateRenderer templates, IOptions<EmailOptions> emailOptions,
    ILogger<EmailOutboxHandler> logger) : IAccountingOutboxHandler
{
    private readonly int _maxSendsPerMinute = Math.Clamp(emailOptions.Value.MaxSendsPerMinute, 1, 600);
    public string Name => "Email";
    public async Task HandleAsync(AccountingOutboxMessage message, CancellationToken cancellationToken)
    {
        if (message.EventType != "EmailNotificationRequested") return;
        using var payload = JsonDocument.Parse(message.PayloadJson);
        var root = payload.RootElement;
        var recipient = Get(root, "recipient");
        var title = Get(root, "title");
        var body = Get(root, "message");
        var language = Get(root, "language") ?? "en";
        var templateKey = Get(root, "templateKey");
        var campaignRecipientId = Guid.TryParse(Get(root, "campaignRecipientId"), out var parsedRecipientId)
            ? parsedRecipientId : (Guid?)null;
        if (string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body))
            throw new InvalidOperationException("Email event payload is missing recipient, title or message.");
        if (language is not ("fa" or "en")) language = "en";
        var normalizedRecipient = recipient.Trim().ToLowerInvariant();
        if (await db.EmailSuppressions.AnyAsync(x => x.CompanyId == message.CompanyId &&
            x.Email == normalizedRecipient, cancellationToken))
        {
            logger.LogInformation("Email suppressed for {Recipient} in company {CompanyId}", normalizedRecipient, message.CompanyId);
            if (campaignRecipientId.HasValue)
            {
                var suppressed = await db.EmailCampaignRecipients.SingleOrDefaultAsync(x =>
                    x.Id == campaignRecipientId.Value && x.CompanyId == message.CompanyId, cancellationToken);
                if (suppressed is not null) { suppressed.Status = "Suppressed"; suppressed.CompletedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(cancellationToken); }
            }
            return;
        }

        if (!string.IsNullOrWhiteSpace(templateKey))
        {
            var managed = await db.ManagedEmailTemplates.AsNoTracking().SingleOrDefaultAsync(x =>
                x.CompanyId == message.CompanyId && x.Key == templateKey && x.Language == language && x.IsEnabled,
                cancellationToken);
            if (managed is null) throw new InvalidOperationException("The requested managed email template is missing or disabled.");
            var values = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["displayName"] = Get(root, "displayName") ?? "",
                ["companyName"] = Get(root, "companyName") ?? "",
                ["period"] = Get(root, "period") ?? "",
                ["actionUrl"] = Get(root, "actionUrl") ?? ""
            };
            title = Substitute(managed.SubjectTemplate, values);
            body = Substitute(managed.BodyTemplate, values);
        }

        var existing = await db.EmailDeliveries.SingleOrDefaultAsync(x => x.OutboxMessageId == message.Id && x.Recipient == recipient, cancellationToken);
        if (existing?.Status == EmailDeliveryStatus.Sent) return;
        var delivery = existing ?? new EmailDelivery { CompanyId = message.CompanyId, OutboxMessageId = message.Id,
            Recipient = recipient, Subject = title.Length > 250 ? title[..250] : title, Language = language };
        delivery.AttemptCount++;
        delivery.Status = EmailDeliveryStatus.Pending;
        if (campaignRecipientId.HasValue)
        {
            var campaignRow = await db.EmailCampaignRecipients.SingleOrDefaultAsync(x =>
                x.Id == campaignRecipientId.Value && x.CompanyId == message.CompanyId, cancellationToken);
            if (campaignRow is not null) { campaignRow.AttemptCount++; campaignRow.Status = "Sending"; }
        }
        try
        {
            await ReserveGlobalSendSlotAsync(message.Id, cancellationToken);
            var rendered = templates.Render(language, title, body);
            var sendResult = await sender.SendAsync(recipient, rendered.Subject, rendered.Html, rendered.Text, message.Id.ToString(), cancellationToken);
            delivery.Provider = sendResult.Provider;
            delivery.ProviderMessageId = sendResult.ProviderMessageId;
            delivery.Status = EmailDeliveryStatus.Sent;
            delivery.SentAtUtc = DateTime.UtcNow;
            delivery.LastError = null;
            if (campaignRecipientId.HasValue)
            {
                var campaignRow = await db.EmailCampaignRecipients.SingleOrDefaultAsync(x =>
                    x.Id == campaignRecipientId.Value && x.CompanyId == message.CompanyId, cancellationToken);
                if (campaignRow is not null) { campaignRow.Status = "Sent"; campaignRow.CompletedAtUtc = DateTime.UtcNow; campaignRow.LastError = null; }
            }
        }
        catch (Exception ex)
        {
            delivery.Status = EmailDeliveryStatus.Failed;
            delivery.LastError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
            logger.LogWarning(ex, "Email delivery failed for outbox message {MessageId}", message.Id);
            if (campaignRecipientId.HasValue)
            {
                var campaignRow = await db.EmailCampaignRecipients.SingleOrDefaultAsync(x =>
                    x.Id == campaignRecipientId.Value && x.CompanyId == message.CompanyId, cancellationToken);
                if (campaignRow is not null) { campaignRow.Status = "Failed"; campaignRow.LastError = delivery.LastError; }
            }
            if (existing is null) db.EmailDeliveries.Add(delivery);
            else db.EmailDeliveries.Update(delivery);
            await db.SaveChangesAsync(cancellationToken);
            throw;
        }
        if (existing is null) db.EmailDeliveries.Add(delivery);
        else db.EmailDeliveries.Update(delivery);
        await db.SaveChangesAsync(cancellationToken);
    }
    private async Task ReserveGlobalSendSlotAsync(Guid outboxMessageId, CancellationToken ct)
    {
        var window = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, DateTime.UtcNow.Day,
            DateTime.UtcNow.Hour, DateTime.UtcNow.Minute, 0, DateTimeKind.Utc);
        if (await db.EmailRateLimitSlots.AnyAsync(x => x.OutboxMessageId == outboxMessageId, ct))
            return;

        for (var slot = 1; slot <= _maxSendsPerMinute; slot++)
        {
            db.EmailRateLimitSlots.Add(new EmailRateLimitSlot {
                WindowStartUtc = window, SlotNumber = slot, OutboxMessageId = outboxMessageId
            });
            try
            {
                await db.SaveChangesAsync(ct);
                return;
            }
            catch (DbUpdateException)
            {
                // A concurrent worker may have reserved this slot. Detach the failed insert
                // and try the next unique slot; do not treat contention as a delivery failure.
                foreach (var entry in db.ChangeTracker.Entries<EmailRateLimitSlot>()
                    .Where(x => x.State == EntityState.Added).ToList())
                    entry.State = EntityState.Detached;
            }
        }

        throw new EmailRateLimitExceededException(
            $"Global email rate limit reached ({_maxSendsPerMinute} messages per minute).");
    }

    private static readonly Regex Placeholder = new(@"\{\{(displayName|companyName|period|actionUrl)\}\}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static string Substitute(string template, IReadOnlyDictionary<string, string> values) =>
        Placeholder.Replace(template, match => values[match.Groups[1].Value]);

    private static string? Get(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

public sealed class EmailRateLimitExceededException(string message) : Exception(message);
