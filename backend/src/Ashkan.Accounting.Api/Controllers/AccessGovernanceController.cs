using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ashkan.Accounting.Api.Contracts.AccessGovernance;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/access-governance")]
public sealed class AccessGovernanceController(
    AccountingDbContext db, UserManager<AppUser> users, SignInManager<AppUser> signIn) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string? CurrentIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private async Task<bool> IsCompanyAdmin(Guid companyId, CancellationToken ct) =>
        await db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId &&
            x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin", ct);

    [HttpGet("policy")]
    public async Task<IActionResult> GetPolicy(Guid companyId, CancellationToken ct)
    {
        if (!await db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId && x.IsActive && x.Company.IsActive, ct)) return Forbid();
        var policy = await db.CompanyAccessPolicies.AsNoTracking().FirstOrDefaultAsync(x => x.CompanyId == companyId, ct);
        if (policy is null) return Ok(new { companyId, requireMfaForAdmins = true, requireStepUpForSensitiveOperations = true, sessionIdleMinutes = 60, maximumSessionHours = 12, allowedIpRanges = Array.Empty<string>() });
        return Ok(new { policy.CompanyId, policy.RequireMfaForAdmins, policy.RequireStepUpForSensitiveOperations, policy.SessionIdleMinutes, policy.MaximumSessionHours, allowedIpRanges = JsonSerializer.Deserialize<string[]>(policy.AllowedIpRangesJson) ?? Array.Empty<string>(), policy.UpdatedAtUtc });
    }

    [HttpPut("policy"), Authorize(Roles = "CompanyAdmin")]
    public async Task<IActionResult> UpdatePolicy(Guid companyId, UpdateAccessPolicyRequest request, CancellationToken ct)
    {
        if (!await IsCompanyAdmin(companyId, ct)) return Forbid();
        if (request.AllowedIpRanges.Length > 100 || request.AllowedIpRanges.Any(x => !IsValidCidr(x)))
            return BadRequest(new { message = "AllowedIpRanges must contain valid IPv4/IPv6 CIDR ranges (maximum 100)." });
        var item = await db.CompanyAccessPolicies.FirstOrDefaultAsync(x => x.CompanyId == companyId, ct);
        if (item is null) { item = new CompanyAccessPolicy { CompanyId = companyId }; db.CompanyAccessPolicies.Add(item); }
        item.RequireMfaForAdmins = request.RequireMfaForAdmins;
        item.RequireStepUpForSensitiveOperations = request.RequireStepUpForSensitiveOperations;
        item.SessionIdleMinutes = request.SessionIdleMinutes;
        item.MaximumSessionHours = request.MaximumSessionHours;
        item.AllowedIpRangesJson = JsonSerializer.Serialize(request.AllowedIpRanges);
        item.UpdatedAtUtc = DateTime.UtcNow; item.UpdatedByUserId = UserId;
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.CompanyId, item.RequireMfaForAdmins, item.RequireStepUpForSensitiveOperations, item.SessionIdleMinutes, item.MaximumSessionHours, allowedIpRanges = request.AllowedIpRanges, item.UpdatedAtUtc });
    }

    [HttpGet("devices")]
    public async Task<IActionResult> Devices(Guid companyId, CancellationToken ct)
    {
        if (!await db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId && x.IsActive, ct)) return Forbid();
        var devices = await db.TrustedDevices.AsNoTracking().Where(x => x.UserId == UserId && x.RevokedAtUtc == null && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > DateTime.UtcNow))
            .OrderByDescending(x => x.LastSeenAtUtc).Select(x => new { x.Id, x.DeviceName, x.LastIpAddress, x.CreatedAtUtc, x.LastSeenAtUtc, x.ExpiresAtUtc }).ToListAsync(ct);
        return Ok(devices);
    }

    [HttpPost("devices")]
    public async Task<IActionResult> TrustCurrentDevice(Guid companyId, TrustDeviceRequest request, CancellationToken ct)
    {
        if (!await db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId && x.IsActive, ct)) return Forbid();
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var hash = Hash(secret);
        db.TrustedDevices.Add(new TrustedDevice { UserId = UserId, DeviceKeyHash = hash, DeviceName = request.DeviceName.Trim(), LastIpAddress = CurrentIp, ExpiresAtUtc = DateTime.UtcNow.AddDays(90) });
        await db.SaveChangesAsync(ct);
        Response.Cookies.Append("ashkan_trusted_device", secret, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Expires = DateTimeOffset.UtcNow.AddDays(90), IsEssential = true });
        return Ok(new { message = "Device trust registered for this browser.", expiresAtUtc = DateTime.UtcNow.AddDays(90) });
    }

    [HttpGet("devices/current")]
    public async Task<IActionResult> CurrentDevice(Guid companyId, CancellationToken ct)
    {
        if (!await db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId && x.IsActive, ct)) return Forbid();
        var secret = Request.Cookies["ashkan_trusted_device"];
        if (string.IsNullOrWhiteSpace(secret)) return Ok(new { trusted = false });
        var hash = Hash(secret);
        var device = await db.TrustedDevices.FirstOrDefaultAsync(x => x.UserId == UserId && x.DeviceKeyHash == hash && x.RevokedAtUtc == null && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > DateTime.UtcNow), ct);
        if (device is null) return Ok(new { trusted = false });
        device.LastSeenAtUtc = DateTime.UtcNow; device.LastIpAddress = CurrentIp;
        await db.SaveChangesAsync(ct);
        return Ok(new { trusted = true, device.Id, device.DeviceName, device.LastSeenAtUtc });
    }

    [HttpDelete("devices/{deviceId:guid}")]
    public async Task<IActionResult> RevokeDevice(Guid companyId, Guid deviceId, CancellationToken ct)
    {
        if (!await db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId && x.IsActive, ct)) return Forbid();
        var device = await db.TrustedDevices.FirstOrDefaultAsync(x => x.Id == deviceId && x.UserId == UserId, ct);
        if (device is null) return NotFound();
        device.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("step-up/verify")]
    public async Task<IActionResult> VerifyStepUp(Guid companyId, StepUpRequest request, CancellationToken ct)
    {
        if (!await db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId && x.IsActive, ct)) return Forbid();
        var user = await users.FindByIdAsync(UserId.ToString());
        if (user is null || !user.IsActive || !await users.CheckPasswordAsync(user, request.Password)) return Unauthorized(new { message = "Re-authentication failed." });
        if (await users.GetTwoFactorEnabledAsync(user))
        {
            var code = (request.TwoFactorCode ?? "").Replace(" ", "").Replace("-", "");
            if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
                return Unauthorized(new { message = "Authenticator verification failed." });
        }
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        db.StepUpGrants.Add(new StepUpGrant { UserId = UserId, TokenHash = Hash(token), Purpose = request.Purpose.Trim(), ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5) });
        await db.SaveChangesAsync(ct);
        return Ok(new { grantToken = token, expiresInSeconds = 300, purpose = request.Purpose });
    }

    [HttpPost("step-up/consume")]
    public async Task<IActionResult> ConsumeStepUp(Guid companyId, ConsumeStepUpRequest request, CancellationToken ct)
    {
        if (!await db.CompanyMemberships.AnyAsync(x => x.UserId == UserId && x.CompanyId == companyId && x.IsActive, ct)) return Forbid();
        var consumedAt = DateTime.UtcNow;
        var affected = await db.StepUpGrants
            .Where(x => x.UserId == UserId && x.TokenHash == Hash(request.GrantToken) &&
                x.Purpose == request.Purpose && x.ConsumedAtUtc == null && x.ExpiresAtUtc > consumedAt)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ConsumedAtUtc, consumedAt), ct);
        if (affected != 1) return Unauthorized(new { valid = false, message = "Grant is invalid, expired, or already consumed." });
        return Ok(new { valid = true, consumedAtUtc = consumedAt });
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static bool IsValidCidr(string value)
    {
        var parts = value.Split('/', 2);
        if (!IPAddress.TryParse(parts[0], out var address)) return false;
        if (parts.Length == 1) return true;
        return int.TryParse(parts[1], out var prefix) && prefix >= 0 && prefix <= (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128);
    }
}
