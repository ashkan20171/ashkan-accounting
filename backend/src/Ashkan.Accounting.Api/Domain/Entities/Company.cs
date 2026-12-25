namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class Company
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string? NationalIdentifier { get; set; }
    public string? TaxIdentifier { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string BaseCurrency { get; set; } = "IRR";
    public string TimeZoneId { get; set; } = "Asia/Tehran";
    public string DefaultLanguage { get; set; } = "fa";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<FiscalYear> FiscalYears { get; set; } = new List<FiscalYear>();
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
}
