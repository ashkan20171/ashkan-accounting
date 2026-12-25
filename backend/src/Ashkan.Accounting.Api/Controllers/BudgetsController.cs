using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize]
[Route("api/companies/{companyId:guid}/budgets")]
public sealed class BudgetsController(AccountingDbContext db) : ControllerBase
{
    private async Task<bool> Allowed(Guid id,CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User,out var userId) && await CompanyAccess.IsMemberAsync(db,userId,id,ct);

    [HttpGet]
    public async Task<IActionResult> List(Guid companyId,CancellationToken ct) {
        if(!await Allowed(companyId,ct)) return Forbid();
        return Ok(await db.Budgets.AsNoTracking().Where(x=>x.CompanyId==companyId).OrderByDescending(x=>x.CreatedAtUtc)
          .Select(x=>new{x.Id,x.FiscalYearId,x.Name,x.VersionCode,x.PeriodType,x.Status,x.CurrencyCode,LineCount=x.Lines.Count}).ToListAsync(ct));
    }

    public sealed record CreateRequest(Guid FiscalYearId,string Name,string VersionCode,BudgetPeriodType PeriodType,string CurrencyCode);
    [HttpPost]
    public async Task<IActionResult> Create(Guid companyId,CreateRequest r,CancellationToken ct) {
        if(!await Allowed(companyId,ct)) return Forbid();
        if(string.IsNullOrWhiteSpace(r.Name)||string.IsNullOrWhiteSpace(r.VersionCode)||string.IsNullOrWhiteSpace(r.CurrencyCode)||r.CurrencyCode.Length!=3||!Enum.IsDefined(r.PeriodType))
            return BadRequest(new{message="Invalid budget header."});
        if(!await db.FiscalYears.AnyAsync(x=>x.Id==r.FiscalYearId&&x.CompanyId==companyId&&!x.IsClosed,ct)) return BadRequest(new{message="An open fiscal year is required."});
        var version=r.VersionCode.Trim().ToUpperInvariant();
        if(await db.Budgets.AnyAsync(x=>x.CompanyId==companyId&&x.FiscalYearId==r.FiscalYearId&&x.VersionCode==version,ct)) return Conflict(new{message="Budget version already exists."});
        var b=new Budget{CompanyId=companyId,FiscalYearId=r.FiscalYearId,Name=r.Name.Trim(),VersionCode=version,PeriodType=r.PeriodType,CurrencyCode=r.CurrencyCode.ToUpperInvariant()};
        db.Budgets.Add(b); await db.SaveChangesAsync(ct); return Ok(new{b.Id,b.Status});
    }

    public sealed record LineRequest(Guid? AccountId,string AccountCode,string AccountName,string? CostCenterCode,string? DepartmentCode,BudgetLineType LineType,DateOnly PeriodStart,DateOnly PeriodEnd,decimal PlannedAmount,string? Notes);
    [HttpPost("{budgetId:guid}/lines")]
    public async Task<IActionResult> AddLine(Guid companyId,Guid budgetId,LineRequest r,CancellationToken ct) {
        if(!await Allowed(companyId,ct)) return Forbid();
        var b=await db.Budgets.Include(x=>x.Lines).SingleOrDefaultAsync(x=>x.Id==budgetId&&x.CompanyId==companyId,ct);
        if(b is null) return NotFound();
        if(b.Status!=BudgetStatus.Draft) return Conflict(new{message="Only draft budgets can be edited."});
        if(string.IsNullOrWhiteSpace(r.AccountCode)||string.IsNullOrWhiteSpace(r.AccountName)||r.PeriodStart>r.PeriodEnd||r.PlannedAmount<0||!Enum.IsDefined(r.LineType)) return BadRequest(new{message="Invalid budget line."});
        var fy=await db.FiscalYears.AsNoTracking().SingleAsync(x=>x.Id==b.FiscalYearId,ct);
        if(r.PeriodStart<fy.StartDate||r.PeriodEnd>fy.EndDate) return BadRequest(new{message="Budget dates must be inside the fiscal year."});
        if(r.AccountId.HasValue&&!await db.Accounts.AnyAsync(x=>x.Id==r.AccountId&&x.CompanyId==companyId,ct)) return BadRequest(new{message="Account does not belong to this company."});
        var line=new BudgetLine{BudgetId=budgetId,AccountId=r.AccountId,AccountCode=r.AccountCode.Trim(),AccountName=r.AccountName.Trim(),CostCenterCode=r.CostCenterCode,DepartmentCode=r.DepartmentCode,LineType=r.LineType,PeriodStart=r.PeriodStart,PeriodEnd=r.PeriodEnd,PlannedAmount=r.PlannedAmount,Notes=r.Notes};
        db.BudgetLines.Add(line); await db.SaveChangesAsync(ct); return Ok(new{line.Id});
    }

