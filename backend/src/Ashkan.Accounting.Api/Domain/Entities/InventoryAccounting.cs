namespace Ashkan.Accounting.Api.Domain.Entities;

/// <summary>Company-level control accounts used when inventory movements are posted to the ledger.</summary>
public sealed class InventoryAccountMapping
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid InventoryAccountId { get; set; }
    public Guid CostOfGoodsSoldAccountId { get; set; }
    public Guid GoodsReceivedNotInvoicedAccountId { get; set; }
    public Guid InventoryAdjustmentAccountId { get; set; }
    public Guid SalesReturnsAccountId { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class InventoryPostingBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public Guid StockMovementId { get; set; }
    public Guid JournalEntryId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
