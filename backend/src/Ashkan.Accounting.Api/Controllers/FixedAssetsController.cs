using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize]
[Route("api/companies/{companyId:guid}/fixed-assets")]
public sealed class FixedAssetsController(AccountingDbContext db) : ControllerBase
{
    private async Task<bool> Allowed(Guid companyId, CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User, out var userId) && await CompanyAccess.IsMemberAsync(db, userId, companyId, ct);

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(Guid companyId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        return Ok(await db.FixedAssetCategories.AsNoTracking().Where(x => x.CompanyId == companyId).OrderBy(x => x.Code).ToListAsync(ct));
    }

    public sealed record CategoryRequest(string Code, string Name, string? AssetAccountCode, string? AccumulatedDepreciationAccountCode, string? DepreciationExpenseAccountCode);
    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(Guid companyId, CategoryRequest request, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { message = "Category code and name are required." });
        var code=request.Code.Trim().ToUpperInvariant();
        if (await db.FixedAssetCategories.AnyAsync(x=>x.CompanyId==companyId && x.Code==code,ct)) return Conflict(new { message="Category code already exists." });
        var category=new FixedAssetCategory { CompanyId=companyId, Code=code, Name=request.Name.Trim(), AssetAccountCode=request.AssetAccountCode, AccumulatedDepreciationAccountCode=request.AccumulatedDepreciationAccountCode, DepreciationExpenseAccountCode=request.DepreciationExpenseAccountCode };
        db.FixedAssetCategories.Add(category); await db.SaveChangesAsync(ct); return Ok(new { category.Id });
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid companyId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        return Ok(await db.FixedAssets.AsNoTracking().Where(x=>x.CompanyId==companyId).OrderBy(x=>x.AssetNumber)
            .Select(x=>new { x.Id,x.AssetNumber,x.Name,x.CategoryId,x.AcquisitionDate,x.AcquisitionCost,x.ResidualValue,x.UsefulLifeMonths,x.Status,x.Location,x.Custodian,x.CurrencyCode }).ToListAsync(ct));
    }

    public sealed record AssetRequest(Guid CategoryId,string AssetNumber,string Name,string? Description,string? SerialNumber,string? Location,string? Custodian,DateOnly AcquisitionDate,DateOnly DepreciationStartDate,decimal AcquisitionCost,decimal ResidualValue,int UsefulLifeMonths,DepreciationMethod DepreciationMethod,decimal? DecliningRatePercent,string CurrencyCode);
    [HttpPost]
    public async Task<IActionResult> Create(Guid companyId, AssetRequest request, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.AssetNumber)||string.IsNullOrWhiteSpace(request.Name)||request.AcquisitionCost<=0||
            request.ResidualValue<0||request.ResidualValue>=request.AcquisitionCost||request.UsefulLifeMonths<=0||
            request.DepreciationStartDate<request.AcquisitionDate||string.IsNullOrWhiteSpace(request.CurrencyCode)||request.CurrencyCode.Length!=3||
            !Enum.IsDefined(request.DepreciationMethod)||(request.DepreciationMethod==DepreciationMethod.DecliningBalance && (request.DecliningRatePercent is null or <=0 or >100)))
            return BadRequest(new { message="Invalid asset data. Check cost, residual value, dates, useful life and depreciation rate." });
        if (!await db.FixedAssetCategories.AnyAsync(x=>x.Id==request.CategoryId && x.CompanyId==companyId && x.IsActive,ct)) return NotFound(new { message="Asset category not found." });
        var number=request.AssetNumber.Trim();
        if (await db.FixedAssets.AnyAsync(x=>x.CompanyId==companyId && x.AssetNumber==number,ct)) return Conflict(new { message="Asset number already exists." });
        if (request.ProjectId.HasValue && !await db.Projects.AnyAsync(x=>x.Id==request.ProjectId && x.CompanyId==companyId && x.Status!=ProjectStatus.Cancelled,ct)) return BadRequest(new {message="Invalid project."});
        if (request.CostCenterId.HasValue && !await db.CostCenters.AnyAsync(x=>x.Id==request.CostCenterId && x.CompanyId==companyId && x.IsActive,ct)) return BadRequest(new {message="Invalid cost center."});
        var asset=new FixedAsset { CompanyId=companyId,CategoryId=request.CategoryId,ProjectId=request.ProjectId,CostCenterId=request.CostCenterId,AssetNumber=number,Name=request.Name.Trim(),Description=request.Description,SerialNumber=request.SerialNumber,Location=request.Location,Custodian=request.Custodian,AcquisitionDate=request.AcquisitionDate,DepreciationStartDate=request.DepreciationStartDate,AcquisitionCost=request.AcquisitionCost,ResidualValue=request.ResidualValue,UsefulLifeMonths=request.UsefulLifeMonths,DepreciationMethod=request.DepreciationMethod,DecliningRatePercent=request.DecliningRatePercent,CurrencyCode=request.CurrencyCode.ToUpperInvariant(),Status=FixedAssetStatus.Active };
        db.FixedAssets.Add(asset);
        db.FixedAssetEvents.Add(new FixedAssetEvent { CompanyId=companyId,FixedAssetId=asset.Id,Kind=AssetEventKind.Acquisition,EventDate=request.AcquisitionDate,Reference=number,Notes="Asset registered." });
        await db.SaveChangesAsync(ct); return CreatedAtAction(nameof(List),new { companyId },new { asset.Id });
    }

    public sealed record DepreciationRequest(Guid FiscalYearId,string PeriodCode,DateOnly PeriodStart,DateOnly PeriodEnd);
    [HttpPost("depreciation/calculate")]
    public async Task<IActionResult> CalculateDepreciation(Guid companyId,DepreciationRequest request,CancellationToken ct)
    {
        if (!await Allowed(companyId,ct)) return Forbid();
        if (request.PeriodStart>request.PeriodEnd || string.IsNullOrWhiteSpace(request.PeriodCode)) return BadRequest(new { message="Invalid depreciation period." });
        var fiscal=await db.FiscalYears.AsNoTracking().AnyAsync(x=>x.Id==request.FiscalYearId && x.CompanyId==companyId && !x.IsClosed && request.PeriodStart>=x.StartDate && request.PeriodEnd<=x.EndDate,ct);
        if (!fiscal) return BadRequest(new { message="Depreciation period must be inside an open fiscal year." });
        var assets=await db.FixedAssets.Where(x=>x.CompanyId==companyId && x.Status==FixedAssetStatus.Active && x.DepreciationStartDate<=request.PeriodEnd).ToListAsync(ct);
        var created=new List<AssetDepreciation>();
        foreach(var asset in assets)
        {
            if(await db.AssetDepreciations.AnyAsync(x=>x.CompanyId==companyId && x.FixedAssetId==asset.Id && x.PeriodCode==request.PeriodCode,ct)) continue;
            var prior=await db.AssetDepreciations.Where(x=>x.CompanyId==companyId && x.FixedAssetId==asset.Id && x.PeriodEnd<request.PeriodStart).OrderByDescending(x=>x.PeriodEnd).FirstOrDefaultAsync(ct);
            var accumulated=prior?.AccumulatedAmount ?? 0m;
            var book=asset.AcquisitionCost-accumulated;
            var remaining=asset.AcquisitionCost-asset.ResidualValue-accumulated;
            if(remaining<=0 || request.PeriodEnd<asset.DepreciationStartDate) continue;
            var months=(request.PeriodEnd.Year-request.PeriodStart.Year)*12+request.PeriodEnd.Month-request.PeriodStart.Month+1;
            var amount=asset.DepreciationMethod==DepreciationMethod.StraightLine
                ? decimal.Round((asset.AcquisitionCost-asset.ResidualValue)/asset.UsefulLifeMonths*months,4,MidpointRounding.AwayFromZero)
                : decimal.Round(book*(asset.DecliningRatePercent!.Value/100m)*months/12m,4,MidpointRounding.AwayFromZero);
            amount=Math.Min(Math.Max(amount,0m),remaining);
            if(amount<=0) continue;
            var row=new AssetDepreciation { CompanyId=companyId,FixedAssetId=asset.Id,FiscalYearId=request.FiscalYearId,PeriodCode=request.PeriodCode.Trim(),PeriodStart=request.PeriodStart,PeriodEnd=request.PeriodEnd,Amount=amount,AccumulatedAmount=accumulated+amount,BookValueAfter=asset.AcquisitionCost-accumulated-amount };
            created.Add(row);
        }
        db.AssetDepreciations.AddRange(created);
        await db.SaveChangesAsync(ct);
        return Ok(new { Period=request.PeriodCode,AssetsProcessed=created.Count,TotalDepreciation=created.Sum(x=>x.Amount),Rows=created.Select(x=>new { x.FixedAssetId,x.Amount,x.AccumulatedAmount,x.BookValueAfter }) });
    }

    [HttpGet("depreciation")]
    public async Task<IActionResult> Depreciation(Guid companyId,[FromQuery]string? periodCode,CancellationToken ct)
    {
        if (!await Allowed(companyId,ct)) return Forbid();
        var query=db.AssetDepreciations.AsNoTracking().Where(x=>x.CompanyId==companyId);
        if(!string.IsNullOrWhiteSpace(periodCode)) query=query.Where(x=>x.PeriodCode==periodCode);
        return Ok(await query.OrderBy(x=>x.PeriodEnd).Select(x=>new { x.FixedAssetId,x.PeriodCode,x.PeriodStart,x.PeriodEnd,x.Amount,x.AccumulatedAmount,x.BookValueAfter }).ToListAsync(ct));
    }

    public sealed record EventRequest(AssetEventKind Kind,DateOnly EventDate,string? Reference,string? Notes,decimal? Proceeds,string? NewLocation,string? NewCustodian);
    [HttpPost("{assetId:guid}/events")]
    public async Task<IActionResult> AddEvent(Guid companyId,Guid assetId,EventRequest request,CancellationToken ct)
    {
        if(!await Allowed(companyId,ct)) return Forbid();
        var asset=await db.FixedAssets.SingleOrDefaultAsync(x=>x.Id==assetId && x.CompanyId==companyId,ct);
        if(asset is null) return NotFound();
        if(request.Kind is not AssetEventKind.Transfer and not AssetEventKind.Disposal and not AssetEventKind.Sale) return BadRequest(new { message="Only transfer, disposal or sale events are accepted here." });
        if(asset.Status!=FixedAssetStatus.Active) return Conflict(new { message="Only active assets can be changed." });
        if(request.Kind==AssetEventKind.Sale && (request.Proceeds is null or <0)) return BadRequest(new { message="Sale proceeds must be provided and non-negative." });
        if(request.Kind==AssetEventKind.Transfer){asset.Location=request.NewLocation??asset.Location;asset.Custodian=request.NewCustodian??asset.Custodian;}
        if(request.Kind==AssetEventKind.Disposal) asset.Status=FixedAssetStatus.Disposed;
        if(request.Kind==AssetEventKind.Sale) asset.Status=FixedAssetStatus.Sold;
        db.FixedAssetEvents.Add(new FixedAssetEvent { CompanyId=companyId,FixedAssetId=asset.Id,Kind=request.Kind,EventDate=request.EventDate,Reference=request.Reference,Notes=request.Notes,Proceeds=request.Proceeds });
        await db.SaveChangesAsync(ct); return Ok(new { asset.Id,asset.Status });
    }

    [HttpGet("{assetId:guid}/card")]
    public async Task<IActionResult> AssetCard(Guid companyId,Guid assetId,CancellationToken ct)
    {
        if(!await Allowed(companyId,ct)) return Forbid();
        var asset=await db.FixedAssets.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==assetId && x.CompanyId==companyId,ct);
        if(asset is null) return NotFound();
        var depreciation=await db.AssetDepreciations.AsNoTracking().Where(x=>x.CompanyId==companyId && x.FixedAssetId==assetId).OrderBy(x=>x.PeriodEnd).ToListAsync(ct);
        var events=await db.FixedAssetEvents.AsNoTracking().Where(x=>x.CompanyId==companyId && x.FixedAssetId==assetId).OrderBy(x=>x.EventDate).ToListAsync(ct);
        return Ok(new { Asset=asset,AccumulatedDepreciation=depreciation.Sum(x=>x.Amount),BookValue=asset.AcquisitionCost-depreciation.Sum(x=>x.Amount),Depreciation=depreciation,Events=events });
    }
}
