namespace Ashkan.Accounting.Api.Domain.Entities;

public enum PartnerKind { Customer = 1, Supplier = 2, Both = 3 }
public sealed class BusinessPartner
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public PartnerKind Kind { get; set; }
    public string? NationalId { get; set; }
    public string? EconomicCode { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
