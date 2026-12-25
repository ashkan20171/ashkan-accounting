namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class BankReconciliationPeriod
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid BankAccountId { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal ClosingBalance { get; set; }
    public decimal StatementMovement { get; set; }
    public decimal CalculatedClosingBalance { get; set; }
    public decimal Difference { get; set; }
    public string Status { get; set; } = "Open";
    public string? Notes { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
