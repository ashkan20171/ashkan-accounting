namespace Ashkan.Accounting.Api.Domain.Entities;

public enum TreasuryTransactionType { Receipt = 1, Payment = 2, Transfer = 3 }
public enum TreasuryChannel { Cash = 1, Bank = 2 }
public enum PaymentLifecycleStatus { Draft = 1, PendingApproval = 2, Approved = 3, Executed = 4, Settled = 5, Cancelled = 6 }

public sealed class TreasuryTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? BankAccountId { get; set; }
    public Guid? JournalEntryId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CostCenterId { get; set; }
    public TreasuryTransactionType Type { get; set; }
    public PaymentLifecycleStatus PaymentStatus { get; set; } = PaymentLifecycleStatus.Draft;
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? ExecutedAtUtc { get; set; }
    public DateTime? SettledAtUtc { get; set; }
    public string? BankExecutionReference { get; set; }
    public TreasuryChannel Channel { get; set; }
    public DateOnly TransactionDate { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public string ReferenceNumber { get; set; } = string.Empty;
    public string? Counterparty { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
