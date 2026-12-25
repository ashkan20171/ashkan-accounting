using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/bank-accounting")]
public sealed class BankAccountingController(AccountingDbContext db) : ControllerBase
{
    [HttpGet("postings")]
    public async Task<IActionResult> GetPostings(Guid companyId, [FromQuery] Guid? bankAccountId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var query = db.BankAccountingPostings.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (bankAccountId.HasValue) query = query.Where(x => x.BankAccountId == bankAccountId.Value);
        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).Take(200)
            .Join(db.JournalEntries.AsNoTracking(), x => x.JournalEntryId, j => j.Id,
                (x, j) => new { x.Id, x.BankAccountId, x.EventType, x.SourceReference, x.CurrencyCode, x.ForeignAmount, x.BaseAmount, x.ExchangeRate, x.PostingDate, x.CreatedAtUtc, JournalEntryId = j.Id, JournalNumber = j.Number, JournalStatus = j.Status })
            .ToListAsync(ct);
        return Ok(rows);
    }

    /// <summary>Creates a balanced, auditable journal draft. Posting to the ledger still requires approval.</summary>
    [HttpPost("postings")]
    public async Task<IActionResult> CreatePosting(Guid companyId, CreateBankAccountingPostingRequest request, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!Enum.IsDefined(request.EventType) || request.Amount <= 0 || request.BaseAmount <= 0 || string.IsNullOrWhiteSpace(request.SourceReference) || request.SourceReference.Length > 100)
            return BadRequest(new { message = "مبلغ‌ها باید مثبت و شناسه مرجع الزامی و حداکثر ۱۰۰ نویسه باشد." });
        if (string.IsNullOrWhiteSpace(request.CurrencyCode) || string.IsNullOrWhiteSpace(request.BaseCurrencyCode) || request.CurrencyCode.Length != 3 || request.BaseCurrencyCode.Length != 3 || (request.CurrencyCode != request.BaseCurrencyCode && (!request.ExchangeRate.HasValue || request.ExchangeRate <= 0)))
            return BadRequest(new { message = "کد ارز باید سه نویسه باشد و برای ارز متفاوت، نرخ تبدیل مثبت لازم است." });
        if (request.EventType == BankAccountingEventType.BankFee && request.DebitAccountId == request.CreditAccountId)
            return BadRequest(new { message = "حساب هزینه و حساب بانکی نمی‌توانند یکسان باشند." });

        var bank = await db.BankAccounts.SingleOrDefaultAsync(x => x.Id == request.BankAccountId && x.CompanyId == companyId && x.IsActive, ct);
        if (bank is null) return BadRequest(new { message = "حساب بانکی معتبر نیست یا غیرفعال است." });
        var fiscal = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == request.FiscalYearId && x.CompanyId == companyId, ct);
        if (fiscal is null || fiscal.IsClosed || request.PostingDate < fiscal.StartDate || request.PostingDate > fiscal.EndDate)
            return Conflict(new { message = "سال مالی بسته است یا تاریخ ثبت خارج از محدوده سال مالی قرار دارد." });
        var existing = await db.BankAccountingPostings.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == companyId && x.EventType == request.EventType && x.SourceReference == request.SourceReference, ct);
        if (existing is not null) return Conflict(new { message = "این رویداد قبلاً به سند حسابداری تبدیل شده است.", existing.JournalEntryId });

        var ids = new[] { request.DebitAccountId, request.CreditAccountId }.Distinct().ToArray();
        var accounts = await db.Accounts.Where(x => x.CompanyId == companyId && ids.Contains(x.Id) && x.IsActive && x.AllowsPosting).ToDictionaryAsync(x => x.Id, ct);
        if (accounts.Count != 2) return BadRequest(new { message = "هر دو حساب بدهکار و بستانکار باید متعلق به شرکت و قابل ثبت باشند." });

        var amount = decimal.Round(request.BaseAmount, 4, MidpointRounding.AwayFromZero);
        var entry = new JournalEntry
        {
            CompanyId = companyId, FiscalYearId = fiscal.Id, EntryDate = request.PostingDate,
            Description = $"ثبت خزانه‌داری {request.EventType} / {request.SourceReference}",
            Number = $"DR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..20], Status = JournalEntryStatus.Draft
        };
        entry.Lines.Add(new JournalEntryLine { AccountId = request.DebitAccountId, Description = request.Description ?? request.EventType.ToString(), Debit = amount, Credit = 0 });
        entry.Lines.Add(new JournalEntryLine { AccountId = request.CreditAccountId, Description = request.Description ?? request.EventType.ToString(), Debit = 0, Credit = amount });
        var posting = new BankAccountingPosting
        {
            CompanyId = companyId, BankAccountId = bank.Id, FiscalYearId = fiscal.Id, JournalEntryId = entry.Id,
            EventType = request.EventType, SourceReference = request.SourceReference.Trim(), CurrencyCode = request.CurrencyCode.ToUpperInvariant(),
            ForeignAmount = request.Amount, BaseAmount = amount, ExchangeRate = request.ExchangeRate,
            PostingDate = request.PostingDate, CreatedByUserId = userId
        };
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        db.JournalEntries.Add(entry); db.BankAccountingPostings.Add(posting);
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
        catch (DbUpdateException) { await tx.RollbackAsync(ct); return Conflict(new { message = "رویداد تکراری است یا ثبت هم‌زمان دیگری انجام شده است." }); }
        return CreatedAtAction(nameof(GetPostings), new { companyId, bankAccountId = bank.Id }, new { posting.Id, entry.Id, entry.Number, entry.Status, posting.EventType, posting.BaseAmount });
    }

    private async Task<bool> IsMember(Guid companyId, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsMemberAsync(db, uid, companyId, ct);
}

public sealed record CreateBankAccountingPostingRequest(
    Guid BankAccountId, Guid FiscalYearId, BankAccountingEventType EventType, string SourceReference,
    DateOnly PostingDate, string CurrencyCode, decimal Amount, decimal BaseAmount, decimal? ExchangeRate,
    Guid DebitAccountId, Guid CreditAccountId, string? Description = null, string BaseCurrencyCode = "IRR");
