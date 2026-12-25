using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/fiscal-years")]
public sealed class FiscalYearsController(AccountingDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        var rows = await db.FiscalYears.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.StartDate)
            .Select(x => new FiscalYearDto(x.Id, x.CompanyId, x.Title, x.StartDate, x.EndDate, x.IsActive, x.IsClosed, x.ClosedAtUtc)).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid companyId, FiscalYearRequest request, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct)) return Forbid();
        if (request.EndDate < request.StartDate) return BadRequest(new { message = "Fiscal year end date must be on or after its start date." });
        var overlaps = await db.FiscalYears.AnyAsync(x => x.CompanyId == companyId && x.StartDate <= request.EndDate && x.EndDate >= request.StartDate, ct);
        if (overlaps) return Conflict(new { message = "The requested fiscal year overlaps an existing fiscal year." });
        var year = new FiscalYear { CompanyId = companyId, Title = request.Title.Trim(), StartDate = request.StartDate, EndDate = request.EndDate };
        db.FiscalYears.Add(year); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { companyId }, new FiscalYearDto(year.Id, year.CompanyId, year.Title, year.StartDate, year.EndDate, year.IsActive, year.IsClosed, year.ClosedAtUtc));
    }

    [HttpPost("{fiscalYearId:guid}/activate")]
    public async Task<IActionResult> Activate(Guid companyId, Guid fiscalYearId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct)) return Forbid();
        var year = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == fiscalYearId && x.CompanyId == companyId, ct);
        if (year is null) return NotFound();
        if (year.IsClosed) return Conflict(new { message = "A closed fiscal year cannot be activated." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.FiscalYears.Where(x => x.CompanyId == companyId && x.IsActive).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false), ct);
        year.IsActive = true; await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return NoContent();
    }

    [HttpPost("{fiscalYearId:guid}/close")]
    public async Task<IActionResult> Close(Guid companyId, Guid fiscalYearId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct)) return Forbid();
        var year = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == fiscalYearId && x.CompanyId == companyId, ct);
        if (year is null) return NotFound();
        if (year.IsClosed) return Conflict(new { message = "Fiscal year is already closed." });
        year.IsClosed = true; year.IsActive = false; year.ClosedAtUtc = DateTime.UtcNow; year.ClosedByUserId = userId;
        await db.SaveChangesAsync(ct); return NoContent();
    }
}

public sealed record FiscalYearRequest([Required, StringLength(100, MinimumLength = 2)] string Title, DateOnly StartDate, DateOnly EndDate);
public sealed record FiscalYearDto(Guid Id, Guid CompanyId, string Title, DateOnly StartDate, DateOnly EndDate, bool IsActive, bool IsClosed, DateTime? ClosedAtUtc);
