using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/inventory")]
public sealed class InventoryController(AccountingDbContext db) : ControllerBase
{
    [HttpGet("products")]
    public async Task<IActionResult> Products(Guid companyId, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var rows = await db.Products.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Sku).Select(x => new ProductDto(x.Id, x.Sku, x.Name, x.Unit, x.ReorderLevel, x.AverageCost, x.IsActive)).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct(Guid companyId, ProductRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var sku = request.Sku.Trim();
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(sku) || request.ReorderLevel < 0) return BadRequest(new { message = "اطلاعات کالا معتبر نیست." });
        if (await db.Products.AnyAsync(x => x.CompanyId == companyId && x.Sku == sku, ct)) return Conflict(new { message = "کد کالا تکراری است." });
        var item = new Product { CompanyId = companyId, Sku = sku, Name = request.Name.Trim(), Unit = request.Unit.Trim(), ReorderLevel = request.ReorderLevel };
        db.Products.Add(item); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Products), new { companyId }, ToDto(item));
    }

    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses(Guid companyId, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        return Ok(await db.Warehouses.AsNoTracking().Where(x => x.CompanyId == companyId).OrderBy(x => x.Code)
            .Select(x => new WarehouseDto(x.Id, x.Code, x.Name, x.BranchId, x.IsActive)).ToListAsync(ct));
    }

    [HttpPost("warehouses")]
    public async Task<IActionResult> CreateWarehouse(Guid companyId, WarehouseRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var code = request.Code.Trim();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { message = "کد و نام انبار الزامی است." });
        if (await db.Warehouses.AnyAsync(x => x.CompanyId == companyId && x.Code == code, ct)) return Conflict(new { message = "کد انبار تکراری است." });
        if (request.BranchId is Guid branchId && !await db.Branches.AnyAsync(x => x.Id == branchId && x.CompanyId == companyId && x.IsActive, ct)) return BadRequest(new { message = "شعبه انتخاب‌شده معتبر نیست." });
        var warehouse = new Warehouse { CompanyId = companyId, Code = code, Name = request.Name.Trim(), BranchId = request.BranchId };
        db.Warehouses.Add(warehouse); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Warehouses), new { companyId }, new WarehouseDto(warehouse.Id, warehouse.Code, warehouse.Name, warehouse.BranchId, warehouse.IsActive));
    }

    [HttpGet("stock")]
    public async Task<IActionResult> Stock(Guid companyId, [FromQuery] Guid? warehouseId, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var q = db.StockMovements.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId || x.DestinationWarehouseId == warehouseId);
        var movements = await q.ToListAsync(ct);
        var products = await db.Products.AsNoTracking().Where(x => x.CompanyId == companyId).ToListAsync(ct);
        var warehouses = await db.Warehouses.AsNoTracking().Where(x => x.CompanyId == companyId).ToListAsync(ct);
        var rows = (from p in products from w in warehouses where !warehouseId.HasValue || w.Id == warehouseId.Value
                    let qty = movements.Where(m => m.ProductId == p.Id).Sum(m => QuantityAtWarehouse(m, w.Id))
                    select new StockDto(p.Id, p.Sku, p.Name, w.Id, w.Name, qty, p.AverageCost, decimal.Round(qty * p.AverageCost, 4), p.ReorderLevel, qty <= p.ReorderLevel)).ToList();
        return Ok(rows);
    }

    [HttpPost("movements/receipt")]
    public Task<IActionResult> Receipt(Guid companyId, StockMovementRequest request, CancellationToken ct) => PostMovement(companyId, request, StockMovementType.PurchaseReceipt, ct);

    [HttpPost("movements/issue")]
    public Task<IActionResult> Issue(Guid companyId, StockMovementRequest request, CancellationToken ct) => PostMovement(companyId, request, StockMovementType.SalesIssue, ct);

    [HttpPost("movements/adjustment")]
    public async Task<IActionResult> Adjust(Guid companyId, StockAdjustmentRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (request.Quantity <= 0) return BadRequest(new { message = "مقدار تعدیل باید مثبت باشد." });
        var movement = new StockMovementRequest(request.ProductId, request.WarehouseId, request.Quantity, request.UnitCost, request.MovementDate, request.Reference, request.Notes);
        return await PostMovement(companyId, movement, request.Increase ? StockMovementType.AdjustmentIn : StockMovementType.AdjustmentOut, ct);
    }

    [HttpPost("movements/transfer")]
    public async Task<IActionResult> Transfer(Guid companyId, StockTransferRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (request.SourceWarehouseId == request.DestinationWarehouseId || request.Quantity <= 0) return BadRequest(new { message = "مبدأ، مقصد یا مقدار انتقال معتبر نیست." });
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == request.ProductId && x.CompanyId == companyId && x.IsActive, ct);
        var source = await db.Warehouses.SingleOrDefaultAsync(x => x.Id == request.SourceWarehouseId && x.CompanyId == companyId && x.IsActive, ct);
        var target = await db.Warehouses.SingleOrDefaultAsync(x => x.Id == request.DestinationWarehouseId && x.CompanyId == companyId && x.IsActive, ct);
        if (product is null || source is null || target is null) return BadRequest(new { message = "کالا یا انبار معتبر نیست." });
        var available = await GetBalance(companyId, product.Id, source.Id, ct);
        if (available < request.Quantity) return Conflict(new { message = "موجودی انبار مبدأ کافی نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var cost = product.AverageCost;
        db.StockMovements.Add(new StockMovement { CompanyId = companyId, ProductId = product.Id, WarehouseId = source.Id, DestinationWarehouseId = target.Id, Type = StockMovementType.TransferOut, Quantity = request.Quantity, UnitCost = cost, TotalCost = request.Quantity * cost, MovementDate = request.MovementDate, Reference = request.Reference.Trim(), Notes = request.Notes?.Trim() });
        db.StockMovements.Add(new StockMovement { CompanyId = companyId, ProductId = product.Id, WarehouseId = target.Id, Type = StockMovementType.TransferIn, Quantity = request.Quantity, UnitCost = cost, TotalCost = request.Quantity * cost, MovementDate = request.MovementDate, Reference = request.Reference.Trim(), Notes = request.Notes?.Trim() });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { message = "انتقال انبار با موفقیت ثبت شد.", quantity = request.Quantity, unitCost = cost });
    }

    [HttpGet("movements")]
    public async Task<IActionResult> Movements(Guid companyId, [FromQuery] Guid? productId, [FromQuery] Guid? warehouseId, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var q = db.StockMovements.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (productId.HasValue) q = q.Where(x => x.ProductId == productId);
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId || x.DestinationWarehouseId == warehouseId);
        var rows = await q.OrderByDescending(x => x.MovementDate).ThenByDescending(x => x.CreatedAtUtc).Take(1000)
            .Select(x => new MovementDto(x.Id, x.ProductId, x.WarehouseId, x.DestinationWarehouseId, x.Type, x.Quantity, x.UnitCost, x.TotalCost, x.MovementDate, x.Reference, x.Notes)).ToListAsync(ct);
        return Ok(rows);
    }

    private async Task<IActionResult> PostMovement(Guid companyId, StockMovementRequest request, StockMovementType type, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (request.Quantity <= 0 || request.UnitCost < 0 || string.IsNullOrWhiteSpace(request.Reference)) return BadRequest(new { message = "مقادیر گردش انبار معتبر نیست." });
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == request.ProductId && x.CompanyId == companyId && x.IsActive, ct);
        var warehouse = await db.Warehouses.SingleOrDefaultAsync(x => x.Id == request.WarehouseId && x.CompanyId == companyId && x.IsActive, ct);
        if (product is null || warehouse is null) return BadRequest(new { message = "کالا یا انبار معتبر نیست." });
        var isInbound = type is StockMovementType.PurchaseReceipt or StockMovementType.AdjustmentIn;
        var available = await GetBalance(companyId, product.Id, warehouse.Id, ct);
        if (!isInbound && available < request.Quantity) return Conflict(new { message = "موجودی کافی نیست؛ خروج منفی مجاز نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var cost = isInbound ? request.UnitCost : product.AverageCost;
        if (isInbound)
        {
            var companyBalance = await GetCompanyBalance(companyId, product.Id, ct);
            var value = companyBalance * product.AverageCost + request.Quantity * request.UnitCost;
            product.AverageCost = decimal.Round(value / (companyBalance + request.Quantity), 4, MidpointRounding.AwayFromZero);
        }
        var movement = new StockMovement { CompanyId = companyId, ProductId = product.Id, WarehouseId = warehouse.Id, Type = type, Quantity = request.Quantity, UnitCost = cost, TotalCost = decimal.Round(request.Quantity * cost, 4), MovementDate = request.MovementDate, Reference = request.Reference.Trim(), Notes = request.Notes?.Trim() };
        db.StockMovements.Add(movement); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new MovementDto(movement.Id, movement.ProductId, movement.WarehouseId, null, movement.Type, movement.Quantity, movement.UnitCost, movement.TotalCost, movement.MovementDate, movement.Reference, movement.Notes));
    }

    private async Task<decimal> GetBalance(Guid companyId, Guid productId, Guid warehouseId, CancellationToken ct)
    {
        var rows = await db.StockMovements.AsNoTracking().Where(x => x.CompanyId == companyId && x.ProductId == productId && (x.WarehouseId == warehouseId || x.DestinationWarehouseId == warehouseId)).ToListAsync(ct);
        return rows.Sum(x => QuantityAtWarehouse(x, warehouseId));
    }
    private async Task<decimal> GetCompanyBalance(Guid companyId, Guid productId, CancellationToken ct)
    {
        var rows = await db.StockMovements.AsNoTracking().Where(x => x.CompanyId == companyId && x.ProductId == productId).ToListAsync(ct);
        return rows.Sum(x => QuantityAtCompany(x));
    }
    private static decimal QuantityAtWarehouse(StockMovement x, Guid warehouseId) =>
        (x.WarehouseId == warehouseId ? (x.Type is StockMovementType.SalesIssue or StockMovementType.TransferOut or StockMovementType.AdjustmentOut or StockMovementType.PurchaseReturn ? -x.Quantity : x.Quantity) : 0)
        + (x.DestinationWarehouseId == warehouseId && x.Type == StockMovementType.TransferOut ? x.Quantity : 0);
    private static decimal QuantityAtCompany(StockMovement x) => x.Type is StockMovementType.PurchaseReceipt or StockMovementType.AdjustmentIn or StockMovementType.SalesReturn ? x.Quantity : x.Type is StockMovementType.SalesIssue or StockMovementType.AdjustmentOut or StockMovementType.PurchaseReturn ? -x.Quantity : 0;
    private async Task<bool> CanAccess(Guid id, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsMemberAsync(db, uid, id, ct);
    private async Task<bool> IsAdmin(Guid id, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsCompanyAdminAsync(db, uid, id, ct);
    private static ProductDto ToDto(Product x) => new(x.Id, x.Sku, x.Name, x.Unit, x.ReorderLevel, x.AverageCost, x.IsActive);
}

public sealed record ProductRequest([Required, StringLength(50)] string Sku, [Required, StringLength(200)] string Name, [Required, StringLength(30)] string Unit, decimal ReorderLevel = 0);
public sealed record ProductDto(Guid Id, string Sku, string Name, string Unit, decimal ReorderLevel, decimal AverageCost, bool IsActive);
public sealed record WarehouseRequest([Required, StringLength(30)] string Code, [Required, StringLength(160)] string Name, Guid? BranchId);
public sealed record WarehouseDto(Guid Id, string Code, string Name, Guid? BranchId, bool IsActive);
public sealed record StockMovementRequest(Guid ProductId, Guid WarehouseId, decimal Quantity, decimal UnitCost, DateOnly MovementDate, [Required, StringLength(80)] string Reference, string? Notes);
public sealed record StockAdjustmentRequest(Guid ProductId, Guid WarehouseId, decimal Quantity, decimal UnitCost, DateOnly MovementDate, bool Increase, string Reference, string? Notes);
public sealed record StockTransferRequest(Guid ProductId, Guid SourceWarehouseId, Guid DestinationWarehouseId, decimal Quantity, DateOnly MovementDate, string Reference, string? Notes);
public sealed record StockDto(Guid ProductId, string Sku, string ProductName, Guid WarehouseId, string WarehouseName, decimal Quantity, decimal AverageCost, decimal InventoryValue, decimal ReorderLevel, bool NeedsReorder);
public sealed record MovementDto(Guid Id, Guid ProductId, Guid WarehouseId, Guid? DestinationWarehouseId, StockMovementType Type, decimal Quantity, decimal UnitCost, decimal TotalCost, DateOnly MovementDate, string Reference, string? Notes);
