using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/bank-accounting/rules")]
public sealed class BankAccountingRulesController(AccountingDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid companyId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        return Ok(await db.BankAccountingRules.AsNoTracking().Where(x => x.CompanyId == companyId).OrderBy(x => x.Priority).ThenBy(x => x.Name).ToListAsync(ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid companyId, SaveBankAccountingRuleRequest r, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!CompanyAccess.TryGetUserId(User, out var uid)) return Unauthorized();
        var error = Validate(r); if (error is not null) return BadRequest(new { message = error });
        if (!await ValidAccounts(companyId, r.DebitAccountId, r.CreditAccountId, ct)) return BadRequest(new { message = "هر دو حساب باید متعلق به شرکت و قابل ثبت باشند." });
        var x = new BankAccountingRule { CompanyId=companyId, Name=r.Name.Trim(), EventType=r.EventType,
            DescriptionContains=string.IsNullOrWhiteSpace(r.DescriptionContains)?null:r.DescriptionContains.Trim(),
            CurrencyCode=string.IsNullOrWhiteSpace(r.CurrencyCode)?null:r.CurrencyCode.Trim().ToUpperInvariant(),
            MinimumAmount=r.MinimumAmount, MaximumAmount=r.MaximumAmount, DebitAccountId=r.DebitAccountId,
            CreditAccountId=r.CreditAccountId, Priority=r.Priority, EffectiveFrom=r.EffectiveFrom,
            EffectiveTo=r.EffectiveTo, IsEnabled=r.IsEnabled, CreatedByUserId=uid };
        db.BankAccountingRules.Add(x); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(List), new { companyId }, x);
    }

    [HttpPut("{ruleId:guid}")]
    public async Task<IActionResult> Update(Guid companyId, Guid ruleId, SaveBankAccountingRuleRequest r, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var x=await db.BankAccountingRules.SingleOrDefaultAsync(a=>a.CompanyId==companyId && a.Id==ruleId,ct);
        if(x is null) return NotFound();
        var error=Validate(r); if(error is not null) return BadRequest(new {message=error});
        if(!await ValidAccounts(companyId,r.DebitAccountId,r.CreditAccountId,ct)) return BadRequest(new {message="حساب‌های انتخابی معتبر نیستند."});
        x.Name=r.Name.Trim(); x.EventType=r.EventType; x.DescriptionContains=r.DescriptionContains?.Trim();
        x.CurrencyCode=r.CurrencyCode?.Trim().ToUpperInvariant(); x.MinimumAmount=r.MinimumAmount; x.MaximumAmount=r.MaximumAmount;
        x.DebitAccountId=r.DebitAccountId; x.CreditAccountId=r.CreditAccountId; x.Priority=r.Priority;
        x.EffectiveFrom=r.EffectiveFrom; x.EffectiveTo=r.EffectiveTo; x.IsEnabled=r.IsEnabled;
        await db.SaveChangesAsync(ct); return Ok(x);
    }

    [HttpPost("preview")]
    public async Task<IActionResult> Preview(Guid companyId, PreviewBankAccountingRuleRequest r, CancellationToken ct)
    {
        if (!await IsMember(companyId,ct)) return NotFound();
        if(r.Amount<=0 || string.IsNullOrWhiteSpace(r.CurrencyCode) || r.CurrencyCode.Length!=3 || r.Description.Length>500)
            return BadRequest(new {message="مبلغ، ارز یا شرح رویداد معتبر نیست."});
        var description=r.Description.Trim().ToLowerInvariant();
        var rules=await db.BankAccountingRules.AsNoTracking().Where(x=>x.CompanyId==companyId && x.IsEnabled &&
            x.EventType==r.EventType && x.EffectiveFrom<=r.EventDate && (x.EffectiveTo==null || x.EffectiveTo>=r.EventDate) &&
            (x.CurrencyCode==null || x.CurrencyCode==r.CurrencyCode.ToUpper()) &&
            (x.MinimumAmount==null || x.MinimumAmount<=r.Amount) && (x.MaximumAmount==null || x.MaximumAmount>=r.Amount))
            .OrderBy(x=>x.Priority).ThenBy(x=>x.CreatedAtUtc).ToListAsync(ct);
        var match=rules.FirstOrDefault(x=>string.IsNullOrWhiteSpace(x.DescriptionContains) || description.Contains(x.DescriptionContains.Trim().ToLowerInvariant()));
        if(match is null) return Ok(new {matched=false,message="هیچ قانون فعالی منطبق نیست."});
        var accounts=await db.Accounts.AsNoTracking().Where(x=>x.CompanyId==companyId && (x.Id==match.DebitAccountId || x.Id==match.CreditAccountId))
            .Select(x=>new {x.Id,x.Code,x.Title}).ToListAsync(ct);
        return Ok(new {matched=true,rule=new {match.Id,match.Name,match.EventType,match.Priority},
            debitAccount=accounts.SingleOrDefault(x=>x.Id==match.DebitAccountId),
            creditAccount=accounts.SingleOrDefault(x=>x.Id==match.CreditAccountId),
            requiresHumanApproval=true,journalCreated=false});
    }

    private async Task<bool> ValidAccounts(Guid companyId,Guid debit,Guid credit,CancellationToken ct) =>
        await db.Accounts.CountAsync(x=>x.CompanyId==companyId && x.IsActive && x.AllowsPosting && (x.Id==debit || x.Id==credit),ct)==2;
    private string? Validate(SaveBankAccountingRuleRequest r) {
        if(string.IsNullOrWhiteSpace(r.Name)||r.Name.Length>120) return "نام قانون الزامی و حداکثر ۱۲۰ نویسه است.";
        if(!Enum.IsDefined(r.EventType)||r.DebitAccountId==Guid.Empty||r.CreditAccountId==Guid.Empty||r.DebitAccountId==r.CreditAccountId) return "نوع رویداد یا حساب‌ها معتبر نیستند.";
        if(r.Priority<1||r.Priority>10000||r.EffectiveTo<r.EffectiveFrom) return "اولویت یا بازه اعتبار معتبر نیست.";
        if(r.MinimumAmount<0||r.MaximumAmount<0||(r.MinimumAmount.HasValue&&r.MaximumAmount.HasValue&&r.MinimumAmount>r.MaximumAmount)) return "بازه مبلغ معتبر نیست.";
        if(r.CurrencyCode is not null&&r.CurrencyCode.Length!=3) return "کد ارز باید سه نویسه باشد.";
        if(r.DescriptionContains?.Length>120) return "عبارت جست‌وجو حداکثر ۱۲۰ نویسه است.";
        return null;
    }
    private async Task<bool> IsMember(Guid id,CancellationToken ct)=>CompanyAccess.TryGetUserId(User,out var uid)&&await CompanyAccess.IsMemberAsync(db,uid,id,ct);
}
public sealed record SaveBankAccountingRuleRequest(string Name,BankAccountingEventType EventType,string? DescriptionContains,string? CurrencyCode,
    decimal? MinimumAmount,decimal? MaximumAmount,Guid DebitAccountId,Guid CreditAccountId,int Priority,DateOnly EffectiveFrom,DateOnly? EffectiveTo,bool IsEnabled);
public sealed record PreviewBankAccountingRuleRequest(BankAccountingEventType EventType,string Description,string CurrencyCode,decimal Amount,DateOnly EventDate);
