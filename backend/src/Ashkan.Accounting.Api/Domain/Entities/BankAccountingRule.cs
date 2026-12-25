namespace Ashkan.Accounting.Api.Domain.Entities;
/// <summary>Company-scoped deterministic rule. Evaluation proposes accounts and never posts journals.</summary>
public sealed class BankAccountingRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public BankAccountingEventType EventType { get; set; }
    public string? DescriptionContains { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal? MinimumAmount { get; set; }
    public decimal? MaximumAmount { get; set; }
    public Guid DebitAccountId { get; set; }
    public Guid CreditAccountId { get; set; }
    public int Priority { get; set; } = 100;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsEnabled { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid CreatedByUserId { get; set; }
}
