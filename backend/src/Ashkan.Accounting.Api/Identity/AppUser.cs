using Microsoft.AspNetCore.Identity;

namespace Ashkan.Accounting.Api.Identity;

public sealed class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<CompanyMembership> Memberships { get; set; } = new List<CompanyMembership>();
}

public sealed class AppRole : IdentityRole<Guid> { }