    [HttpGet("{budgetId:guid}/lines")]
    public async Task<IActionResult> Lines(Guid companyId,Guid budgetId,CancellationToken ct) {
        if(!await Allowed(companyId,ct)) return Forbid();
        if(!await db.Budgets.AnyAsync(x=>x.Id==budgetId&&x.CompanyId==companyId,ct)) return NotFound();
        return Ok(await db.BudgetLines.AsNoTracking().Where(x=>x.BudgetId==budgetId).OrderBy(x=>x.PeriodStart).ThenBy(x=>x.AccountCode).ToListAsync(ct));
    }

    [HttpPost("{budgetId:guid}/submit")]
    public async Task<IActionResult> Submit(Guid companyId,Guid budgetId,CancellationToken ct) {
        if(!await Allowed(companyId,ct)) return Forbid();
        var b=await db.Budgets.Include(x=>x.Lines).SingleOrDefaultAsync(x=>x.Id==budgetId&&x.CompanyId==companyId,ct);
        if(b is null) return NotFound(); if(b.Status!=BudgetStatus.Draft||b.Lines.Count==0) return Conflict(new{message="A non-empty draft budget is required."});
        b.Status=BudgetStatus.Submitted; await db.SaveChangesAsync(ct); return Ok(new{b.Id,b.Status});
    }

    [HttpPost("{budgetId:guid}/approve")]
    public async Task<IActionResult> Approve(Guid companyId,Guid budgetId,CancellationToken ct) {
        if(!CompanyAccess.TryGetUserId(User,out var userId)||!await CompanyAccess.IsMemberAsync(db,userId,companyId,ct)) return NotFound();
        return Conflict(new { message = "Use the multi-step workflow endpoint to approve budgets." });
    }

    [HttpGet("{budgetId:guid}/performance")]
    public async Task<IActionResult> Performance(Guid companyId,Guid budgetId,CancellationToken ct) {
        if(!await Allowed(companyId,ct)) return Forbid();
        var b=await db.Budgets.AsNoTracking().Include(x=>x.Lines).SingleOrDefaultAsync(x=>x.Id==budgetId&&x.CompanyId==companyId,ct);
        if(b is null) return NotFound(); if(b.Status!=BudgetStatus.Approved) return Conflict(new{message="Only approved budgets can be compared."});
        var codes=b.Lines.Select(x=>x.AccountCode).Distinct().ToArray();
        var actuals=await db.JournalEntryLines.AsNoTracking()
          .Where(x=>x.JournalEntry.CompanyId==companyId&&x.JournalEntry.Status==JournalEntryStatus.Posted&&codes.Contains(x.Account.Code))
          .Select(x=>new{Code=x.Account.Code,Debit=x.Debit,Credit=x.Credit,Date=x.JournalEntry.EntryDate}).ToListAsync(ct);
        var rows=b.Lines.GroupBy(x=>new{x.AccountCode,x.AccountName,x.CostCenterCode,x.DepartmentCode,x.LineType,x.PeriodStart,x.PeriodEnd})
          .Select(g=>{var actual=actuals.Where(a=>a.Code==g.Key.AccountCode&&a.Date>=g.Key.PeriodStart&&a.Date<=g.Key.PeriodEnd).Sum(a=>g.Key.LineType==BudgetLineType.Revenue?a.Credit-a.Debit:a.Debit-a.Credit);
          var planned=g.Sum(x=>x.PlannedAmount);return new{g.Key.AccountCode,g.Key.AccountName,g.Key.CostCenterCode,g.Key.DepartmentCode,g.Key.LineType,g.Key.PeriodStart,g.Key.PeriodEnd,Planned=planned,Actual=actual,Variance=actual-planned,VariancePercent=planned==0?0:decimal.Round((actual-planned)/planned*100m,2)};}).ToList();
        return Ok(new{b.Id,b.Name,b.VersionCode,Rows=rows,TotalPlanned=rows.Sum(x=>x.Planned),TotalActual=rows.Sum(x=>x.Actual),TotalVariance=rows.Sum(x=>x.Variance)});
    }
}
