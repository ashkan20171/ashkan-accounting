namespace Ashkan.Accounting.Api.Domain.Entities;

/// <summary>Partial allocation bridge. Legacy BankStatementMatchLinks remain intact for Phase 23 matches.</summary>
public sealed class BankStatementAllocation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid BankStatementLineId { get; set; }
    public Guid TreasuryTransactionId { get; set; }
    public decimal AllocatedAmount { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid CreatedByUserId { get; set; }
}
