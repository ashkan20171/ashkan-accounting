namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class BankStatementLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid BankAccountId { get; set; }
    public DateOnly TransactionDate { get; set; }
    public string ExternalReference { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public Guid? MatchedTreasuryTransactionId { get; set; }
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? MatchedAtUtc { get; set; }
    public Guid? MatchedByUserId { get; set; }
}
