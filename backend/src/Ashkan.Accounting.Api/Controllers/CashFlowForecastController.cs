using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/cash-flow")]
public sealed class CashFlowForecastController(AccountingDbContext db) : ControllerBase
{
    private async Task<bool> Allowed(Guid companyId, CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User, out var userId) &&
        await CompanyAccess.IsMemberAsync(db, userId, companyId, ct);

    public sealed record OpeningBalanceRequest(string CurrencyCode, DateOnly AsOfDate, decimal Amount, string? Source);
    [HttpGet("opening-balances")]
    public async Task<IActionResult> OpeningBalances(Guid companyId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        return Ok(await db.CashOpeningBalances.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.AsOfDate).ThenBy(x => x.CurrencyCode)
            .Select(x => new { x.Id, x.CurrencyCode, x.AsOfDate, x.Amount, x.Source, x.UpdatedAtUtc }).ToListAsync(ct));
    }

    [HttpPost("opening-balances")]
    public async Task<IActionResult> SaveOpeningBalance(Guid companyId, OpeningBalanceRequest r, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(r.CurrencyCode) || r.CurrencyCode.Trim().Length != 3 || r.AsOfDate == default)
            return BadRequest(new { message = "کد ارز و تاریخ مانده اولیه معتبر نیست." });
        var currency = r.CurrencyCode.Trim().ToUpperInvariant();
        var row = await db.CashOpeningBalances.SingleOrDefaultAsync(x => x.CompanyId == companyId &&
            x.CurrencyCode == currency && x.AsOfDate == r.AsOfDate, ct);
        if (row is null)
        {
            row = new CashOpeningBalance { CompanyId = companyId, CurrencyCode = currency, AsOfDate = r.AsOfDate };
            db.CashOpeningBalances.Add(row);
        }
        row.Amount = r.Amount; row.Source = r.Source?.Trim(); row.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { row.Id, row.CurrencyCode, row.AsOfDate, row.Amount, row.Source });
    }

    public sealed record ForecastItemRequest(string Title, CashFlowDirection Direction, DateOnly ExpectedDate,
        decimal Amount, string CurrencyCode, decimal ProbabilityPercent = 100m,
        CashForecastScenario Scenario = CashForecastScenario.Base, Guid? ProjectId = null,
        Guid? CostCenterId = null, bool IsConfirmed = false, string? Notes = null);

    [HttpGet("items")]
    public async Task<IActionResult> Items(Guid companyId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        var q = db.CashForecastItems.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (from.HasValue) q = q.Where(x => x.ExpectedDate >= from.Value);
        if (to.HasValue) q = q.Where(x => x.ExpectedDate <= to.Value);
        return Ok(await q.OrderBy(x => x.ExpectedDate).Select(x => new { x.Id, x.Title, x.Direction,
            x.ExpectedDate, x.Amount, x.CurrencyCode, x.ProbabilityPercent, x.Scenario, x.ProjectId,
            x.CostCenterId, x.IsConfirmed, x.Notes }).ToListAsync(ct));
    }

    [HttpPost("items")]
    public async Task<IActionResult> CreateItem(Guid companyId, ForecastItemRequest r, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(r.Title) || r.Title.Trim().Length > 180 || r.ExpectedDate == default ||
            r.Amount <= 0 || string.IsNullOrWhiteSpace(r.CurrencyCode) || r.CurrencyCode.Trim().Length != 3 ||
            r.ProbabilityPercent < 0 || r.ProbabilityPercent > 100 ||
            !Enum.IsDefined(r.Direction) || !Enum.IsDefined(r.Scenario))
            return BadRequest(new { message = "اطلاعات جریان نقدی پیش‌بینی‌شده معتبر نیست." });
        if (r.ProjectId.HasValue && !await db.Projects.AnyAsync(x => x.Id == r.ProjectId && x.CompanyId == companyId && x.Status != ProjectStatus.Cancelled, ct))
            return BadRequest(new { message = "پروژه معتبر نیست." });
        if (r.CostCenterId.HasValue && !await db.CostCenters.AnyAsync(x => x.Id == r.CostCenterId && x.CompanyId == companyId && x.IsActive, ct))
            return BadRequest(new { message = "مرکز هزینه معتبر نیست." });
        var row = new CashForecastItem { CompanyId = companyId, Title = r.Title.Trim(), Direction = r.Direction,
            ExpectedDate = r.ExpectedDate, Amount = r.Amount, CurrencyCode = r.CurrencyCode.Trim().ToUpperInvariant(),
            ProbabilityPercent = r.ProbabilityPercent, Scenario = r.Scenario, ProjectId = r.ProjectId,
            CostCenterId = r.CostCenterId, IsConfirmed = r.IsConfirmed, Notes = r.Notes?.Trim() };
        db.CashForecastItems.Add(row); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Items), new { companyId }, new { row.Id });
    }

    [HttpDelete("items/{itemId:guid}")]
    public async Task<IActionResult> DeleteItem(Guid companyId, Guid itemId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        var row = await db.CashForecastItems.SingleOrDefaultAsync(x => x.Id == itemId && x.CompanyId == companyId, ct);
        if (row is null) return NotFound();
        db.CashForecastItems.Remove(row); await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpGet("forecast")]
    public async Task<IActionResult> Forecast(Guid companyId, [FromQuery] DateOnly? asOf,
        [FromQuery] int horizonDays = 90, [FromQuery] CashForecastScenario scenario = CashForecastScenario.Base,
        [FromQuery] string? currencyCode = null, CancellationToken ct = default)
    {
        if (!await Allowed(companyId, ct)) return NotFound();
        if (horizonDays is < 7 or > 365 || !Enum.IsDefined(scenario))
            return BadRequest(new { message = "افق پیش‌بینی باید بین ۷ تا ۳۶۵ روز و سناریو معتبر باشد." });
        var date = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var end = date.AddDays(horizonDays);
        var currencyFilter = string.IsNullOrWhiteSpace(currencyCode) ? null : currencyCode.Trim().ToUpperInvariant();
        var openings = await db.CashOpeningBalances.AsNoTracking().Where(x => x.CompanyId == companyId &&
            x.AsOfDate <= date && (currencyFilter == null || x.CurrencyCode == currencyFilter))
            .OrderByDescending(x => x.AsOfDate).ToListAsync(ct);
        var openingByCurrency = openings.GroupBy(x => x.CurrencyCode)
            .Select(g => g.OrderByDescending(x => x.AsOfDate).First())
            .ToDictionary(x => x.CurrencyCode, x => x.Amount);

        var planned = await db.CashForecastItems.AsNoTracking().Where(x => x.CompanyId == companyId &&
            x.ExpectedDate > date && x.ExpectedDate <= end && (currencyFilter == null || x.CurrencyCode == currencyFilter))
            .ToListAsync(ct);

        var invoices = await db.Invoices.AsNoTracking().Where(x => x.CompanyId == companyId &&
            x.DueDate != null && x.DueDate <= end && x.Status is InvoiceStatus.Issued or InvoiceStatus.PartiallyPaid)
            .Select(x => new { x.Id, x.Number, x.Kind, x.DueDate, x.CurrencyCode, x.GrandTotal,
                Settled = db.InvoiceSettlements.Where(s => s.InvoiceId == x.Id).Sum(s => (decimal?)s.Amount) ?? 0m })
            .ToListAsync(ct);
        var invoiceFlows = invoices.Select(x => new {
            Date = x.DueDate!.Value < date ? date.AddDays(1) : x.DueDate.Value,
            x.CurrencyCode,
            Direction = x.Kind == InvoiceKind.Sales ? CashFlowDirection.Inflow : x.Kind == InvoiceKind.PurchaseReturn ? CashFlowDirection.Inflow : CashFlowDirection.Outflow,
            Amount = Math.Max(0m, x.GrandTotal - x.Settled),
            Title = $"Invoice {x.Number}",
            Probability = x.Kind == InvoiceKind.Sales ? 85m : 100m
        }).Where(x => x.Amount > 0 && (currencyFilter == null || x.CurrencyCode == currencyFilter) && x.Date <= end).ToList();

        var currencies = openingByCurrency.Keys.Concat(planned.Select(x => x.CurrencyCode))
            .Concat(invoiceFlows.Select(x => x.CurrencyCode)).Distinct().OrderBy(x => x).ToList();
        var results = new List<object>();
        foreach (var currency in currencies)
        {
            var opening = openingByCurrency.TryGetValue(currency, out var op) ? op : 0m;
            var daily = new List<object>();
            var balance = opening;
            var minimumBalance = opening;
            var minimumDate = date;
            decimal totalIn = 0, totalOut = 0;
            for (var day = date.AddDays(1); day <= end; day = day.AddDays(1))
            {
                var inItems = planned.Where(x => x.CurrencyCode == currency && x.ExpectedDate == day && x.Direction == CashFlowDirection.Inflow &&
                    (x.Scenario == scenario || x.Scenario == CashForecastScenario.Base)).ToList();
                var outItems = planned.Where(x => x.CurrencyCode == currency && x.ExpectedDate == day && x.Direction == CashFlowDirection.Outflow &&
                    (x.Scenario == scenario || x.Scenario == CashForecastScenario.Base)).ToList();
                decimal inflow = 0, outflow = 0;
                foreach (var item in inItems)
                {
                    var probability = scenario switch { CashForecastScenario.Optimistic => 100m, CashForecastScenario.Pessimistic => item.ProbabilityPercent, _ => item.ProbabilityPercent };
                    inflow += item.Amount * probability / 100m;
                }
                foreach (var item in outItems)
                {
                    var probability = scenario switch { CashForecastScenario.Pessimistic => 100m, CashForecastScenario.Optimistic => item.ProbabilityPercent, _ => item.ProbabilityPercent };
                    outflow += item.Amount * probability / 100m;
                }
                foreach (var inv in invoiceFlows.Where(x => x.CurrencyCode == currency && x.Date == day))
                {
                    var probability = scenario switch {
                        CashForecastScenario.Optimistic => inv.Direction == CashFlowDirection.Inflow ? 100m : inv.Probability,
                        CashForecastScenario.Pessimistic => inv.Direction == CashFlowDirection.Inflow ? 60m : 100m,
                        _ => inv.Probability
                    };
                    if (inv.Direction == CashFlowDirection.Inflow) inflow += inv.Amount * probability / 100m;
                    else outflow += inv.Amount * probability / 100m;
                }
                balance += inflow - outflow; totalIn += inflow; totalOut += outflow;
                if (balance < minimumBalance) { minimumBalance = balance; minimumDate = day; }
                daily.Add(new { Date = day, Inflow = decimal.Round(inflow, 2), Outflow = decimal.Round(outflow, 2),
                    NetFlow = decimal.Round(inflow - outflow, 2), ClosingBalance = decimal.Round(balance, 2),
                    IsNegative = balance < 0 });
            }
            results.Add(new { CurrencyCode = currency, OpeningBalance = opening, TotalInflows = decimal.Round(totalIn, 2),
                TotalOutflows = decimal.Round(totalOut, 2), NetCashFlow = decimal.Round(totalIn - totalOut, 2),
                ClosingBalance = decimal.Round(balance, 2), MinimumProjectedBalance = decimal.Round(minimumBalance, 2),
                MinimumBalanceDate = minimumDate, HasNegativeBalance = minimumBalance < 0, Daily = daily });
        }
        return Ok(new { AsOf = date, EndDate = end, HorizonDays = horizonDays, Scenario = scenario, Currencies = results,
            Note = "Forecast uses latest opening balance on or before the as-of date, planned cash-flow items and outstanding issued invoices. It is an estimate, not a bank reconciliation." });
    }

    private async Task<bool> CanAccess(Guid companyId, CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User, out var userId) &&
        await CompanyAccess.IsMemberAsync(db, userId, companyId, ct);
}
