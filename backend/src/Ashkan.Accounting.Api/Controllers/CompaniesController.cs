using System.Security.Claims;
using Ashkan.Accounting.Api.Contracts.Auth;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies")]
public sealed class CompaniesController(AccountingDbContext db) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var rows = await db.CompanyMemberships.AsNoTracking().Where(x => x.UserId == userId && x.IsActive && x.Company.IsActive).Select(x => new CompanySummary(x.CompanyId, x.Company.Name, x.Role)).ToListAsync(ct);
        return Ok(rows);
    }
    [HttpPost] public async Task<IActionResult> Create(CreateCompanyRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var company = new Company { Name = request.Name.Trim(), BaseCurrency = string.IsNullOrWhiteSpace(request.BaseCurrency) ? "IRR" : request.BaseCurrency.Trim().ToUpperInvariant() };
        if (company.BaseCurrency.Length != 3) return BadRequest(new { message = "Base currency must be a 3-letter ISO-style code." });
        db.Companies.Add(company); db.CompanyMemberships.Add(new CompanyMembership { UserId = userId, Company = company, Role = "CompanyAdmin" });
        db.Branches.Add(new Branch { Company = company, Code = "MAIN", Name = "دفتر مرکزی", IsHeadOffice = true });
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetMine), new { id = company.Id }, new CompanySummary(company.Id, company.Name, "CompanyAdmin"));
    }
}
