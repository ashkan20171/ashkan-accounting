namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class InvoiceSettlement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public Guid TreasuryTransactionId { get; set; }
    public TreasuryTransaction TreasuryTransaction { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime AllocatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid AllocatedByUserId { get; set; }
}
