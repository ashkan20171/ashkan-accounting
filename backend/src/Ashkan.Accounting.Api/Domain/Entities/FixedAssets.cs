namespace Ashkan.Accounting.Api.Domain.Entities;

public enum DepreciationMethod { StraightLine = 1, DecliningBalance = 2 }
public enum FixedAssetStatus { Draft = 1, Active = 2, Disposed = 3, Sold = 4 }
public enum AssetEventKind { Acquisition = 1, Transfer = 2, Depreciation = 3, Disposal = 4, Sale = 5 }

public sealed class FixedAssetCategory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? AssetAccountCode { get; set; }
    public string? AccumulatedDepreciationAccountCode { get; set; }
    public string? DepreciationExpenseAccountCode { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class FixedAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid CategoryId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CostCenterId { get; set; }
    public string AssetNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? SerialNumber { get; set; }
    public string? Location { get; set; }
    public string? Custodian { get; set; }
    public DateOnly AcquisitionDate { get; set; }
    public DateOnly DepreciationStartDate { get; set; }
    public decimal AcquisitionCost { get; set; }
    public decimal ResidualValue { get; set; }
    public int UsefulLifeMonths { get; set; }
    public DepreciationMethod DepreciationMethod { get; set; } = DepreciationMethod.StraightLine;
    public decimal? DecliningRatePercent { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public FixedAssetStatus Status { get; set; } = FixedAssetStatus.Draft;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AssetDepreciation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid FixedAssetId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string PeriodCode { get; set; } = "";
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public decimal AccumulatedAmount { get; set; }
    public decimal BookValueAfter { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FixedAssetEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid FixedAssetId { get; set; }
    public AssetEventKind Kind { get; set; }
    public DateOnly EventDate { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public decimal? Proceeds { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
