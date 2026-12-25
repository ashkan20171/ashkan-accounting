using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/tax")]
public sealed class TaxReportsController(AccountingDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(Guid companyId, [FromQuery] Guid fiscalYearId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!await db.FiscalYears.AnyAsync(x => x.Id == fiscalYearId && x.CompanyId == companyId, ct))
            return BadRequest(new { message = "سال مالی معتبر نیست." });

        var invoices = db.Invoices.AsNoTracking().Where(x =>
            x.CompanyId == companyId && x.FiscalYearId == fiscalYearId &&
            x.Status != InvoiceStatus.Draft && x.Status != InvoiceStatus.Cancelled &&
            x.Kind != InvoiceKind.Proforma);

        var rows = await invoices
            .GroupBy(x => new { x.Kind, x.CurrencyCode })
            .Select(g => new TaxSummaryRow(g.Key.Kind, g.Key.CurrencyCode,
                g.Sum(x => x.Subtotal), g.Sum(x => x.DiscountTotal), g.Sum(x => x.TaxTotal), g.Sum(x => x.GrandTotal), g.Count()))
            .OrderBy(x => x.Kind).ThenBy(x => x.CurrencyCode).ToListAsync(ct);

        return Ok(new {
            companyId, fiscalYearId, rows,
            totals = new {
                salesTax = rows.Where(x => x.Kind == InvoiceKind.Sales).Sum(x => x.Tax),
                purchaseTax = rows.Where(x => x.Kind == InvoiceKind.Purchase).Sum(x => x.Tax),
                salesReturnsTax = rows.Where(x => x.Kind == InvoiceKind.SalesReturn).Sum(x => x.Tax),
                purchaseReturnsTax = rows.Where(x => x.Kind == InvoiceKind.PurchaseReturn).Sum(x => x.Tax)
            },
            note = "این خروجی خلاصه مالیات ثبت‌شده روی فاکتورهاست و به‌تنهایی اظهارنامه قانونی یا محاسبه اعتبار مالیاتی قطعی محسوب نمی‌شود."
        });
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> Transactions(Guid companyId, [FromQuery] Guid fiscalYearId,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!await db.FiscalYears.AnyAsync(x => x.Id == fiscalYearId && x.CompanyId == companyId, ct))
            return BadRequest(new { message = "سال مالی معتبر نیست." });
        var query = db.Invoices.AsNoTracking().Where(x => x.CompanyId == companyId &&
            x.FiscalYearId == fiscalYearId && x.Status != InvoiceStatus.Draft &&
            x.Status != InvoiceStatus.Cancelled && x.Kind != InvoiceKind.Proforma);
        if (from.HasValue) query = query.Where(x => x.InvoiceDate >= from.Value);
        if (to.HasValue) query = query.Where(x => x.InvoiceDate <= to.Value);
        var rows = await query.OrderBy(x => x.InvoiceDate).ThenBy(x => x.Number)
            .Select(x => new TaxTransactionRow(x.InvoiceDate, x.Number, x.Kind, x.CurrencyCode,
                x.Subtotal, x.DiscountTotal, x.TaxTotal, x.GrandTotal))
            .Take(5000).ToListAsync(ct);
        return Ok(rows);
    }

    private async Task<bool> IsMember(Guid companyId, CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User, out var userId) &&
        await CompanyAccess.IsMemberAsync(db, userId, companyId, ct);
}
public sealed record TaxSummaryRow(InvoiceKind Kind, string CurrencyCode, decimal Subtotal, decimal Discount, decimal Tax, decimal Total, int InvoiceCount);
public sealed record TaxTransactionRow(DateOnly Date, string Number, InvoiceKind Kind, string CurrencyCode, decimal Subtotal, decimal Discount, decimal Tax, decimal Total);
