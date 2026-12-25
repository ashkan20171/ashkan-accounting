using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/project-costing")]
public sealed class ProjectCostingController(AccountingDbContext db) : ControllerBase
{
    private async Task<bool> Allowed(Guid companyId, CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User, out var userId) &&
        await CompanyAccess.IsMemberAsync(db, userId, companyId, ct);

    public sealed record ProjectRequest(string Code, string Name, string? CustomerName, DateOnly StartDate,
        DateOnly? EndDate, decimal ContractValue, string CurrencyCode, string? Description);
    [HttpGet("projects")]
    public async Task<IActionResult> Projects(Guid companyId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        return Ok(await db.Projects.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code).Select(x => new { x.Id, x.Code, x.Name, x.CustomerName, x.StartDate, x.EndDate, x.ContractValue, x.CurrencyCode, x.Status })
            .ToListAsync(ct));
    }
    [HttpPost("projects")]
    public async Task<IActionResult> CreateProject(Guid companyId, ProjectRequest r, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(r.Code) || string.IsNullOrWhiteSpace(r.Name) || r.StartDate == default ||
            (r.EndDate.HasValue && r.EndDate.Value < r.StartDate) || r.ContractValue < 0 ||
            string.IsNullOrWhiteSpace(r.CurrencyCode) || r.CurrencyCode.Length != 3)
            return BadRequest(new { message = "اطلاعات پروژه معتبر نیست." });
        var code = r.Code.Trim().ToUpperInvariant();
        if (await db.Projects.AnyAsync(x => x.CompanyId == companyId && x.Code == code, ct))
            return Conflict(new { message = "کد پروژه تکراری است." });
        var p = new Project { CompanyId = companyId, Code = code, Name = r.Name.Trim(), CustomerName = r.CustomerName?.Trim(),
            StartDate = r.StartDate, EndDate = r.EndDate, ContractValue = r.ContractValue,
            CurrencyCode = r.CurrencyCode.ToUpperInvariant(), Description = r.Description?.Trim(), Status = ProjectStatus.Active };
        db.Projects.Add(p); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Projects), new { companyId }, new { p.Id, p.Code, p.Name, p.Status });
    }
    public sealed record ProjectStatusRequest(ProjectStatus Status);
    [HttpPatch("projects/{projectId:guid}/status")]
    public async Task<IActionResult> SetProjectStatus(Guid companyId, Guid projectId, ProjectStatusRequest r, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (!Enum.IsDefined(r.Status)) return BadRequest();
        var p = await db.Projects.SingleOrDefaultAsync(x => x.Id == projectId && x.CompanyId == companyId, ct);
        if (p is null) return NotFound();
        p.Status = r.Status; await db.SaveChangesAsync(ct); return Ok(new { p.Id, p.Status });
    }

    public sealed record CostCenterRequest(string Code, string Name, string? Department);
    [HttpGet("cost-centers")]
    public async Task<IActionResult> CostCenters(Guid companyId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        return Ok(await db.CostCenters.AsNoTracking().Where(x => x.CompanyId == companyId).OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name, x.Department, x.IsActive }).ToListAsync(ct));
    }
    [HttpPost("cost-centers")]
    public async Task<IActionResult> CreateCostCenter(Guid companyId, CostCenterRequest r, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(r.Code) || string.IsNullOrWhiteSpace(r.Name)) return BadRequest();
        var code = r.Code.Trim().ToUpperInvariant();
        if (await db.CostCenters.AnyAsync(x => x.CompanyId == companyId && x.Code == code, ct))
            return Conflict(new { message = "کد مرکز هزینه تکراری است." });
        var c = new CostCenter { CompanyId = companyId, Code = code, Name = r.Name.Trim(), Department = r.Department?.Trim() };
        db.CostCenters.Add(c); await db.SaveChangesAsync(ct); return Ok(new { c.Id, c.Code, c.Name });
    }
    [HttpPatch("cost-centers/{costCenterId:guid}/active")]
    public async Task<IActionResult> SetCostCenterActive(Guid companyId, Guid costCenterId, [FromQuery] bool active, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        var c = await db.CostCenters.SingleOrDefaultAsync(x => x.Id == costCenterId && x.CompanyId == companyId, ct);
        if (c is null) return NotFound();
        c.IsActive = active; await db.SaveChangesAsync(ct); return Ok(new { c.Id, c.IsActive });
    }

    [HttpGet("project-performance")]
    public async Task<IActionResult> ProjectPerformance(Guid companyId, [FromQuery] Guid? projectId,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (from.HasValue && to.HasValue && from > to) return BadRequest(new { message = "بازه تاریخ نامعتبر است." });
        var projects = db.Projects.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (projectId.HasValue) projects = projects.Where(x => x.Id == projectId.Value);
        var projectRows = await projects.Select(p => new {
            p.Id, p.Code, p.Name, p.CustomerName, p.ContractValue, p.CurrencyCode, p.Status,
            Revenue = db.JournalEntryLines.Where(l => l.ProjectId == p.Id && l.JournalEntry.CompanyId == companyId &&
                l.JournalEntry.Status == JournalEntryStatus.Posted && l.Account.Type == AccountType.Revenue &&
                (!from.HasValue || l.JournalEntry.EntryDate >= from.Value) && (!to.HasValue || l.JournalEntry.EntryDate <= to.Value))
                .Sum(l => (decimal?)(l.Credit - l.Debit)) ?? 0m,
            Expense = db.JournalEntryLines.Where(l => l.ProjectId == p.Id && l.JournalEntry.CompanyId == companyId &&
                l.JournalEntry.Status == JournalEntryStatus.Posted && l.Account.Type == AccountType.Expense &&
                (!from.HasValue || l.JournalEntry.EntryDate >= from.Value) && (!to.HasValue || l.JournalEntry.EntryDate <= to.Value))
                .Sum(l => (decimal?)(l.Debit - l.Credit)) ?? 0m
        }).ToListAsync(ct);
        var rows = projectRows.Select(x => new { x.Id, x.Code, x.Name, x.CustomerName, x.ContractValue, x.CurrencyCode, x.Status,
            x.Revenue, x.Expense, Profit = x.Revenue - x.Expense,
            MarginPercent = x.Revenue == 0 ? 0 : decimal.Round((x.Revenue - x.Expense) / x.Revenue * 100m, 2) }).ToList();
        return Ok(new { From = from, To = to, Rows = rows, TotalRevenue = rows.Sum(x => x.Revenue),
            TotalExpense = rows.Sum(x => x.Expense), TotalProfit = rows.Sum(x => x.Profit) });
    }

    [HttpGet("cost-center-performance")]
    public async Task<IActionResult> CostCenterPerformance(Guid companyId, [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (from.HasValue && to.HasValue && from > to) return BadRequest(new { message = "بازه تاریخ نامعتبر است." });
        var rows = await db.CostCenters.AsNoTracking().Where(c => c.CompanyId == companyId)
            .Select(c => new {
                c.Id, c.Code, c.Name, c.Department, c.IsActive,
                Debit = db.JournalEntryLines.Where(l => l.CostCenterId == c.Id && l.JournalEntry.CompanyId == companyId &&
                    l.JournalEntry.Status == JournalEntryStatus.Posted && (!from.HasValue || l.JournalEntry.EntryDate >= from.Value) &&
                    (!to.HasValue || l.JournalEntry.EntryDate <= to.Value)).Sum(l => (decimal?)l.Debit) ?? 0m,
                Credit = db.JournalEntryLines.Where(l => l.CostCenterId == c.Id && l.JournalEntry.CompanyId == companyId &&
                    l.JournalEntry.Status == JournalEntryStatus.Posted && (!from.HasValue || l.JournalEntry.EntryDate >= from.Value) &&
                    (!to.HasValue || l.JournalEntry.EntryDate <= to.Value)).Sum(l => (decimal?)l.Credit) ?? 0m
            }).OrderBy(x => x.Code).ToListAsync(ct);
        return Ok(new { From = from, To = to, Rows = rows.Select(x => new { x.Id, x.Code, x.Name, x.Department,
            x.IsActive, x.Debit, x.Credit, NetActivity = x.Debit - x.Credit }) });
    }

    [HttpGet("project-ledger/{projectId:guid}")]
    public async Task<IActionResult> ProjectLedger(Guid companyId, Guid projectId, [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (!await db.Projects.AnyAsync(x => x.Id == projectId && x.CompanyId == companyId, ct)) return NotFound();
        var lines = await db.JournalEntryLines.AsNoTracking().Where(l => l.ProjectId == projectId &&
            l.JournalEntry.CompanyId == companyId && l.JournalEntry.Status == JournalEntryStatus.Posted &&
            (!from.HasValue || l.JournalEntry.EntryDate >= from.Value) && (!to.HasValue || l.JournalEntry.EntryDate <= to.Value))
            .OrderBy(l => l.JournalEntry.EntryDate).Select(l => new { l.JournalEntry.EntryDate, l.JournalEntry.Number,
                AccountCode = l.Account.Code, AccountName = l.Account.Title, l.Description, l.Debit, l.Credit,
                CostCenter = l.CostCenter == null ? null : l.CostCenter.Name }).Take(5000).ToListAsync(ct);
        return Ok(lines);
    }
}
