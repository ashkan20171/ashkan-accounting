using System.ComponentModel.DataAnnotations;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Reporting;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/reports/viewer-ticket")]
public sealed class ReportTicketsController(AccountingDbContext db, ReportViewerTicketService tickets) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateReportTicketRequest request, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!await CompanyAccess.IsMemberAsync(db, userId, request.CompanyId, ct)) return NotFound();
        var fiscalYearExists = await db.FiscalYears.AsNoTracking().AnyAsync(x => x.Id == request.FiscalYearId && x.CompanyId == request.CompanyId, ct);
        if (!fiscalYearExists) return NotFound(new { message = "Fiscal year was not found for this company." });
        var ticket = tickets.Create(new ReportViewerScope(userId, request.CompanyId, request.FiscalYearId));
        return Ok(new { ticket, expiresInSeconds = 900 });
    }
}

public sealed record CreateReportTicketRequest([Required] Guid CompanyId, [Required] Guid FiscalYearId);
