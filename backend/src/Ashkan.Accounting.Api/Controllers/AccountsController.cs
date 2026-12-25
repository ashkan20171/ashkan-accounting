using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/accounts")]
public sealed class AccountsController(AccountingDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid companyId, [FromQuery] bool includeInactive = false, CancellationToken ct = default)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var query = db.Accounts.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (!includeInactive) query = query.Where(x => x.IsActive);
        var rows = await query.OrderBy(x => x.Code).Select(x => new AccountDto(x.Id, x.ParentId, x.Code, x.Title, x.Type, x.Level, x.IsActive, x.AllowsPosting)).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid companyId, AccountRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (!Enum.IsDefined(request.Type) || !Enum.IsDefined(request.Level)) return BadRequest(new { message = "نوع یا سطح حساب معتبر نیست." });
        var code = request.Code.Trim();
        if (await db.Accounts.AnyAsync(x => x.CompanyId == companyId && x.Code == code, ct)) return Conflict(new { message = "کد حساب تکراری است." });
        if (request.ParentId is Guid parentId)
        {
            var parent = await db.Accounts.SingleOrDefaultAsync(x => x.Id == parentId && x.CompanyId == companyId, ct);
            if (parent is null) return BadRequest(new { message = "حساب والد متعلق به این شرکت نیست یا وجود ندارد." });
            if ((int)parent.Level + 1 != (int)request.Level || parent.Type != request.Type || parent.AllowsPosting)
                return BadRequest(new { message = "سطح و ماهیت حساب فرزند با حساب والد سازگار نیست." });
        }
        else if (request.Level != AccountLevel.Group) return BadRequest(new { message = "حساب‌های غیرگروه باید حساب والد داشته باشند." });
        var account = new Account { CompanyId = companyId, ParentId = request.ParentId, Code = code, Title = request.Title.Trim(), Type = request.Type, Level = request.Level, AllowsPosting = request.AllowsPosting };
        if (account.AllowsPosting && account.Level != AccountLevel.Detail) return BadRequest(new { message = "ثبت مستقیم فقط برای حساب‌های سطح تفصیلی مجاز است." });
        db.Accounts.Add(account); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { companyId }, ToDto(account));
    }

    [HttpPut("{accountId:guid}")]
    public async Task<IActionResult> Update(Guid companyId, Guid accountId, AccountUpdateRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var account = await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId && x.CompanyId == companyId, ct);
        if (account is null) return NotFound();
        if (await db.JournalEntryLines.AnyAsync(x => x.AccountId == accountId && x.JournalEntry.Status == JournalEntryStatus.Posted, ct))
            return Conflict(new { message = "حساب دارای گردش قطعی است؛ کد و ماهیت آن قابل تغییر نیست. می‌توانید آن را غیرفعال کنید." });
        var title = request.Title.Trim();
        if (string.IsNullOrWhiteSpace(title)) return BadRequest(new { message = "عنوان حساب الزامی است." });
        account.Title = title; account.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct); return Ok(ToDto(account));
    }

    private async Task<bool> CanAccess(Guid companyId, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsMemberAsync(db, uid, companyId, ct);
    private async Task<bool> IsAdmin(Guid companyId, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsCompanyAdminAsync(db, uid, companyId, ct);
    private static AccountDto ToDto(Account x) => new(x.Id, x.ParentId, x.Code, x.Title, x.Type, x.Level, x.IsActive, x.AllowsPosting);
}

public sealed record AccountRequest([Required, StringLength(30, MinimumLength = 1)] string Code, [Required, StringLength(200, MinimumLength = 2)] string Title, AccountType Type, AccountLevel Level, Guid? ParentId, bool AllowsPosting);
public sealed record AccountUpdateRequest([Required, StringLength(200, MinimumLength = 2)] string Title, bool IsActive);
public sealed record AccountDto(Guid Id, Guid? ParentId, string Code, string Title, AccountType Type, AccountLevel Level, bool IsActive, bool AllowsPosting);
