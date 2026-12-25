namespace Ashkan.Accounting.Api.Domain.Entities;

public enum BankAccountingEventType { BankFee = 1, FxGain = 2, FxLoss = 3, ReconciliationAdjustment = 4 }

/// <summary>Idempotency and audit record for a generated treasury journal draft.</summary>
public sealed class BankAccountingPosting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid BankAccountId { get; set; }
    public Guid FiscalYearId { get; set; }
    public Guid JournalEntryId { get; set; }
    public BankAccountingEventType EventType { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "IRR";
    public decimal ForeignAmount { get; set; }
    public decimal BaseAmount { get; set; }
    public decimal? ExchangeRate { get; set; }
    public DateOnly PostingDate { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
