using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/financial")]
public sealed class FinancialStatementsController(AccountingDbContext db) : ControllerBase
{
    // All statements are derived exclusively from posted journal lines. Reversal entries
    // are included; their original entries have Reversed status and are therefore excluded.
    [HttpGet("trial-balance")]
    public async Task<IActionResult> TrialBalance(Guid companyId, [FromQuery] Guid fiscalYearId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!await ValidFiscalYear(companyId, fiscalYearId, ct)) return BadRequest(new { message = "سال مالی معتبر نیست." });
        var rows = await PostedLines(companyId, fiscalYearId)
            .GroupBy(x => new { x.AccountId, x.Account.Code, x.Account.Title, x.Account.Type, x.Account.Level })
            .Select(g => new TrialBalanceRow(g.Key.AccountId, g.Key.Code, g.Key.Title, g.Key.Type, g.Key.Level,
                g.Sum(x => x.Debit), g.Sum(x => x.Credit), g.Sum(x => x.Debit) - g.Sum(x => x.Credit)))
            .OrderBy(x => x.Code).ToListAsync(ct);
        return Ok(new { rows, totals = new { debit = rows.Sum(x => x.Debit), credit = rows.Sum(x => x.Credit), balance = rows.Sum(x => x.Balance) } });
    }

    [HttpGet("ledger/{accountId:guid}")]
    public async Task<IActionResult> AccountLedger(Guid companyId, Guid accountId, [FromQuery] Guid fiscalYearId,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!await ValidFiscalYear(companyId, fiscalYearId, ct)) return BadRequest(new { message = "سال مالی معتبر نیست." });
        var account = await db.Accounts.AsNoTracking().Where(x => x.CompanyId == companyId && x.Id == accountId)
            .Select(x => new { x.Id, x.Code, x.Title }).SingleOrDefaultAsync(ct);
        if (account is null) return NotFound();
        var query = PostedLines(companyId, fiscalYearId).Where(x => x.AccountId == accountId);
        if (from.HasValue) query = query.Where(x => x.JournalEntry.EntryDate >= from.Value);
        if (to.HasValue) query = query.Where(x => x.JournalEntry.EntryDate <= to.Value);
        var lines = await query.OrderBy(x => x.JournalEntry.EntryDate).ThenBy(x => x.JournalEntry.Number)
            .Select(x => new LedgerLine(x.JournalEntry.EntryDate, x.JournalEntry.Number, x.JournalEntry.Description,
                x.Description, x.Debit, x.Credit)) .ToListAsync(ct);
        decimal running = 0;
        var result = lines.Select(x => { running += x.Debit - x.Credit; return new LedgerLineWithBalance(x.Date, x.VoucherNumber, x.EntryDescription, x.Description, x.Debit, x.Credit, running); }).ToList();
        return Ok(new { account, lines = result, totals = new { debit = lines.Sum(x => x.Debit), credit = lines.Sum(x => x.Credit), balance = running } });
    }

    [HttpGet("journal")]
    public async Task<IActionResult> Journal(Guid companyId, [FromQuery] Guid fiscalYearId,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!await ValidFiscalYear(companyId, fiscalYearId, ct)) return BadRequest(new { message = "سال مالی معتبر نیست." });
        var query = db.JournalEntries.AsNoTracking().Where(x => x.CompanyId == companyId && x.FiscalYearId == fiscalYearId && x.Status == JournalEntryStatus.Posted);
        if (from.HasValue) query = query.Where(x => x.EntryDate >= from.Value);
        if (to.HasValue) query = query.Where(x => x.EntryDate <= to.Value);
        var rows = await query.OrderBy(x => x.EntryDate).ThenBy(x => x.Number)
            .Select(x => new JournalRow(x.EntryDate, x.Number, x.Description,
                x.Lines.Sum(l => l.Debit), x.Lines.Sum(l => l.Credit), x.Lines.Count)).Take(5000).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpGet("income-statement")]
    public async Task<IActionResult> IncomeStatement(Guid companyId, [FromQuery] Guid fiscalYearId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!await ValidFiscalYear(companyId, fiscalYearId, ct)) return BadRequest(new { message = "سال مالی معتبر نیست." });
        var rows = await PostedLines(companyId, fiscalYearId)
            .Where(x => x.Account.Type == AccountType.Revenue || x.Account.Type == AccountType.Expense)
            .GroupBy(x => new { x.AccountId, x.Account.Code, x.Account.Title, x.Account.Type })
            .Select(g => new StatementRow(g.Key.AccountId, g.Key.Code, g.Key.Title, g.Key.Type,
                g.Sum(x => x.Debit), g.Sum(x => x.Credit), g.Key.Type == AccountType.Revenue ? g.Sum(x => x.Credit) - g.Sum(x => x.Debit) : g.Sum(x => x.Debit) - g.Sum(x => x.Credit)))
            .OrderBy(x => x.Code).ToListAsync(ct);
        var revenue = rows.Where(x => x.Type == AccountType.Revenue).Sum(x => x.Net);
        var expense = rows.Where(x => x.Type == AccountType.Expense).Sum(x => x.Net);
        return Ok(new { rows, revenue, expense, netProfit = revenue - expense });
    }

    [HttpGet("balance-sheet")]
    public async Task<IActionResult> BalanceSheet(Guid companyId, [FromQuery] Guid fiscalYearId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!await ValidFiscalYear(companyId, fiscalYearId, ct)) return BadRequest(new { message = "سال مالی معتبر نیست." });
        var rows = await PostedLines(companyId, fiscalYearId)
            .Where(x => x.Account.Type == AccountType.Asset || x.Account.Type == AccountType.Liability || x.Account.Type == AccountType.Equity)
            .GroupBy(x => new { x.AccountId, x.Account.Code, x.Account.Title, x.Account.Type })
            .Select(g => new StatementRow(g.Key.AccountId, g.Key.Code, g.Key.Title, g.Key.Type,
                g.Sum(x => x.Debit), g.Sum(x => x.Credit), g.Key.Type == AccountType.Asset ? g.Sum(x => x.Debit) - g.Sum(x => x.Credit) : g.Sum(x => x.Credit) - g.Sum(x => x.Debit)))
            .OrderBy(x => x.Code).ToListAsync(ct);
        return Ok(new { rows, assets = rows.Where(x => x.Type == AccountType.Asset).Sum(x => x.Net), liabilities = rows.Where(x => x.Type == AccountType.Liability).Sum(x => x.Net), equity = rows.Where(x => x.Type == AccountType.Equity).Sum(x => x.Net) });
    }

    private IQueryable<JournalEntryLine> PostedLines(Guid companyId, Guid fiscalYearId) => db.JournalEntryLines.AsNoTracking()
        .Where(x => x.JournalEntry.CompanyId == companyId && x.JournalEntry.FiscalYearId == fiscalYearId && x.JournalEntry.Status == JournalEntryStatus.Posted);
    private Task<bool> ValidFiscalYear(Guid companyId, Guid fiscalYearId, CancellationToken ct) => db.FiscalYears.AnyAsync(x => x.Id == fiscalYearId && x.CompanyId == companyId, ct);
    private async Task<bool> IsMember(Guid companyId, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsMemberAsync(db, uid, companyId, ct);
}

public sealed record TrialBalanceRow(Guid AccountId, string Code, string Title, AccountType Type, AccountLevel Level, decimal Debit, decimal Credit, decimal Balance);
public sealed record LedgerLine(DateOnly Date, string VoucherNumber, string? EntryDescription, string? Description, decimal Debit, decimal Credit);
public sealed record LedgerLineWithBalance(DateOnly Date, string VoucherNumber, string? EntryDescription, string? Description, decimal Debit, decimal Credit, decimal RunningBalance);
public sealed record JournalRow(DateOnly Date, string Number, string? Description, decimal Debit, decimal Credit, int LineCount);
public sealed record StatementRow(Guid AccountId, string Code, string Title, AccountType Type, decimal Debit, decimal Credit, decimal Net);
