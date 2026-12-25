using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Reporting;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stimulsoft.Report;
using Stimulsoft.Report.React;

namespace Ashkan.Accounting.Api.Controllers;

// The React viewer posts form payloads and cannot attach the application's bearer header.
// A short-lived, high-entropy ticket is minted by an authenticated endpoint and is checked here.
[AllowAnonymous, Route("Viewer/[action]")]
public sealed class ViewerController(AccountingDbContext db, IWebHostEnvironment environment, ReportViewerTicketService tickets) : Controller
{
    [HttpPost]
    public async Task<IActionResult> InitViewer(CancellationToken ct)
    {
        if (!TryGetTicket(out var scope) || !await CompanyAccess.IsMemberAsync(db, scope.UserId, scope.CompanyId, ct)) return Unauthorized();
        var request = StiReactViewer.GetRequestParams(this);
        var options = new StiReactViewerOptions();
        options.Actions.GetReport = nameof(GetReport);
        options.Actions.ViewerEvent = nameof(ViewerEvent);
        options.Appearance.ScrollbarsMode = true;
        return StiReactViewer.ViewerDataResult(request, options);
    }

    [HttpPost]
    public async Task<IActionResult> GetReport(CancellationToken ct)
    {
        if (!TryGetTicket(out var scope) || !await CompanyAccess.IsMemberAsync(db, scope.UserId, scope.CompanyId, ct)) return Unauthorized();
        var fiscalYear = await db.FiscalYears.AsNoTracking()
            .Where(x => x.Id == scope.FiscalYearId && x.CompanyId == scope.CompanyId)
            .Select(x => new { x.Id, x.Title, x.StartDate, x.EndDate, x.IsClosed }).SingleOrDefaultAsync(ct);
        if (fiscalYear is null) return NotFound();
        var company = await db.Companies.AsNoTracking().Where(x => x.Id == scope.CompanyId)
            .Select(x => new { x.Name, x.LegalName, x.BaseCurrency, x.DefaultLanguage }).SingleAsync(ct);
        var templatePath = Path.Combine(environment.ContentRootPath, "Reports", "FiscalYearOverview.mrt");
        if (!System.IO.File.Exists(templatePath)) return Problem("The Stimulsoft report template FiscalYearOverview.mrt is not installed.", statusCode: 503);
        var report = new StiReport();
        report.Load(templatePath);
        report.RegData("Company", company);
        report.RegData("FiscalYear", fiscalYear);
        report.Dictionary.Synchronize();
        return StiReactViewer.GetReportResult(this, report);
    }

    [HttpPost]
    public async Task<IActionResult> ViewerEvent(CancellationToken ct)
    {
        if (!TryGetTicket(out var scope) || !await CompanyAccess.IsMemberAsync(db, scope.UserId, scope.CompanyId, ct)) return Unauthorized();
        return StiReactViewer.ViewerEventResult(this);
    }

    private bool TryGetTicket(out ReportViewerScope scope)
    {
        scope = null!;
        if (!Request.HasFormContentType) return false;
        var values = Request.Form["properties"];
        if (values.Count != 1 || string.IsNullOrWhiteSpace(values[0]) || values[0]!.Length > 4096) return false;
        try
        {
            var bytes = Convert.FromBase64String(values[0]!);
            using var json = JsonDocument.Parse(bytes);
            if (json.RootElement.ValueKind != JsonValueKind.Object || !json.RootElement.TryGetProperty("ticket", out var ticketValue) || ticketValue.ValueKind != JsonValueKind.String) return false;
            return tickets.TryGet(ticketValue.GetString()!, out scope);
        }
        catch (FormatException) { return false; }
        catch (JsonException) { return false; }
    }
}
