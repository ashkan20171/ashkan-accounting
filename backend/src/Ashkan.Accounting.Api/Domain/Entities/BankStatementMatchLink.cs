namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class BankStatementMatchLink
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid BankStatementLineId { get; set; }
    public Guid TreasuryTransactionId { get; set; }
    public DateTime MatchedAtUtc { get; set; } = DateTime.UtcNow;
}
