using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/account/sessions")]
public sealed class AccountSessionsController(AccountingDbContext db) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var id = UserId;
        var sessions = await db.RefreshTokens.AsNoTracking()
            .Where(x => x.UserId == id && x.RevokedAtUtc == null && x.ExpiresAtUtc > DateTime.UtcNow)
            .OrderByDescending(x => x.LastUsedAtUtc ?? x.CreatedAtUtc)
            .Select(x => new { x.Id, x.CompanyId, x.CreatedAtUtc, x.LastUsedAtUtc, x.ExpiresAtUtc, x.IpAddress, x.DeviceName, x.UserAgent })
            .ToListAsync(ct);
        return Ok(sessions);
    }

    [HttpDelete("{sessionId:guid}")]
    public async Task<IActionResult> Revoke(Guid sessionId, CancellationToken ct)
    {
        var session = await db.RefreshTokens.FirstOrDefaultAsync(x => x.Id == sessionId && x.UserId == UserId, ct);
        if (session is null) return NotFound();
        if (session.RevokedAtUtc is null) { session.RevokedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(ct); }
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> RevokeAll(CancellationToken ct)
    {
        var id = UserId;
        await db.RefreshTokens.Where(x => x.UserId == id && x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAtUtc, DateTime.UtcNow), ct);
        return NoContent();
    }
}
