using System.ComponentModel.DataAnnotations;

namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class EmailProviderEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(160)] public string ProviderEventId { get; set; } = string.Empty;
    [MaxLength(40)] public string EventType { get; set; } = string.Empty;
    public Guid OutboxMessageId { get; set; }
    public Guid CompanyId { get; set; }
    [MaxLength(254)] public string Recipient { get; set; } = string.Empty;
    public DateTime ProviderOccurredAtUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(1000)] public string? Detail { get; set; }
}
