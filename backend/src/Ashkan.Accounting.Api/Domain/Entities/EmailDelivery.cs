namespace Ashkan.Accounting.Api.Domain.Entities;

public enum EmailDeliveryStatus { Pending=1, Sent=2, Failed=3, Delivered=4, Bounced=5, Complained=6, SoftBounced=7 }

public sealed class EmailDelivery
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid OutboxMessageId { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Language { get; set; } = "en";
    public EmailDeliveryStatus Status { get; set; } = EmailDeliveryStatus.Pending;
    public int AttemptCount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SentAtUtc { get; set; }
    public string? LastError { get; set; }
    public string? Provider { get; set; }
    public string? ProviderMessageId { get; set; }
}
