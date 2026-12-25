namespace Ashkan.Accounting.Api.Domain.Entities;
public enum BankAccountingJobStatus { Queued=1, Processing=2, DraftCreated=3, AwaitingApproval=4, Failed=5, DeadLettered=6 }
public sealed class BankAccountingAutomationJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid CreatedByUserIdForWorker { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public BankAccountingEventType EventType { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "IRR";
    public decimal ForeignAmount { get; set; }
    public decimal BaseAmount { get; set; }
    public decimal? ExchangeRate { get; set; }
    public Guid BankAccountId { get; set; }
    public Guid FiscalYearId { get; set; }
    public DateOnly EventDate { get; set; }
    public BankAccountingJobStatus Status { get; set; } = BankAccountingJobStatus.Queued;
    public Guid? MatchedRuleId { get; set; }
    public Guid? JournalEntryId { get; set; }
    public Guid? WorkflowApprovalId { get; set; }
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public DateTime? NextAttemptAtUtc { get; set; }
    public string? LeaseOwner { get; set; }
    public DateTime? LeaseExpiresAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? DeadLetteredAtUtc { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
