using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

public sealed record UpdateMemberRoleRequest(string Role);
public sealed record UpdateMemberStatusRequest(bool IsActive);
public sealed record AddCompanyMemberRequest(string Email, string Role);

[ApiController, Authorize, Route("api/company-members")]
public sealed class CompanyMembersController(AccountingDbContext db) : ControllerBase
{
    private static readonly string[] AllowedRoles = ["CompanyAdmin", "Accountant", "Viewer"];

    [HttpGet]
    public async Task<IActionResult> GetMembers(CancellationToken ct)
    {
        if (!TryGetContext(out var userId, out var companyId)) return Unauthorized();
        if (!await IsCompanyAdmin(userId, companyId, ct)) return Forbid();
        var members = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.User.DisplayName)
            .Select(x => new { x.UserId, x.User.DisplayName, x.User.Email, x.Role, x.IsActive, x.CreatedAtUtc })
            .ToListAsync(ct);
        return Ok(members);
    }

    [HttpPost]
    public async Task<IActionResult> AddMember(AddCompanyMemberRequest request, CancellationToken ct)
    {
        if (!TryGetContext(out var userId, out var companyId)) return Unauthorized();
        if (!await IsCompanyAdmin(userId, companyId, ct)) return Forbid();
        if (!AllowedRoles.Contains(request.Role, StringComparer.Ordinal)) return BadRequest(new { message = "Role must be CompanyAdmin, Accountant, or Viewer." });
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await db.Users.FirstOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail && x.IsActive, ct);
        if (user is null) return NotFound(new { message = "No active Ashkan user exists with this email address. Invitations are not available in this phase." });
        if (await db.CompanyMemberships.AnyAsync(x => x.UserId == user.Id && x.CompanyId == companyId, ct)) return Conflict(new { message = "This user is already a member of the company." });
        var membership = new Ashkan.Accounting.Api.Identity.CompanyMembership { UserId = user.Id, CompanyId = companyId, Role = request.Role };
        db.CompanyMemberships.Add(membership);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetMembers), new { userId = user.Id }, new { userId = user.Id, user.DisplayName, user.Email, membership.Role, membership.IsActive });
    }

    [HttpPatch("{memberUserId:guid}/role")]
    public async Task<IActionResult> UpdateRole(Guid memberUserId, UpdateMemberRoleRequest request, CancellationToken ct)
    {
        if (!TryGetContext(out var userId, out var companyId)) return Unauthorized();
        if (!await IsCompanyAdmin(userId, companyId, ct)) return Forbid();
        if (!AllowedRoles.Contains(request.Role, StringComparer.Ordinal)) return BadRequest(new { message = "Role must be CompanyAdmin, Accountant, or Viewer." });
        if (memberUserId == userId) return BadRequest(new { message = "You cannot change your own role." });
        var member = await db.CompanyMemberships.FirstOrDefaultAsync(x => x.UserId == memberUserId && x.CompanyId == companyId, ct);
        if (member is null) return NotFound();
        if (member.Role == "CompanyAdmin" && request.Role != "CompanyAdmin")
        {
            var adminCount = await db.CompanyMemberships.CountAsync(x => x.CompanyId == companyId && x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin", ct);
            if (adminCount <= 1) return Conflict(new { message = "A company must retain at least one active CompanyAdmin." });
        }
        member.Role = request.Role;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPatch("{memberUserId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid memberUserId, UpdateMemberStatusRequest request, CancellationToken ct)
    {
        if (!TryGetContext(out var userId, out var companyId)) return Unauthorized();
        if (!await IsCompanyAdmin(userId, companyId, ct)) return Forbid();
        if (memberUserId == userId) return BadRequest(new { message = "You cannot deactivate your own membership." });
        var member = await db.CompanyMemberships.FirstOrDefaultAsync(x => x.UserId == memberUserId && x.CompanyId == companyId, ct);
        if (member is null) return NotFound();
        if (!request.IsActive && member.IsActive && member.Role == "CompanyAdmin")
        {
            var adminCount = await db.CompanyMemberships.CountAsync(x => x.CompanyId == companyId && x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin", ct);
            if (adminCount <= 1) return Conflict(new { message = "A company must retain at least one active CompanyAdmin." });
        }
        member.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private bool TryGetContext(out Guid userId, out Guid companyId)
    {
        userId = Guid.Empty; companyId = Guid.Empty;
        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId)
            && Guid.TryParse(User.FindFirstValue("company_id"), out companyId);
    }

    private Task<bool> IsCompanyAdmin(Guid userId, Guid companyId, CancellationToken ct) =>
        db.CompanyMemberships.AnyAsync(x => x.UserId == userId && x.CompanyId == companyId && x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin", ct);
}
