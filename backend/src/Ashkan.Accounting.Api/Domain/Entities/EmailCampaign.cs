namespace Ashkan.Accounting.Api.Domain.Entities;

public enum EmailCampaignStatus { Scheduled = 1, Queued = 2, Cancelled = 3, Failed = 4, Processing = 5 }

public sealed class EmailCampaign
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Language { get; set; } = "en";
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? TemplateKey { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public DateTime? QueuedAtUtc { get; set; }
    public string? LeaseOwner { get; set; }
    public DateTime? LeaseExpiresAtUtc { get; set; }
    public int DispatchAttemptCount { get; set; }
    public EmailCampaignStatus Status { get; set; } = EmailCampaignStatus.Scheduled;
    public int RecipientCount { get; set; }
    public int SuppressedCount { get; set; }
    public string? LastError { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
