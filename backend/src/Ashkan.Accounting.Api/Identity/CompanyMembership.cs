namespace Ashkan.Accounting.Api.Identity;

public sealed class CompanyMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public Guid CompanyId { get; set; }
    public Domain.Entities.Company Company { get; set; } = null!;
    public string Role { get; set; } = "CompanyAdmin";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
