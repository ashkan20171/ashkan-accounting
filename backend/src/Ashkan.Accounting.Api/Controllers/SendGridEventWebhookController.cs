using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/integrations/sendgrid/events")]
public sealed class SendGridEventWebhookController(
    AccountingDbContext db,
    IOptions<EmailOptions> options,
    ILogger<SendGridEventWebhookController> logger) : ControllerBase
{
    private readonly EmailOptions _settings = options.Value;

    [HttpPost]
    [RequestSizeLimit(256 * 1024)]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_settings.SendGridEventWebhookPublicKey))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "SendGrid signed event webhook public key is not configured." });

        var signature = Request.Headers["X-Twilio-Email-Event-Webhook-Signature"].ToString();
        var timestamp = Request.Headers["X-Twilio-Email-Event-Webhook-Timestamp"].ToString();
        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(timestamp) ||
            !long.TryParse(timestamp, out var unixSeconds) || !IsFresh(unixSeconds))
            return Unauthorized();

        await using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, ct);
        var payload = buffer.ToArray();
        if (payload.Length == 0 || !VerifySignature(payload, timestamp, signature))
            return Unauthorized();

        List<SendGridEvent>? events;
        try
        {
            events = JsonSerializer.Deserialize<List<SendGridEvent>>(payload,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException) { return BadRequest(new { message = "Invalid SendGrid event payload." }); }

        if (events is null || events.Count > 1000)
            return BadRequest(new { message = "SendGrid event batch is invalid or too large." });

        var accepted = 0;
        var duplicates = 0;
        var unmatched = 0;
        foreach (var item in events)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(item.SgEventId) || item.SgEventId.Length > 160 ||
                !Guid.TryParse(item.CustomArgs?.OutboxMessageId, out var outboxId) ||
                !System.Net.Mail.MailAddress.TryCreate(item.Email, out var address))
            {
                unmatched++;
                continue;
            }

            if (await db.EmailProviderEvents.AnyAsync(x => x.ProviderEventId == "sendgrid:" + item.SgEventId, ct))
            {
                duplicates++;
                continue;
            }

            var email = address.Address.Trim().ToLowerInvariant();
            var delivery = await db.EmailDeliveries.SingleOrDefaultAsync(x =>
                x.OutboxMessageId == outboxId && x.Recipient.ToLower() == email, ct);
            if (delivery is null)
            {
                unmatched++;
                continue;
            }

            var eventName = (item.Event ?? string.Empty).Trim().ToLowerInvariant();
            var eventType = eventName switch
            {
                "delivered" => "delivered",
                "bounce" => IsSoftBounce(item) ? "soft_bounce" : "bounce",
                "spamreport" => "complaint",
                "dropped" => "dropped",
                "deferred" => "deferred",
                _ => eventName.Length <= 40 ? eventName : eventName[..40]
            };

            db.EmailProviderEvents.Add(new EmailProviderEvent
            {
                ProviderEventId = "sendgrid:" + item.SgEventId,
                EventType = eventType,
                OutboxMessageId = outboxId,
                CompanyId = delivery.CompanyId,
                Recipient = email,
                ProviderOccurredAtUtc = item.Timestamp > 0
                    ? DateTimeOffset.FromUnixTimeSeconds(item.Timestamp).UtcDateTime : DateTime.UtcNow,
                Detail = BuildDetail(item)
            });

            switch (eventType)
            {
                case "delivered":
                    if (delivery.Status is not (EmailDeliveryStatus.Bounced or EmailDeliveryStatus.Complained))
                        delivery.Status = EmailDeliveryStatus.Delivered;
                    break;
                case "soft_bounce":
                    if (delivery.Status is not (EmailDeliveryStatus.Bounced or EmailDeliveryStatus.Complained))
                        delivery.Status = EmailDeliveryStatus.SoftBounced;
                    break;
                case "bounce":
                    delivery.Status = EmailDeliveryStatus.Bounced;
                    await AddSuppressionIfMissing(delivery.CompanyId, email, "HardBounce", ct);
                    break;
                case "complaint":
                    delivery.Status = EmailDeliveryStatus.Complained;
                    await AddSuppressionIfMissing(delivery.CompanyId, email, "Complaint", ct);
                    break;
                case "dropped":
                    if (delivery.Status == EmailDeliveryStatus.Sent)
                        delivery.Status = EmailDeliveryStatus.Failed;
                    break;
            }
            accepted++;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Unique provider event IDs protect retries; caller can safely retry the signed batch.
            db.ChangeTracker.Clear();
            logger.LogWarning("SendGrid event batch encountered a concurrent duplicate insert.");
            return Conflict(new { message = "Concurrent event processing detected; retry the batch." });
        }

        return Ok(new { accepted, duplicates, unmatched });
    }

    private async Task AddSuppressionIfMissing(Guid companyId, string email, string reason, CancellationToken ct)
    {
        if (!await db.EmailSuppressions.AnyAsync(x => x.CompanyId == companyId && x.Email == email, ct))
            db.EmailSuppressions.Add(new EmailSuppression { CompanyId = companyId, Email = email, Reason = reason });
    }

    private bool VerifySignature(byte[] rawPayload, string timestamp, string signature)
    {
        try
        {
            var signatureBytes = Convert.FromBase64String(signature);
            var timestampBytes = Encoding.UTF8.GetBytes(timestamp);
            var signedPayload = new byte[timestampBytes.Length + rawPayload.Length];
            Buffer.BlockCopy(timestampBytes, 0, signedPayload, 0, timestampBytes.Length);
            Buffer.BlockCopy(rawPayload, 0, signedPayload, timestampBytes.Length, rawPayload.Length);

            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(_settings.SendGridEventWebhookPublicKey);
            return ecdsa.VerifyData(signedPayload, signatureBytes, HashAlgorithmName.SHA256,
                DSASignatureFormat.Rfc3279DerSequence);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            logger.LogWarning("SendGrid webhook signature verification failed: {Reason}", ex.GetType().Name);
            return false;
        }
    }

    private static bool IsFresh(long timestamp)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return Math.Abs(now - timestamp) <= 300;
    }

    private static bool IsSoftBounce(SendGridEvent item) =>
        string.Equals(item.Type, "soft", StringComparison.OrdinalIgnoreCase) ||
        (item.Status?.StartsWith('4') ?? false);

    private static string? BuildDetail(SendGridEvent item)
    {
        var parts = new[] { item.Reason, item.Response, item.Status, item.Type }
            .Where(x => !string.IsNullOrWhiteSpace(x));
        var detail = string.Join(" | ", parts);
        return detail.Length == 0 ? null : detail[..Math.Min(detail.Length, 1000)];
    }

    private sealed class SendGridEvent
    {
        public string? SgEventId { get; set; }
        public string? Event { get; set; }
        public string? Email { get; set; }
        public long Timestamp { get; set; }
        public string? Type { get; set; }
        public string? Status { get; set; }
        public string? Reason { get; set; }
        public string? Response { get; set; }
        public SendGridCustomArgs? CustomArgs { get; set; }
    }

    private sealed class SendGridCustomArgs
    {
        public string? OutboxMessageId { get; set; }
    }
}
