using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/receivables-payables")]
public sealed class ReceivablesPayablesController(AccountingDbContext db) : ControllerBase
{
    [HttpGet("invoices")]
    public async Task<IActionResult> GetOpenInvoices(Guid companyId, [FromQuery] InvoiceKind? kind, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var query = db.Invoices.AsNoTracking().Where(x => x.CompanyId == companyId &&
            (x.Status == InvoiceStatus.Issued || x.Status == InvoiceStatus.PartiallyPaid));
        if (kind.HasValue) query = query.Where(x => x.Kind == kind.Value);
        var rows = await query.OrderBy(x => x.DueDate).Select(x => new
        {
            x.Id, x.Number, x.Kind, x.InvoiceDate, x.DueDate, x.CurrencyCode, x.GrandTotal,
            Settled = db.InvoiceSettlements.Where(s => s.InvoiceId == x.Id).Sum(s => (decimal?)s.Amount) ?? 0m,
            x.PartnerId
        }).ToListAsync(ct);
        return Ok(rows.Select(x => new { x.Id, x.Number, x.Kind, x.InvoiceDate, x.DueDate, x.CurrencyCode,
            x.GrandTotal, x.Settled, Outstanding = x.GrandTotal - x.Settled, x.PartnerId }));
    }

    [HttpPost("allocations")]
    public async Task<IActionResult> Allocate(Guid companyId, AllocationRequest request, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        if (request.Amount <= 0) return BadRequest(new { message = "مبلغ تخصیص باید بزرگ‌تر از صفر باشد." });
        var invoice = await db.Invoices.SingleOrDefaultAsync(x => x.Id == request.InvoiceId && x.CompanyId == companyId, ct);
        if (invoice is null) return NotFound();
        if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled)
            return BadRequest(new { message = "فقط فاکتور صادرشده قابل تسویه است." });

        var transaction = await db.TreasuryTransactions.SingleOrDefaultAsync(x =>
            x.Id == request.TreasuryTransactionId && x.CompanyId == companyId, ct);
        if (transaction is null) return BadRequest(new { message = "تراکنش خزانه‌داری متعلق به شرکت انتخاب‌شده نیست." });

        var expectedType = invoice.Kind is InvoiceKind.Sales or InvoiceKind.SalesReturn
            ? TreasuryTransactionType.Receipt : TreasuryTransactionType.Payment;
        if (transaction.Type != expectedType)
            return BadRequest(new { message = "نوع دریافت یا پرداخت با ماهیت فاکتور سازگار نیست." });
        if (transaction.CurrencyCode != invoice.CurrencyCode)
            return BadRequest(new { message = "ارز تراکنش و فاکتور یکسان نیست." });
        if (await db.InvoiceSettlements.AnyAsync(x => x.TreasuryTransactionId == transaction.Id, ct))
            return Conflict(new { message = "این تراکنش قبلاً به یک فاکتور تخصیص داده شده است." });

        var settled = await db.InvoiceSettlements.Where(x => x.InvoiceId == invoice.Id).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        if (request.Amount > invoice.GrandTotal - settled)
            return BadRequest(new { message = "مبلغ تخصیص از مانده فاکتور بیشتر است." });
        if (request.Amount > transaction.Amount)
            return BadRequest(new { message = "مبلغ تخصیص از مبلغ تراکنش خزانه‌داری بیشتر است." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var actorId)) return Unauthorized();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.InvoiceSettlements.Add(new InvoiceSettlement
        {
            CompanyId = companyId, InvoiceId = invoice.Id, TreasuryTransactionId = transaction.Id,
            Amount = request.Amount, AllocatedByUserId = actorId
        });
        var newSettled = settled + request.Amount;
        invoice.Status = newSettled == invoice.GrandTotal ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new { invoice.Id, invoice.Number, invoice.Status, Settled = newSettled, Outstanding = invoice.GrandTotal - newSettled });
    }

    [HttpGet("aging")]
    public async Task<IActionResult> Aging(Guid companyId, [FromQuery] DateOnly asOf, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var invoices = await db.Invoices.AsNoTracking().Where(x => x.CompanyId == companyId &&
            x.DueDate != null && x.DueDate < asOf && (x.Status == InvoiceStatus.Issued || x.Status == InvoiceStatus.PartiallyPaid))
            .Select(x => new { x.Id, x.Number, x.PartnerId, x.Kind, DueDate = x.DueDate!.Value, x.CurrencyCode, x.GrandTotal,
                Settled = db.InvoiceSettlements.Where(s => s.InvoiceId == x.Id).Sum(s => (decimal?)s.Amount) ?? 0m })
            .ToListAsync(ct);
        return Ok(invoices.Select(x => {
            var days = asOf.DayNumber - x.DueDate.DayNumber;
            var outstanding = x.GrandTotal - x.Settled;
            return new { x.Id, x.Number, x.PartnerId, x.Kind, x.DueDate, x.CurrencyCode, Outstanding = outstanding,
                DaysOverdue = days, Bucket = days <= 30 ? "1-30" : days <= 60 ? "31-60" : days <= 90 ? "61-90" : "90+" };
        }).Where(x => x.Outstanding > 0).OrderByDescending(x => x.DaysOverdue));
    }

    private async Task<bool> CanAccess(Guid companyId, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out var id) && await db.CompanyMemberships.AnyAsync(x =>
            x.CompanyId == companyId && x.UserId == id && x.IsActive, ct);
    }
}
public sealed record AllocationRequest(Guid InvoiceId, Guid TreasuryTransactionId, decimal Amount);
