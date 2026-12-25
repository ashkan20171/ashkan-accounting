using System.ComponentModel.DataAnnotations;

namespace Ashkan.Accounting.Api.Domain.Entities;

public enum PayrollComponentKind { Earning = 1, Deduction = 2 }
public enum PayrollCalculationType { Fixed = 1, PercentageOfBase = 2 }
public enum PayrollRunStatus { Draft = 1, Calculated = 2, Approved = 3, Posted = 4, Paid = 5, Cancelled = 6, PendingApproval = 7 }

public sealed class Employee
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string EmployeeNumber { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Department { get; set; }
    public string? JobTitle { get; set; }
    public DateOnly HireDate { get; set; }
    public DateOnly? TerminationDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EmploymentContract
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid EmployeeId { get; set; }
    public string ContractNumber { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal BaseSalary { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public bool IsActive { get; set; } = true;
}

public sealed class PayrollComponent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public PayrollComponentKind Kind { get; set; }
    public PayrollCalculationType CalculationType { get; set; }
    public decimal Value { get; set; }
    public bool IsTaxable { get; set; }
    public bool IsInsurable { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PayrollRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string PeriodCode { get; set; } = "";
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Draft;
    public Guid? ProjectId { get; set; }
    public Guid? CostCenterId { get; set; }
    public decimal TotalEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public ICollection<PayrollLine> Lines { get; set; } = new List<PayrollLine>();
}

public sealed class PayrollLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayrollRunId { get; set; }
    public Guid EmployeeId { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal GrossEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public ICollection<PayrollLineItem> Items { get; set; } = new List<PayrollLineItem>();
}

public sealed class PayrollLineItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayrollLineId { get; set; }
    public Guid? PayrollComponentId { get; set; }
    public string ComponentCode { get; set; } = "";
    public string ComponentName { get; set; } = "";
    public PayrollComponentKind Kind { get; set; }
    public decimal Amount { get; set; }
}
