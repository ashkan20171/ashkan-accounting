using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/journal-entries")]
public sealed class JournalEntriesController(AccountingDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid companyId, [FromQuery] Guid? fiscalYearId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var query = db.JournalEntries.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (fiscalYearId.HasValue) query = query.Where(x => x.FiscalYearId == fiscalYearId.Value);
        var rows = await query.OrderByDescending(x => x.EntryDate).ThenByDescending(x => x.Number)
            .Select(x => new JournalEntrySummaryDto(x.Id, x.Number, x.EntryDate, x.Description, x.Status, x.Lines.Sum(l => (decimal?)l.Debit) ?? 0m, x.Lines.Sum(l => (decimal?)l.Credit) ?? 0m, x.Lines.Count))
            .Take(250).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpGet("{entryId:guid}")]
    public async Task<IActionResult> GetById(Guid companyId, Guid entryId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var entry = await db.JournalEntries.AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Account).Include(x => x.Lines).ThenInclude(x => x.Project).Include(x => x.Lines).ThenInclude(x => x.CostCenter)
            .SingleOrDefaultAsync(x => x.Id == entryId && x.CompanyId == companyId, ct);
        return entry is null ? NotFound() : Ok(new JournalEntryDto(entry.Id, entry.Number, entry.FiscalYearId, entry.EntryDate, entry.Description, entry.Status,
            entry.Lines.OrderBy(x => x.Account.Code).Select(x => new JournalLineDto(x.Id, x.AccountId, x.Account.Code, x.Account.Title, x.Description, x.Debit, x.Credit, x.ProjectId, x.CostCenterId)).ToList()));
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid companyId, JournalEntryRequest request, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (request.Lines.Count < 2) return BadRequest(new { message = "سند باید حداقل دو ردیف داشته باشد." });
        if (request.Lines.Any(x => x.Debit < 0 || x.Credit < 0 || (x.Debit > 0 && x.Credit > 0) || (x.Debit == 0 && x.Credit == 0)))
            return BadRequest(new { message = "هر ردیف باید فقط یکی از مقادیر بدهکار یا بستانکار مثبت داشته باشد." });
        var fiscal = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == request.FiscalYearId && x.CompanyId == companyId, ct);
        if (fiscal is null) return BadRequest(new { message = "سال مالی انتخاب‌شده معتبر نیست." });
        if (fiscal.IsClosed) return Conflict(new { message = "سال مالی بسته شده است." });
        if (request.EntryDate < fiscal.StartDate || request.EntryDate > fiscal.EndDate) return BadRequest(new { message = "تاریخ سند خارج از محدوده سال مالی است." });
        var accountIds = request.Lines.Select(x => x.AccountId).Distinct().ToList();
        var accounts = await db.Accounts.Where(x => x.CompanyId == companyId && accountIds.Contains(x.Id) && x.IsActive && x.AllowsPosting).ToDictionaryAsync(x => x.Id, ct);
        if (accounts.Count != accountIds.Count) return BadRequest(new { message = "یک یا چند حساب وجود ندارد، غیرفعال است یا اجازه ثبت سند ندارد." });
        var projectIds = request.Lines.Where(x => x.ProjectId.HasValue).Select(x => x.ProjectId!.Value).Distinct().ToList();
        var centerIds = request.Lines.Where(x => x.CostCenterId.HasValue).Select(x => x.CostCenterId!.Value).Distinct().ToList();
        if (projectIds.Count > 0 && await db.Projects.CountAsync(x => x.CompanyId == companyId && projectIds.Contains(x.Id) && x.Status != ProjectStatus.Cancelled, ct) != projectIds.Count)
            return BadRequest(new { message = "یک یا چند پروژه متعلق به شرکت نیست یا قابل استفاده نیست." });
        if (centerIds.Count > 0 && await db.CostCenters.CountAsync(x => x.CompanyId == companyId && centerIds.Contains(x.Id) && x.IsActive, ct) != centerIds.Count)
            return BadRequest(new { message = "یک یا چند مرکز هزینه نامعتبر یا غیرفعال است." });

        var totalDebit = request.Lines.Sum(x => x.Debit); var totalCredit = request.Lines.Sum(x => x.Credit);
        if (totalDebit <= 0 || totalDebit != totalCredit) return BadRequest(new { message = "جمع بدهکار و بستانکار باید برابر و بزرگ‌تر از صفر باشد." });

        var entry = new JournalEntry { CompanyId = companyId, FiscalYearId = fiscal.Id, EntryDate = request.EntryDate, Description = request.Description?.Trim(), Status = JournalEntryStatus.Draft };
        foreach (var line in request.Lines)
            entry.Lines.Add(new JournalEntryLine { AccountId = line.AccountId, Description = line.Description?.Trim(), Debit = line.Debit, Credit = line.Credit, ProjectId = line.ProjectId, CostCenterId = line.CostCenterId });
        // Draft numbering is unique and stable; posting assigns the official sequence number.
        entry.Number = $"DR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..20];
        db.JournalEntries.Add(entry); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { companyId, entryId = entry.Id }, new { entry.Id, entry.Number, entry.Status, CreatedBy = userId });
    }

    [HttpPut("{entryId:guid}")]
    public async Task<IActionResult> Update(Guid companyId, Guid entryId, JournalEntryRequest request, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var entry = await db.JournalEntries.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == entryId && x.CompanyId == companyId, ct);
        if (entry is null) return NotFound();
        if (entry.Status != JournalEntryStatus.Draft) return Conflict(new { message = "فقط سند پیش‌نویس قابل ویرایش است." });
        var validation = await ValidateLines(companyId, entry.FiscalYearId, request, ct);
        if (validation is not null) return validation;
        entry.EntryDate = request.EntryDate; entry.Description = request.Description?.Trim();
        db.JournalEntryLines.RemoveRange(entry.Lines); entry.Lines.Clear();
        foreach (var line in request.Lines) entry.Lines.Add(new JournalEntryLine { AccountId = line.AccountId, Description = line.Description?.Trim(), Debit = line.Debit, Credit = line.Credit, ProjectId = line.ProjectId, CostCenterId = line.CostCenterId });
        await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpPost("{entryId:guid}/post")]
    public async Task<IActionResult> Post(Guid companyId, Guid entryId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var entry = await db.JournalEntries.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == entryId && x.CompanyId == companyId, ct);
        if (entry is null) return NotFound();
        if (entry.Status != JournalEntryStatus.Approved) return Conflict(new { message = "ابتدا گردش کار تأیید سند را تکمیل کنید." });
        var fiscal = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == entry.FiscalYearId && x.CompanyId == companyId, ct);
        if (fiscal is null || fiscal.IsClosed || entry.EntryDate < fiscal.StartDate || entry.EntryDate > fiscal.EndDate) return Conflict(new { message = "سال مالی بسته یا تاریخ سند نامعتبر است." });
        var debit = entry.Lines.Sum(x => x.Debit); var credit = entry.Lines.Sum(x => x.Credit);
        if (entry.Lines.Count < 2 || debit <= 0 || debit != credit) return Conflict(new { message = "سند تراز نیست و قابل قطعی‌شدن نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var next = (await db.JournalEntries.Where(x => x.CompanyId == companyId && x.FiscalYearId == entry.FiscalYearId && x.Status == JournalEntryStatus.Posted).CountAsync(ct)) + 1;
        entry.Number = $"{fiscal.StartDate:yyyy}-{next:000000}";
        if (await db.JournalEntries.AnyAsync(x => x.CompanyId == companyId && x.FiscalYearId == entry.FiscalYearId && x.Number == entry.Number && x.Id != entry.Id, ct)) return Conflict(new { message = "شماره سند تکراری است؛ دوباره تلاش کنید." });
        entry.Status = JournalEntryStatus.Posted; await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { entry.Id, entry.Number, entry.Status, Debit = debit, Credit = credit });
    }

    [HttpPost("{entryId:guid}/reverse")]
    public async Task<IActionResult> Reverse(Guid companyId, Guid entryId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var original = await db.JournalEntries.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == entryId && x.CompanyId == companyId, ct);
        if (original is null) return NotFound();
        if (original.Status != JournalEntryStatus.Posted) return Conflict(new { message = "فقط سند قطعی قابل برگشت است." });
        var fiscal = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == original.FiscalYearId && x.CompanyId == companyId, ct);
        if (fiscal is null || fiscal.IsClosed) return Conflict(new { message = "برای برگشت سند، سال مالی باید باز باشد." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var reversal = new JournalEntry { CompanyId = companyId, FiscalYearId = original.FiscalYearId, EntryDate = original.EntryDate, Description = $"برگشت سند {original.Number}", Status = JournalEntryStatus.Posted, Number = $"RV-{Guid.NewGuid():N}"[..20] };
        foreach (var line in original.Lines) reversal.Lines.Add(new JournalEntryLine { AccountId = line.AccountId, Description = "برگشت: " + (line.Description ?? original.Description ?? string.Empty), Debit = line.Credit, Credit = line.Debit, ProjectId = line.ProjectId, CostCenterId = line.CostCenterId });
        original.Status = JournalEntryStatus.Reversed; db.JournalEntries.Add(reversal); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { ReversedEntryId = original.Id, ReversalEntryId = reversal.Id, reversal.Number, reversal.Status });
    }

    private async Task<IActionResult?> ValidateLines(Guid companyId, Guid fiscalYearId, JournalEntryRequest request, CancellationToken ct)
    {
        var fy = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == fiscalYearId && x.CompanyId == companyId, ct);
        if (fy is null || fy.IsClosed || request.EntryDate < fy.StartDate || request.EntryDate > fy.EndDate) return BadRequest(new { message = "سال مالی یا تاریخ سند معتبر نیست." });
        if (request.Lines.Count < 2 || request.Lines.Any(x => x.Debit < 0 || x.Credit < 0 || (x.Debit > 0 && x.Credit > 0) || (x.Debit == 0 && x.Credit == 0)) || request.Lines.Sum(x => x.Debit) <= 0 || request.Lines.Sum(x => x.Debit) != request.Lines.Sum(x => x.Credit)) return BadRequest(new { message = "ردیف‌های سند باید حداقل دو مورد و دارای توازن بدهکار/بستانکار باشند." });
        var ids = request.Lines.Select(x => x.AccountId).Distinct().ToList();
        if (await db.Accounts.CountAsync(x => x.CompanyId == companyId && ids.Contains(x.Id) && x.IsActive && x.AllowsPosting, ct) != ids.Count) return BadRequest(new { message = "حساب ثبت‌پذیر نامعتبر است." });
        return null;
    }
    private async Task<bool> IsMember(Guid companyId, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsMemberAsync(db, uid, companyId, ct);
}

public sealed record JournalEntryRequest(Guid FiscalYearId, DateOnly EntryDate, string? Description, [MinLength(2)] List<JournalLineRequest> Lines);
public sealed record JournalLineRequest(Guid AccountId, string? Description, decimal Debit, decimal Credit, Guid? ProjectId = null, Guid? CostCenterId = null);
public sealed record JournalEntrySummaryDto(Guid Id, string Number, DateOnly EntryDate, string? Description, JournalEntryStatus Status, decimal Debit, decimal Credit, int LineCount);
public sealed record JournalEntryDto(Guid Id, string Number, Guid FiscalYearId, DateOnly EntryDate, string? Description, JournalEntryStatus Status, IReadOnlyList<JournalLineDto> Lines);
public sealed record JournalLineDto(Guid Id, Guid AccountId, string AccountCode, string AccountTitle, string? Description, decimal Debit, decimal Credit, Guid? ProjectId, Guid? CostCenterId);
