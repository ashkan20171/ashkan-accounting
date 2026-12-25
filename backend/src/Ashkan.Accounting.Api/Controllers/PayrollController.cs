using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize]
[Route("api/companies/{companyId:guid}/payroll")]
public sealed class PayrollController(AccountingDbContext db) : ControllerBase
{
    private async Task<bool> Allowed(Guid companyId, CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User, out var userId) && await CompanyAccess.IsMemberAsync(db, userId, companyId, ct);

    [HttpGet("employees")]
    public async Task<IActionResult> Employees(Guid companyId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        return Ok(await db.Employees.AsNoTracking().Where(x => x.CompanyId == companyId).OrderBy(x => x.EmployeeNumber)
            .Select(x => new { x.Id, x.EmployeeNumber, x.FirstName, x.LastName, x.Department, x.JobTitle, x.HireDate, x.IsActive }).ToListAsync(ct));
    }

    public sealed record EmployeeRequest(string EmployeeNumber, string FirstName, string LastName, string? Email, string? Phone, string? Department, string? JobTitle, DateOnly HireDate);
    [HttpPost("employees")]
    public async Task<IActionResult> CreateEmployee(Guid companyId, EmployeeRequest request, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.EmployeeNumber) || string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            return BadRequest(new { message = "Employee number, first name and last name are required." });
        var number = request.EmployeeNumber.Trim();
        if (await db.Employees.AnyAsync(x => x.CompanyId == companyId && x.EmployeeNumber == number, ct)) return Conflict(new { message = "Employee number already exists." });
        var employee = new Employee { CompanyId = companyId, EmployeeNumber = number, FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(), Email = request.Email, Phone = request.Phone, Department = request.Department, JobTitle = request.JobTitle, HireDate = request.HireDate };
        db.Employees.Add(employee); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Employees), new { companyId }, new { employee.Id });
    }

    public sealed record ContractRequest(Guid EmployeeId, string ContractNumber, DateOnly StartDate, DateOnly? EndDate, decimal BaseSalary, string CurrencyCode);
    [HttpPost("contracts")]
    public async Task<IActionResult> CreateContract(Guid companyId, ContractRequest request, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        if (request.BaseSalary < 0 || request.StartDate == default || string.IsNullOrWhiteSpace(request.ContractNumber) || string.IsNullOrWhiteSpace(request.CurrencyCode) || request.CurrencyCode.Length != 3)
            return BadRequest(new { message = "Invalid contract data." });
        if (!await db.Employees.AnyAsync(x => x.Id == request.EmployeeId && x.CompanyId == companyId && x.IsActive, ct)) return NotFound(new { message = "Active employee was not found." });
        var contract = new EmploymentContract { CompanyId = companyId, EmployeeId = request.EmployeeId, ContractNumber = request.ContractNumber.Trim(), StartDate = request.StartDate, EndDate = request.EndDate, BaseSalary = request.BaseSalary, CurrencyCode = request.CurrencyCode.ToUpperInvariant() };
        db.EmploymentContracts.Add(contract); await db.SaveChangesAsync(ct);
        return Ok(new { contract.Id });
    }

    public sealed record ComponentRequest(string Code, string Name, PayrollComponentKind Kind, PayrollCalculationType CalculationType, decimal Value, bool IsTaxable, bool IsInsurable, DateOnly EffectiveFrom, DateOnly? EffectiveTo);
    [HttpGet("components")]
    public async Task<IActionResult> Components(Guid companyId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        return Ok(await db.PayrollComponents.AsNoTracking().Where(x => x.CompanyId == companyId).OrderBy(x => x.Code).ToListAsync(ct));
    }

    [HttpPost("components")]
    public async Task<IActionResult> CreateComponent(Guid companyId, ComponentRequest request, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name) || request.Value < 0 ||
            !Enum.IsDefined(request.Kind) || !Enum.IsDefined(request.CalculationType) ||
            (request.CalculationType == PayrollCalculationType.PercentageOfBase && request.Value > 100) ||
            (request.EffectiveTo.HasValue && request.EffectiveTo < request.EffectiveFrom))
            return BadRequest(new { message = "Invalid component. Percentage values must be between 0 and 100." });
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.PayrollComponents.AnyAsync(x => x.CompanyId == companyId && x.Code == code && x.EffectiveFrom == request.EffectiveFrom, ct))
            return Conflict(new { message = "Component code already exists for this effective date." });
        var component = new PayrollComponent { CompanyId = companyId, Code = code, Name = request.Name.Trim(), Kind = request.Kind, CalculationType = request.CalculationType, Value = request.Value, IsTaxable = request.IsTaxable, IsInsurable = request.IsInsurable, EffectiveFrom = request.EffectiveFrom, EffectiveTo = request.EffectiveTo };
        db.PayrollComponents.Add(component); await db.SaveChangesAsync(ct);
        return Ok(new { component.Id });
    }

    public sealed record RunRequest(Guid FiscalYearId, string PeriodCode, DateOnly PeriodStart, DateOnly PeriodEnd, Guid? ProjectId=null, Guid? CostCenterId=null);
    [HttpPost("runs")]
    public async Task<IActionResult> CreateRun(Guid companyId, RunRequest request, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        if (request.PeriodStart > request.PeriodEnd || string.IsNullOrWhiteSpace(request.PeriodCode)) return BadRequest(new { message = "Invalid payroll period." });
        var fy = await db.FiscalYears.AsNoTracking().AnyAsync(x => x.Id == request.FiscalYearId && x.CompanyId == companyId && !x.IsClosed && request.PeriodStart >= x.StartDate && request.PeriodEnd <= x.EndDate, ct);
        if (!fy) return BadRequest(new { message = "Payroll period must be inside an open fiscal year." });
        if (await db.PayrollRuns.AnyAsync(x => x.CompanyId == companyId && x.FiscalYearId == request.FiscalYearId && x.PeriodCode == request.PeriodCode, ct))
            return Conflict(new { message = "A payroll run already exists for this period." });
        if (request.ProjectId.HasValue && !await db.Projects.AnyAsync(x=>x.Id==request.ProjectId && x.CompanyId==companyId && x.Status!=ProjectStatus.Cancelled,ct)) return BadRequest(new {message="Invalid project."});
        if (request.CostCenterId.HasValue && !await db.CostCenters.AnyAsync(x=>x.Id==request.CostCenterId && x.CompanyId==companyId && x.IsActive,ct)) return BadRequest(new {message="Invalid cost center."});
        var run = new PayrollRun { CompanyId = companyId, FiscalYearId = request.FiscalYearId, PeriodCode = request.PeriodCode.Trim(), PeriodStart = request.PeriodStart, PeriodEnd = request.PeriodEnd, ProjectId=request.ProjectId, CostCenterId=request.CostCenterId };
        db.PayrollRuns.Add(run); await db.SaveChangesAsync(ct);
        return Ok(new { run.Id, run.Status });
    }

    [HttpGet("runs")]
    public async Task<IActionResult> Runs(Guid companyId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        return Ok(await db.PayrollRuns.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.PeriodStart)
            .Select(x => new { x.Id, x.PeriodCode, x.PeriodStart, x.PeriodEnd, x.Status, x.TotalEarnings, x.TotalDeductions, x.NetPay }).ToListAsync(ct));
    }

    [HttpPost("runs/{runId:guid}/calculate")]
    public async Task<IActionResult> Calculate(Guid companyId, Guid runId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        var run = await db.PayrollRuns.Include(x => x.Lines).ThenInclude(x => x.Items).SingleOrDefaultAsync(x => x.Id == runId && x.CompanyId == companyId, ct);
        if (run is null) return NotFound();
        if (run.Status is not PayrollRunStatus.Draft and not PayrollRunStatus.Calculated) return Conflict(new { message = "Only draft or calculated runs can be recalculated." });
        db.PayrollLines.RemoveRange(run.Lines);
        run.Lines.Clear();
        var employees = await db.Employees.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive && x.HireDate <= run.PeriodEnd && (x.TerminationDate == null || x.TerminationDate >= run.PeriodStart)).ToListAsync(ct);
        var employeeIds = employees.Select(e => e.Id).ToArray();
        var contracts = await db.EmploymentContracts.AsNoTracking().Where(x => x.CompanyId == companyId && employeeIds.Contains(x.EmployeeId) && x.IsActive && x.StartDate <= run.PeriodEnd && (x.EndDate == null || x.EndDate >= run.PeriodStart)).ToListAsync(ct);
        var components = await db.PayrollComponents.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive && x.EffectiveFrom <= run.PeriodEnd && (x.EffectiveTo == null || x.EffectiveTo >= run.PeriodStart)).ToListAsync(ct);
        foreach (var employee in employees)
        {
            var contract = contracts.Where(x => x.EmployeeId == employee.Id).OrderByDescending(x => x.StartDate).FirstOrDefault();
            if (contract is null) continue;
            var line = new PayrollLine { EmployeeId = employee.Id, BaseSalary = contract.BaseSalary, CurrencyCode = contract.CurrencyCode };
            foreach (var component in components)
            {
                var amount = component.CalculationType == PayrollCalculationType.Fixed ? component.Value : decimal.Round(contract.BaseSalary * component.Value / 100m, 4, MidpointRounding.AwayFromZero);
                if (amount > 0) line.Items.Add(new PayrollLineItem { PayrollComponentId = component.Id, ComponentCode = component.Code, ComponentName = component.Name, Kind = component.Kind, Amount = amount });
            }
            line.GrossEarnings = line.BaseSalary + line.Items.Where(x => x.Kind == PayrollComponentKind.Earning).Sum(x => x.Amount);
            line.TotalDeductions = line.Items.Where(x => x.Kind == PayrollComponentKind.Deduction).Sum(x => x.Amount);
            line.NetPay = line.GrossEarnings - line.TotalDeductions;
            if (line.NetPay < 0) return BadRequest(new { message = $"Deductions exceed gross earnings for employee {employee.EmployeeNumber}." });
            run.Lines.Add(line);
        }
        run.TotalEarnings = run.Lines.Sum(x => x.GrossEarnings);
        run.TotalDeductions = run.Lines.Sum(x => x.TotalDeductions);
        run.NetPay = run.Lines.Sum(x => x.NetPay);
        run.Status = PayrollRunStatus.Calculated;
        await db.SaveChangesAsync(ct);
        return Ok(new { run.Id, run.Status, EmployeeCount = run.Lines.Count, run.TotalEarnings, run.TotalDeductions, run.NetPay });
    }

    [HttpPost("runs/{runId:guid}/approve")]
    public async Task<IActionResult> Approve(Guid companyId, Guid runId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) || !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return NotFound();
        return Conflict(new { message = "Use the multi-step workflow endpoint to approve payroll runs." });
    }

    [HttpGet("runs/{runId:guid}/payslips")]
    public async Task<IActionResult> Payslips(Guid companyId, Guid runId, CancellationToken ct)
    {
        if (!await Allowed(companyId, ct)) return Forbid();
        var run = await db.PayrollRuns.AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Items).SingleOrDefaultAsync(x => x.Id == runId && x.CompanyId == companyId, ct);
        if (run is null) return NotFound();
        var ids = run.Lines.Select(x => x.EmployeeId).ToArray();
        var employees = await db.Employees.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return Ok(run.Lines.Select(line => new { Employee = employees.TryGetValue(line.EmployeeId, out var e) ? new { e.EmployeeNumber, e.FirstName, e.LastName, e.Department } : null, line.BaseSalary, line.GrossEarnings, line.TotalDeductions, line.NetPay, line.CurrencyCode, Items = line.Items.Select(i => new { i.ComponentCode, i.ComponentName, i.Kind, i.Amount }) }));
    }
}
