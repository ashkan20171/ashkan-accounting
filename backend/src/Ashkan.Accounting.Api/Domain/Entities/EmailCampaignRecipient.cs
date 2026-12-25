using System.ComponentModel.DataAnnotations;

namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class EmailCampaignRecipient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid CampaignId { get; set; }
    public Guid UserId { get; set; }
    public Guid OutboxMessageId { get; set; }
    [MaxLength(254)] public string Email { get; set; } = string.Empty;
    [MaxLength(24)] public string Status { get; set; } = "Queued";
    public int AttemptCount { get; set; }
    public DateTime QueuedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    [MaxLength(1000)] public string? LastError { get; set; }
}
