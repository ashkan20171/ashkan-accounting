namespace Ashkan.Accounting.Api.Domain.Entities;

public enum ProjectStatus { Planned = 1, Active = 2, OnHold = 3, Completed = 4, Cancelled = 5 }

public sealed class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal ContractValue { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;
    public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CostCenter
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Department { get; set; }
    public bool IsActive { get; set; } = true;
}

