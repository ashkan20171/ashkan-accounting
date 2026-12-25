namespace Ashkan.Accounting.Api.Domain.Entities;

public enum CashFlowDirection { Inflow = 1, Outflow = 2 }
public enum CashForecastScenario { Base = 1, Optimistic = 2, Pessimistic = 3 }

public sealed class CashOpeningBalance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public DateOnly AsOfDate { get; set; }
    public decimal Amount { get; set; }
    public string? Source { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CashForecastItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Title { get; set; } = string.Empty;
    public CashFlowDirection Direction { get; set; }
    public DateOnly ExpectedDate { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public decimal ProbabilityPercent { get; set; } = 100m;
    public CashForecastScenario Scenario { get; set; } = CashForecastScenario.Base;
    public Guid? ProjectId { get; set; }
    public Guid? CostCenterId { get; set; }
    public bool IsConfirmed { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
