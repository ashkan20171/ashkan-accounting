using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public sealed class WebhookOutboxHandler(AccountingDbContext db, IHttpClientFactory clients, ILogger<WebhookOutboxHandler> logger) : IAccountingOutboxHandler
{
    public string Name => "Webhook";
    public async Task HandleAsync(AccountingOutboxMessage message, CancellationToken cancellationToken)
    {
        var subscriptions = await db.WebhookSubscriptions.Where(x => x.CompanyId == message.CompanyId && x.IsEnabled)
            .ToListAsync(cancellationToken);
        foreach (var subscription in subscriptions)
        {
            using var events = JsonDocument.Parse(subscription.EventTypesJson);
            if (events.RootElement.ValueKind != JsonValueKind.Array ||
                !events.RootElement.EnumerateArray().Any(x => x.GetString() == message.EventType)) continue;

            var attempt = await db.WebhookDeliveries.CountAsync(x => x.SubscriptionId == subscription.Id &&
                x.OutboxMessageId == message.Id, cancellationToken) + 1;
            var delivery = new WebhookDelivery { CompanyId = message.CompanyId, SubscriptionId = subscription.Id,
                OutboxMessageId = message.Id, AttemptNumber = attempt };
            try
            {
                var uri = new Uri(subscription.EndpointUrl);
                if (uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo))
                    throw new InvalidOperationException("Webhook URL must use HTTPS and cannot contain user-info.");
                var addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost, cancellationToken);
                if (addresses.Length == 0 || addresses.Any(IsPrivateOrLocal))
                    throw new InvalidOperationException("Webhook host resolves to a private or local address.");
                var body = JsonSerializer.Serialize(new { id = message.Id, companyId = message.CompanyId,
                    eventType = message.EventType, occurredAtUtc = message.OccurredAtUtc, payload = message.PayloadJson });
                var bytes = Encoding.UTF8.GetBytes(body);
                var signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(subscription.SigningSecret), bytes)).ToLowerInvariant();
                using var request = new HttpRequestMessage(HttpMethod.Post, uri);
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                request.Headers.Add("X-Ashkan-Event", message.EventType);
                request.Headers.Add("X-Ashkan-Delivery", message.Id.ToString("N"));
                request.Headers.Add("X-Ashkan-Signature", "sha256=" + signature);
                using var response = await clients.CreateClient("webhooks").SendAsync(request, cancellationToken);
                delivery.HttpStatusCode = (int)response.StatusCode;
                delivery.Succeeded = response.IsSuccessStatusCode;
                delivery.ResponseExcerpt = (await response.Content.ReadAsStringAsync(cancellationToken));
                if (delivery.ResponseExcerpt.Length > 1000) delivery.ResponseExcerpt = delivery.ResponseExcerpt[..1000];
                if (!delivery.Succeeded) delivery.ErrorMessage = $"HTTP {(int)response.StatusCode}";
                subscription.LastDeliveryAtUtc = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                delivery.ErrorMessage = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
                logger.LogWarning(ex, "Webhook delivery failed for subscription {SubscriptionId}", subscription.Id);
            }
            db.WebhookDeliveries.Add(delivery);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsPrivateOrLocal(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal || ip.IsIPv6Multicast;
        var b = ip.GetAddressBytes();
        return b[0] == 10 || b[0] == 127 || (b[0] == 169 && b[1] == 254) ||
               (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) ||
               b[0] == 0 || b[0] >= 224;
    }
}
