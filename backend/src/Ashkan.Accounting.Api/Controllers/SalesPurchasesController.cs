using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/commerce")]
public sealed class SalesPurchasesController(AccountingDbContext db) : ControllerBase
{
    [HttpGet("partners")]
    public async Task<IActionResult> Partners(Guid companyId, [FromQuery] PartnerKind? kind, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var q = db.BusinessPartners.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (kind.HasValue) q = q.Where(x => x.Kind == kind || x.Kind == PartnerKind.Both);
        return Ok(await q.OrderBy(x => x.Name).Select(x => new PartnerDto(x.Id,x.Code,x.Name,x.Kind,x.Phone,x.Email,x.IsActive)).ToListAsync(ct));
    }

    [HttpPost("partners")]
    public async Task<IActionResult> CreatePartner(Guid companyId, PartnerRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var code = request.Code.Trim();
        if (await db.BusinessPartners.AnyAsync(x => x.CompanyId == companyId && x.Code == code, ct)) return Conflict(new { message = "کد شخص تکراری است." });
        if (string.IsNullOrWhiteSpace(request.Name) || !Enum.IsDefined(request.Kind)) return BadRequest(new { message = "نام و نوع شخص معتبر نیست." });
        var p = new BusinessPartner { CompanyId=companyId, Code=code, Name=request.Name.Trim(), Kind=request.Kind, NationalId=request.NationalId?.Trim(), EconomicCode=request.EconomicCode?.Trim(), Phone=request.Phone?.Trim(), Email=request.Email?.Trim(), Address=request.Address?.Trim() };
        db.BusinessPartners.Add(p); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Partners), new { companyId }, ToDto(p));
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> Invoices(Guid companyId, [FromQuery] InvoiceKind? kind, [FromQuery] InvoiceStatus? status, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var q = db.Invoices.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (kind.HasValue) q=q.Where(x=>x.Kind==kind); if(status.HasValue) q=q.Where(x=>x.Status==status);
        var rows=await q.OrderByDescending(x=>x.InvoiceDate).Take(500).Select(x=>new InvoiceDto(x.Id,x.Number,x.Kind,x.Status,x.InvoiceDate,x.DueDate,x.PartnerId,x.CurrencyCode,x.Subtotal,x.DiscountTotal,x.TaxTotal,x.GrandTotal,x.JournalEntryId)).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice(Guid companyId, InvoiceCreateRequest request, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        if (!Enum.IsDefined(request.Kind) || request.Kind == InvoiceKind.Proforma && request.DueDate < request.InvoiceDate || request.Lines is null || request.Lines.Count == 0 || request.Lines.Count > 200)
            return BadRequest(new { message = "نوع، تاریخ یا ردیف‌های فاکتور معتبر نیستند." });
        var fiscal=await db.FiscalYears.SingleOrDefaultAsync(x=>x.Id==request.FiscalYearId && x.CompanyId==companyId && x.IsActive && !x.IsClosed,ct);
        if(fiscal is null || request.InvoiceDate<fiscal.StartDate || request.InvoiceDate>fiscal.EndDate) return BadRequest(new {message="تاریخ فاکتور باید در سال مالی فعال باشد."});
        var partner=await db.BusinessPartners.SingleOrDefaultAsync(x=>x.Id==request.PartnerId && x.CompanyId==companyId && x.IsActive,ct);
        if(partner is null || !PartnerMatches(request.Kind,partner.Kind)) return BadRequest(new {message="مشتری یا تأمین‌کننده با نوع فاکتور سازگار نیست."});
        if(request.BranchId is Guid bid && !await db.Branches.AnyAsync(x=>x.Id==bid && x.CompanyId==companyId && x.IsActive,ct)) return BadRequest(new {message="شعبه معتبر نیست."});
        var accountIds=request.Lines.Select(x=>x.RevenueExpenseAccountId).Distinct().ToArray();
        var accounts=await db.Accounts.Where(x=>x.CompanyId==companyId && accountIds.Contains(x.Id) && x.IsActive && x.AllowsPosting).ToListAsync(ct);
        if(accounts.Count!=accountIds.Length) return BadRequest(new {message="تمام حساب‌های ردیف باید فعال، ثبت‌پذیر و متعلق به شرکت باشند."});
        if (request.ProjectId.HasValue && !await db.Projects.AnyAsync(x=>x.Id==request.ProjectId && x.CompanyId==companyId && x.Status!=ProjectStatus.Cancelled,ct)) return BadRequest(new {message="پروژه معتبر نیست."});
        if (request.CostCenterId.HasValue && !await db.CostCenters.AnyAsync(x=>x.Id==request.CostCenterId && x.CompanyId==companyId && x.IsActive,ct)) return BadRequest(new {message="مرکز هزینه معتبر نیست."});
        var invoice=new Invoice { CompanyId=companyId,FiscalYearId=fiscal.Id,BranchId=request.BranchId,PartnerId=partner.Id,ProjectId=request.ProjectId,CostCenterId=request.CostCenterId,Kind=request.Kind,Number=string.IsNullOrWhiteSpace(request.Number)?$"{(int)request.Kind}-{Guid.NewGuid():N}"[..15].ToUpperInvariant():request.Number.Trim(),InvoiceDate=request.InvoiceDate,DueDate=request.DueDate,CurrencyCode=request.CurrencyCode.ToUpperInvariant(),Notes=request.Notes?.Trim() };
        foreach(var line in request.Lines)
        {
            if(string.IsNullOrWhiteSpace(line.Description) || line.Quantity<=0 || line.UnitPrice<0 || line.DiscountAmount<0 || line.TaxRate<0 || line.TaxRate>100) return BadRequest(new {message="مقادیر یکی از ردیف‌های فاکتور معتبر نیست."});
            var gross=decimal.Round(line.Quantity*line.UnitPrice,4,MidpointRounding.AwayFromZero);
            if(line.DiscountAmount>gross) return BadRequest(new {message="تخفیف ردیف نمی‌تواند از مبلغ ناخالص بیشتر باشد."});
            var net=gross-line.DiscountAmount; var tax=decimal.Round(net*line.TaxRate/100m,4,MidpointRounding.AwayFromZero);
            invoice.Lines.Add(new InvoiceLine { RevenueExpenseAccountId=line.RevenueExpenseAccountId,Description=line.Description.Trim(),Quantity=line.Quantity,UnitPrice=line.UnitPrice,DiscountAmount=line.DiscountAmount,TaxRate=line.TaxRate,LineSubtotal=net,TaxAmount=tax,LineTotal=net+tax });
        }
        invoice.Subtotal=invoice.Lines.Sum(x=>x.Quantity*x.UnitPrice); invoice.DiscountTotal=invoice.Lines.Sum(x=>x.DiscountAmount); invoice.TaxTotal=invoice.Lines.Sum(x=>x.TaxAmount); invoice.GrandTotal=invoice.Lines.Sum(x=>x.LineTotal);
        if(invoice.GrandTotal<=0) return BadRequest(new {message="مبلغ نهایی فاکتور باید بیشتر از صفر باشد."});
        db.Invoices.Add(invoice); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Invoices),new {companyId},ToDto(invoice));
    }

    [HttpPost("invoices/{invoiceId:guid}/issue")]
    public async Task<IActionResult> Issue(Guid companyId, Guid invoiceId, InvoiceIssueRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId,ct)) return Forbid();
        var invoice=await db.Invoices.Include(x=>x.Lines).SingleOrDefaultAsync(x=>x.Id==invoiceId && x.CompanyId==companyId,ct);
        if(invoice is null) return NotFound(); if(invoice.Status!=InvoiceStatus.Approved) return Conflict(new {message="ابتدا گردش کار تأیید فاکتور را تکمیل کنید."});
        var fiscal=await db.FiscalYears.SingleOrDefaultAsync(x=>x.Id==invoice.FiscalYearId && x.CompanyId==companyId && x.IsActive && !x.IsClosed,ct);
        if(fiscal is null) return Conflict(new {message="سال مالی فاکتور فعال نیست."});
        var control=await db.Accounts.SingleOrDefaultAsync(x=>x.Id==request.ControlAccountId && x.CompanyId==companyId && x.IsActive && x.AllowsPosting,ct);
        if(control is null) return BadRequest(new {message="حساب دریافتنی/پرداختنی معتبر نیست."});
        if(request.TaxAccountId is Guid taxId && !await db.Accounts.AnyAsync(x=>x.Id==taxId && x.CompanyId==companyId && x.IsActive && x.AllowsPosting,ct)) return BadRequest(new {message="حساب مالیات معتبر نیست."});
        var isSales=invoice.Kind is InvoiceKind.Sales or InvoiceKind.SalesReturn;
        var reverse=invoice.Kind is InvoiceKind.SalesReturn or InvoiceKind.PurchaseReturn;
        var journal=new JournalEntry { CompanyId=companyId,FiscalYearId=invoice.FiscalYearId,Number=$"INV-{invoice.Number}",EntryDate=invoice.InvoiceDate,Description=$"صدور فاکتور {invoice.Number}",Status=JournalEntryStatus.Approved };
        var accountGroups=invoice.Lines.GroupBy(x=>x.RevenueExpenseAccountId).Select(g=>new {AccountId=g.Key,Amount=g.Sum(x=>x.LineSubtotal)}).ToList();
        foreach(var g in accountGroups)
        {
            var debit=(isSales ^ reverse)?0:g.Amount; var credit=(isSales ^ reverse)?g.Amount:0;
            journal.Lines.Add(new JournalEntryLine {AccountId=g.AccountId,Debit=debit,Credit=credit,Description=$"فاکتور {invoice.Number}",ProjectId=invoice.ProjectId,CostCenterId=invoice.CostCenterId});
        }
        if(invoice.TaxTotal>0 && request.TaxAccountId is Guid ta)
        {
            var debit=(isSales ^ reverse)?0:invoice.TaxTotal; var credit=(isSales ^ reverse)?invoice.TaxTotal:0;
            journal.Lines.Add(new JournalEntryLine {AccountId=ta,Debit=debit,Credit=credit,Description=$"مالیات فاکتور {invoice.Number}",ProjectId=invoice.ProjectId,CostCenterId=invoice.CostCenterId});
        }
        var controlDebit=(isSales ^ reverse); journal.Lines.Add(new JournalEntryLine {AccountId=control.Id,Debit=controlDebit?invoice.GrandTotal:0,Credit=controlDebit?0:invoice.GrandTotal,Description=$"طرف حساب فاکتور {invoice.Number}",ProjectId=invoice.ProjectId,CostCenterId=invoice.CostCenterId});
        if(journal.Lines.Sum(x=>x.Debit)!=journal.Lines.Sum(x=>x.Credit)) return BadRequest(new {message="سند حاصل از فاکتور متوازن نیست؛ حساب مالیات را مشخص کنید یا تنظیمات مالی را بررسی کنید."});
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        db.JournalEntries.Add(journal); invoice.JournalEntryId=journal.Id; invoice.Status=InvoiceStatus.Issued;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(ToDto(invoice));
    }

    private async Task<bool> CanAccess(Guid id,CancellationToken ct)=>CompanyAccess.TryGetUserId(User,out var uid)&&await CompanyAccess.IsMemberAsync(db,uid,id,ct);
    private async Task<bool> IsAdmin(Guid id,CancellationToken ct)=>CompanyAccess.TryGetUserId(User,out var uid)&&await CompanyAccess.IsCompanyAdminAsync(db,uid,id,ct);
    private static bool PartnerMatches(InvoiceKind k,PartnerKind p)=>k is InvoiceKind.Sales or InvoiceKind.SalesReturn or InvoiceKind.Proforma ? p is PartnerKind.Customer or PartnerKind.Both : p is PartnerKind.Supplier or PartnerKind.Both;
    private static PartnerDto ToDto(BusinessPartner p)=>new(p.Id,p.Code,p.Name,p.Kind,p.Phone,p.Email,p.IsActive);
    private static InvoiceDto ToDto(Invoice x)=>new(x.Id,x.Number,x.Kind,x.Status,x.InvoiceDate,x.DueDate,x.PartnerId,x.CurrencyCode,x.Subtotal,x.DiscountTotal,x.TaxTotal,x.GrandTotal,x.JournalEntryId);
}
public sealed record PartnerRequest([Required,StringLength(30)] string Code,[Required,StringLength(200)] string Name,PartnerKind Kind,string? NationalId,string? EconomicCode,string? Phone,string? Email,string? Address);
public sealed record PartnerDto(Guid Id,string Code,string Name,PartnerKind Kind,string? Phone,string? Email,bool IsActive);
public sealed record InvoiceLineRequest(Guid RevenueExpenseAccountId,[Required,StringLength(300)] string Description,decimal Quantity,decimal UnitPrice,decimal DiscountAmount,decimal TaxRate);
public sealed record InvoiceCreateRequest(Guid FiscalYearId,Guid PartnerId,Guid? BranchId,InvoiceKind Kind,[Required] DateOnly InvoiceDate,DateOnly? DueDate,string CurrencyCode="IRR",string? Number=null,string? Notes=null,IReadOnlyList<InvoiceLineRequest> Lines = null!,Guid? ProjectId=null,Guid? CostCenterId=null);
public sealed record InvoiceIssueRequest(Guid ControlAccountId,Guid? TaxAccountId);
public sealed record InvoiceDto(Guid Id,string Number,InvoiceKind Kind,InvoiceStatus Status,DateOnly InvoiceDate,DateOnly? DueDate,Guid PartnerId,string CurrencyCode,decimal Subtotal,decimal DiscountTotal,decimal TaxTotal,decimal GrandTotal,Guid? JournalEntryId);
