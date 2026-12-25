using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Security;

public static class CompanyAccess
{
    public static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    public static Task<bool> IsMemberAsync(AccountingDbContext db, Guid userId, Guid companyId, CancellationToken ct) =>
        db.CompanyMemberships.AsNoTracking().AnyAsync(x => x.UserId == userId && x.CompanyId == companyId && x.IsActive && x.Company.IsActive, ct);

    public static Task<bool> IsCompanyAdminAsync(AccountingDbContext db, Guid userId, Guid companyId, CancellationToken ct) =>
        db.CompanyMemberships.AsNoTracking().AnyAsync(x => x.UserId == userId && x.CompanyId == companyId && x.IsActive && x.Company.IsActive && (x.Role == "CompanyAdmin" || x.Role == "Owner"), ct);
}
