using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/branches")]
public sealed class BranchesController(AccountingDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        var rows = await db.Branches.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.IsHeadOffice).ThenBy(x => x.Name)
            .Select(x => new BranchDto(x.Id, x.CompanyId, x.Code, x.Name, x.Address, x.Phone, x.IsHeadOffice, x.IsActive)).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid companyId, BranchRequest request, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct)) return Forbid();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(x => x.CompanyId == companyId && x.Code == code, ct)) return Conflict(new { message = "Branch code already exists." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (request.IsHeadOffice)
            await db.Branches.Where(x => x.CompanyId == companyId && x.IsHeadOffice).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsHeadOffice, false), ct);
        var branch = new Branch { CompanyId = companyId, Code = code, Name = request.Name.Trim(), Address = request.Address?.Trim(), Phone = request.Phone?.Trim(), IsHeadOffice = request.IsHeadOffice };
        db.Branches.Add(branch); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { companyId }, new BranchDto(branch.Id, companyId, branch.Code, branch.Name, branch.Address, branch.Phone, branch.IsHeadOffice, branch.IsActive));
    }

    [HttpPut("{branchId:guid}")]
    public async Task<IActionResult> Update(Guid companyId, Guid branchId, BranchRequest request, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct)) return Forbid();
        var branch = await db.Branches.SingleOrDefaultAsync(x => x.Id == branchId && x.CompanyId == companyId, ct);
        if (branch is null) return NotFound();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(x => x.CompanyId == companyId && x.Id != branchId && x.Code == code, ct)) return Conflict(new { message = "Branch code already exists." });
        if (request.IsHeadOffice) await db.Branches.Where(x => x.CompanyId == companyId && x.Id != branchId && x.IsHeadOffice).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsHeadOffice, false), ct);
        branch.Code = code; branch.Name = request.Name.Trim(); branch.Address = request.Address?.Trim(); branch.Phone = request.Phone?.Trim(); branch.IsHeadOffice = request.IsHeadOffice; branch.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct); return NoContent();
    }
}

public sealed record BranchRequest([Required, StringLength(20, MinimumLength = 2)] string Code, [Required, StringLength(160, MinimumLength = 2)] string Name, string? Address, string? Phone, bool IsHeadOffice = false, bool IsActive = true);
public sealed record BranchDto(Guid Id, Guid CompanyId, string Code, string Name, string? Address, string? Phone, bool IsHeadOffice, bool IsActive);
