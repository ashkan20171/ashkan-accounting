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
[Route("api/integrations/email-provider/events")]
public sealed class EmailProviderWebhookController(
    AccountingDbContext db,
    IOptions<EmailOptions> options,
    ILogger<EmailProviderWebhookController> logger) : ControllerBase
{
    private readonly EmailOptions _options = options.Value;

    [HttpPost]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.ProviderWebhookSecret) ||
            Encoding.UTF8.GetByteCount(_options.ProviderWebhookSecret) < 32)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "Provider webhook integration is not configured." });

        var timestampHeader = Request.Headers["X-Ashkan-Timestamp"].ToString();
        var signatureHeader = Request.Headers["X-Ashkan-Signature"].ToString();
        if (!long.TryParse(timestampHeader, out var timestamp) ||
            !IsFresh(timestamp, _options.ProviderWebhookToleranceSeconds))
            return Unauthorized();

        var body = await ReadBody(ct);
        if (!VerifySignature(timestampHeader, signatureHeader, body))
            return Unauthorized();
        return await ProcessBody(body, ct);
    }

    private async Task<string> ReadBody(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
        return await reader.ReadToEndAsync(ct);
    }

    private async Task<IActionResult> ProcessBody(string body, CancellationToken ct)
    {
        EmailProviderEventRequest? request;
        try
        {
            request = JsonSerializer.Deserialize<EmailProviderEventRequest>(body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException) { return BadRequest(new { message = "Invalid event JSON." }); }

        if (request is null || string.IsNullOrWhiteSpace(request.ProviderEventId) ||
            request.ProviderEventId.Length > 160 || !Guid.TryParse(request.OutboxMessageId, out var outboxId) ||
            !System.Net.Mail.MailAddress.TryCreate(request.Recipient, out var mail) ||
            request.EventType is not ("delivered" or "bounce" or "complaint"))
            return BadRequest(new { message = "Event fields are invalid or unsupported." });

        var duplicate = await db.EmailProviderEvents.AnyAsync(x => x.ProviderEventId == request.ProviderEventId, ct);
        if (duplicate) return Ok(new { accepted = true, duplicate = true });

        var normalizedEmail = mail.Address.Trim().ToLowerInvariant();
        var delivery = await db.EmailDeliveries.SingleOrDefaultAsync(x =>
            x.OutboxMessageId == outboxId && x.Recipient.ToLower() == normalizedEmail, ct);
        if (delivery is null) return NotFound(new { message = "Matching email delivery was not found." });

        var occurredAt = request.OccurredAtUtc == default ? DateTime.UtcNow : request.OccurredAtUtc.ToUniversalTime();
        var eventType = request.EventType;
        var providerEvent = new EmailProviderEvent
        {
            ProviderEventId = request.ProviderEventId,
            EventType = eventType,
            OutboxMessageId = outboxId,
            CompanyId = delivery.CompanyId,
            Recipient = normalizedEmail,
            ProviderOccurredAtUtc = occurredAt,
            Detail = string.IsNullOrWhiteSpace(request.Detail) ? null :
                request.Detail.Length > 1000 ? request.Detail[..1000] : request.Detail
        };
        db.EmailProviderEvents.Add(providerEvent);

        // A later success event must not overwrite a negative reputation signal.
        if (eventType == "delivered" && delivery.Status is not (EmailDeliveryStatus.Bounced or EmailDeliveryStatus.Complained))
            delivery.Status = EmailDeliveryStatus.Delivered;
        else if (eventType == "bounce")
            delivery.Status = EmailDeliveryStatus.Bounced;
        else if (eventType == "complaint")
            delivery.Status = EmailDeliveryStatus.Complained;

        if (eventType is "bounce" or "complaint")
        {
            var reason = eventType == "bounce" ? "HardBounce" : "Complaint";
            var exists = await db.EmailSuppressions.AnyAsync(x =>
                x.CompanyId == delivery.CompanyId && x.Email == normalizedEmail, ct);
            if (!exists)
                db.EmailSuppressions.Add(new EmailSuppression {
                    CompanyId = delivery.CompanyId, Email = normalizedEmail, Reason = reason
                });
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Provider may retry the same event concurrently; the unique event ID makes it idempotent.
            db.ChangeTracker.Clear();
            if (await db.EmailProviderEvents.AnyAsync(x => x.ProviderEventId == request.ProviderEventId, ct))
                return Ok(new { accepted = true, duplicate = true });
            throw;
        }

        logger.LogInformation("Email provider event {EventType} recorded for delivery {DeliveryId}",
            eventType, delivery.Id);
        return Ok(new { accepted = true, duplicate = false, deliveryStatus = delivery.Status.ToString() });
    }

    private bool VerifySignature(string timestamp, string supplied, string body)
    {
        if (string.IsNullOrWhiteSpace(supplied)) return false;
        var signed = Encoding.UTF8.GetBytes(timestamp + "." + body);
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(_options.ProviderWebhookSecret), signed);
        byte[] provided;
        try { provided = Convert.FromHexString(supplied); }
        catch (FormatException) { return false; }
        return provided.Length == expected.Length && CryptographicOperations.FixedTimeEquals(expected, provided);
    }

    private static bool IsFresh(long timestamp, int toleranceSeconds)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var tolerance = Math.Clamp(toleranceSeconds, 60, 900);
        return Math.Abs(now - timestamp) <= tolerance;
    }
}

public sealed record EmailProviderEventRequest(
    string ProviderEventId,
    string EventType,
    string OutboxMessageId,
    string Recipient,
    DateTime OccurredAtUtc,
    string? Detail = null);
