namespace Ashkan.Accounting.Api.Domain.Entities;

public enum StockMovementType { Opening = 1, PurchaseReceipt = 2, SalesIssue = 3, TransferIn = 4, TransferOut = 5, AdjustmentIn = 6, AdjustmentOut = 7, PurchaseReturn = 8, SalesReturn = 9 }

public sealed class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "عدد";
    public decimal ReorderLevel { get; set; }
    public decimal AverageCost { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Warehouse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public bool IsActive { get; set; } = true;
}

// Immutable stock ledger. Corrections are made by posting a compensating movement.
public sealed class StockMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid? DestinationWarehouseId { get; set; }
    public StockMovementType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public DateOnly MovementDate { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public Guid? ReversalOfMovementId { get; set; }
    public Guid? JournalEntryId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CostCenterId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
