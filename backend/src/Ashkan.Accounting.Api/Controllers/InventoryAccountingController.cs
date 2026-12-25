using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/inventory/accounting")]
public sealed class InventoryAccountingController(AccountingDbContext db) : ControllerBase
{
    [HttpGet("mapping")]
    public async Task<IActionResult> GetMapping(Guid companyId, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var x = await db.InventoryAccountMappings.AsNoTracking().SingleOrDefaultAsync(m => m.CompanyId == companyId, ct);
        return x is null ? NotFound() : Ok(new MappingDto(x.InventoryAccountId, x.CostOfGoodsSoldAccountId, x.GoodsReceivedNotInvoicedAccountId, x.InventoryAdjustmentAccountId, x.SalesReturnsAccountId));
    }

    [HttpPut("mapping")]
    public async Task<IActionResult> SaveMapping(Guid companyId, MappingRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var ids = new[] { request.InventoryAccountId, request.CostOfGoodsSoldAccountId, request.GoodsReceivedNotInvoicedAccountId, request.InventoryAdjustmentAccountId, request.SalesReturnsAccountId }.Distinct().ToArray();
        var accounts = await db.Accounts.Where(a => a.CompanyId == companyId && ids.Contains(a.Id) && a.IsActive && a.AllowsPosting).Select(a => a.Id).ToListAsync(ct);
        if (accounts.Count != ids.Length) return BadRequest(new { message = "تمام حساب‌ها باید متعلق به شرکت، فعال و ثبت‌پذیر باشند." });
        var mapping = await db.InventoryAccountMappings.SingleOrDefaultAsync(x => x.CompanyId == companyId, ct);
        if (mapping is null) { mapping = new InventoryAccountMapping { CompanyId = companyId }; db.InventoryAccountMappings.Add(mapping); }
        mapping.InventoryAccountId = request.InventoryAccountId;
        mapping.CostOfGoodsSoldAccountId = request.CostOfGoodsSoldAccountId;
        mapping.GoodsReceivedNotInvoicedAccountId = request.GoodsReceivedNotInvoicedAccountId;
        mapping.InventoryAdjustmentAccountId = request.InventoryAdjustmentAccountId;
        mapping.SalesReturnsAccountId = request.SalesReturnsAccountId;
        mapping.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new MappingDto(mapping.InventoryAccountId, mapping.CostOfGoodsSoldAccountId, mapping.GoodsReceivedNotInvoicedAccountId, mapping.InventoryAdjustmentAccountId, mapping.SalesReturnsAccountId));
    }

    [HttpPost("post-movements")]
    public async Task<IActionResult> PostMovements(Guid companyId, PostMovementsRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (request.MovementIds.Count is < 1 or > 200 || request.MovementIds.Distinct().Count() != request.MovementIds.Count)
            return BadRequest(new { message = "تعداد شناسه گردش‌ها باید بین ۱ تا ۲۰۰ و بدون تکرار باشد." });

        var fiscalYear = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == request.FiscalYearId && x.CompanyId == companyId && !x.IsClosed, ct);
        if (fiscalYear is null) return BadRequest(new { message = "سال مالی معتبر یا باز انتخاب نشده است." });
        var mapping = await db.InventoryAccountMappings.SingleOrDefaultAsync(x => x.CompanyId == companyId, ct);
        if (mapping is null) return Conflict(new { message = "ابتدا حساب‌های واسط انبار را در تنظیمات حسابداری انبار تعریف کنید." });

        if (request.ProjectId.HasValue && !await db.Projects.AnyAsync(x=>x.Id==request.ProjectId && x.CompanyId==companyId && x.Status!=ProjectStatus.Cancelled,ct)) return BadRequest(new {message="پروژه معتبر نیست."});
        if (request.CostCenterId.HasValue && !await db.CostCenters.AnyAsync(x=>x.Id==request.CostCenterId && x.CompanyId==companyId && x.IsActive,ct)) return BadRequest(new {message="مرکز هزینه معتبر نیست."});
        var movements = await db.StockMovements.Where(x => x.CompanyId == companyId && request.MovementIds.Contains(x.Id)).OrderBy(x => x.MovementDate).ToListAsync(ct);
        if (movements.Count != request.MovementIds.Count) return BadRequest(new { message = "یک یا چند گردش انبار یافت نشد." });
        if (movements.Any(x => x.MovementDate < fiscalYear.StartDate || x.MovementDate > fiscalYear.EndDate))
            return BadRequest(new { message = "تاریخ تمام گردش‌ها باید داخل سال مالی انتخاب‌شده باشد." });
        if (movements.Any(x => x.JournalEntryId.HasValue || db.InventoryPostingBatches.Any(b => b.StockMovementId == x.Id)))
            return Conflict(new { message = "حداقل یکی از گردش‌ها قبلاً به حسابداری منتقل شده است." });
        if (movements.Any(x => x.Type is StockMovementType.TransferIn or StockMovementType.TransferOut))
            return BadRequest(new { message = "انتقال بین انبارهای یک شرکت اثر خالص بر موجودی کل ندارد و نباید سند حسابداری مستقل ایجاد کند." });

        var requiredAccountIds = new[] { mapping.InventoryAccountId, mapping.CostOfGoodsSoldAccountId, mapping.GoodsReceivedNotInvoicedAccountId, mapping.InventoryAdjustmentAccountId, mapping.SalesReturnsAccountId };
        var accounts = await db.Accounts.Where(a => a.CompanyId == companyId && requiredAccountIds.Contains(a.Id) && a.IsActive && a.AllowsPosting).ToDictionaryAsync(a => a.Id, ct);
        if (accounts.Count != requiredAccountIds.Distinct().Count()) return Conflict(new { message = "نگاشت حساب‌ها ناقص است؛ حساب‌های فعال و ثبت‌پذیر را بررسی کنید." });

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var created = new List<Guid>();
        foreach (var movement in movements)
        {
            var (debit, credit, description) = ResolveAccounts(movement, mapping);
            if (debit == Guid.Empty || credit == Guid.Empty || movement.TotalCost <= 0)
                return BadRequest(new { message = $"گردش {movement.Id} فاقد نوع یا بهای قابل ثبت است." });
            var entry = new JournalEntry
            {
                CompanyId = companyId, FiscalYearId = fiscalYear.Id,
                Number = $"INV-{movement.Id:N}"[..16].ToUpperInvariant(),
                EntryDate = movement.MovementDate, Description = $"{description} - {movement.Reference}", Status = JournalEntryStatus.Draft,
                Lines = new List<JournalEntryLine>
                {
                    new() { AccountId = debit, Debit = movement.TotalCost, Credit = 0, Description = description, ProjectId=request.ProjectId, CostCenterId=request.CostCenterId },
                    new() { AccountId = credit, Debit = 0, Credit = movement.TotalCost, Description = description, ProjectId=request.ProjectId, CostCenterId=request.CostCenterId }
                }
            };
            db.JournalEntries.Add(entry);
            movement.JournalEntryId = entry.Id; movement.ProjectId=request.ProjectId; movement.CostCenterId=request.CostCenterId;
            db.InventoryPostingBatches.Add(new InventoryPostingBatch { CompanyId = companyId, FiscalYearId = fiscalYear.Id, StockMovementId = movement.Id, JournalEntryId = entry.Id });
            created.Add(entry.Id);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new { createdCount = created.Count, journalEntryIds = created, status = "Draft", message = "اسناد پیش‌نویس ایجاد شدند؛ برای قطعی‌سازی باید گردش تأیید حسابداری طی شود." });
    }

    [HttpGet("valuation")]
    public async Task<IActionResult> Valuation(Guid companyId, [FromQuery] DateOnly? asOf, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var date = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var rows = await db.StockMovements.AsNoTracking().Where(x => x.CompanyId == companyId && x.MovementDate <= date).ToListAsync(ct);
        var products = await db.Products.AsNoTracking().Where(x => x.CompanyId == companyId).ToListAsync(ct);
        var result = products.Select(p =>
        {
            var movements = rows.Where(m => m.ProductId == p.Id);
            var quantity = movements.Sum(m => m.Type is StockMovementType.SalesIssue or StockMovementType.TransferOut or StockMovementType.AdjustmentOut or StockMovementType.PurchaseReturn ? -m.Quantity : m.Type is StockMovementType.PurchaseReceipt or StockMovementType.TransferIn or StockMovementType.AdjustmentIn or StockMovementType.SalesReturn ? m.Quantity : 0);
            var value = movements.Sum(m => m.Type is StockMovementType.PurchaseReceipt or StockMovementType.AdjustmentIn or StockMovementType.SalesReturn ? m.TotalCost : m.Type is StockMovementType.SalesIssue or StockMovementType.AdjustmentOut or StockMovementType.PurchaseReturn ? -m.TotalCost : 0);
            return new { p.Id, p.Sku, p.Name, Quantity = quantity, InventoryValue = decimal.Round(value, 4), AverageUnitCost = quantity == 0 ? 0 : decimal.Round(value / quantity, 4) };
        }).ToList();
        return Ok(new { asOf = date, items = result, totalValue = result.Sum(x => x.InventoryValue) });
    }

    private static (Guid Debit, Guid Credit, string Description) ResolveAccounts(StockMovement m, InventoryAccountMapping a) => m.Type switch
    {
        StockMovementType.PurchaseReceipt => (a.InventoryAccountId, a.GoodsReceivedNotInvoicedAccountId, "رسید خرید انبار"),
        StockMovementType.SalesIssue => (a.CostOfGoodsSoldAccountId, a.InventoryAccountId, "بهای تمام‌شده کالای فروش‌رفته"),
        StockMovementType.AdjustmentIn => (a.InventoryAccountId, a.InventoryAdjustmentAccountId, "افزایش تعدیل موجودی"),
        StockMovementType.AdjustmentOut => (a.InventoryAdjustmentAccountId, a.InventoryAccountId, "کاهش تعدیل موجودی"),
        StockMovementType.SalesReturn => (a.InventoryAccountId, a.SalesReturnsAccountId, "برگشت از فروش - بازگشت موجودی"),
        StockMovementType.PurchaseReturn => (a.GoodsReceivedNotInvoicedAccountId, a.InventoryAccountId, "برگشت از خرید"),
        _ => (Guid.Empty, Guid.Empty, "نوع گردش فاقد ثبت مستقیم حسابداری است")
    };
    private async Task<bool> CanAccess(Guid id, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsMemberAsync(db, uid, id, ct);
    private async Task<bool> IsAdmin(Guid id, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsCompanyAdminAsync(db, uid, id, ct);
}

public sealed record MappingRequest(Guid InventoryAccountId, Guid CostOfGoodsSoldAccountId, Guid GoodsReceivedNotInvoicedAccountId, Guid InventoryAdjustmentAccountId, Guid SalesReturnsAccountId);
public sealed record MappingDto(Guid InventoryAccountId, Guid CostOfGoodsSoldAccountId, Guid GoodsReceivedNotInvoicedAccountId, Guid InventoryAdjustmentAccountId, Guid SalesReturnsAccountId);
public sealed record PostMovementsRequest([Required] Guid FiscalYearId, [Required, MinLength(1)] List<Guid> MovementIds, Guid? ProjectId=null, Guid? CostCenterId=null);
