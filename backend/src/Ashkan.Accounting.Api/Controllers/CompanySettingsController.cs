using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/settings")]
public sealed class CompanySettingsController(AccountingDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        var company = await db.Companies.AsNoTracking().Where(x => x.Id == companyId).Select(x => new CompanySettingsDto(x.Id, x.Name, x.LegalName, x.NationalIdentifier, x.TaxIdentifier, x.RegistrationNumber, x.Email, x.Phone, x.Address, x.BaseCurrency, x.TimeZoneId, x.DefaultLanguage)).SingleAsync(ct);
        return Ok(company);
    }

    [HttpPut]
    public async Task<IActionResult> Update(Guid companyId, UpdateCompanySettingsRequest request, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct)) return Forbid();
        if (request.BaseCurrency.Length != 3 || !request.BaseCurrency.All(char.IsLetter)) return BadRequest(new { message = "Currency must be a three-letter code." });
        if (request.DefaultLanguage is not ("fa" or "en")) return BadRequest(new { message = "Default language must be fa or en." });
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZoneId); } catch (TimeZoneNotFoundException) { return BadRequest(new { message = "Unknown time zone identifier." }); }
        var company = await db.Companies.SingleOrDefaultAsync(x => x.Id == companyId, ct); if (company is null) return NotFound();
        company.Name = request.Name.Trim(); company.LegalName = request.LegalName?.Trim(); company.NationalIdentifier = request.NationalIdentifier?.Trim(); company.TaxIdentifier = request.TaxIdentifier?.Trim(); company.RegistrationNumber = request.RegistrationNumber?.Trim(); company.Email = request.Email?.Trim(); company.Phone = request.Phone?.Trim(); company.Address = request.Address?.Trim(); company.BaseCurrency = request.BaseCurrency.ToUpperInvariant(); company.TimeZoneId = request.TimeZoneId; company.DefaultLanguage = request.DefaultLanguage;
        await db.SaveChangesAsync(ct); return NoContent();
    }
}

public sealed record UpdateCompanySettingsRequest([Required, StringLength(200, MinimumLength = 2)] string Name, string? LegalName, string? NationalIdentifier, string? TaxIdentifier, string? RegistrationNumber, [EmailAddress] string? Email, string? Phone, string? Address, [Required] string BaseCurrency, [Required] string TimeZoneId, [Required] string DefaultLanguage);
public sealed record CompanySettingsDto(Guid Id, string Name, string? LegalName, string? NationalIdentifier, string? TaxIdentifier, string? RegistrationNumber, string? Email, string? Phone, string? Address, string BaseCurrency, string TimeZoneId, string DefaultLanguage);
