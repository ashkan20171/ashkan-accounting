using Ashkan.Accounting.Api.Contracts.Auth;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(UserManager<AppUser> users, SignInManager<AppUser> signIn, AccountingDbContext db, TokenService tokens) : ControllerBase
{
    [AllowAnonymous, HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var user = new AppUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), DisplayName = request.DisplayName.Trim(), EmailConfirmed = false };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded) return BadRequest(new { errors = created.Errors.Select(x => new { x.Code, x.Description }) });
        var company = new Company { Name = request.CompanyName.Trim(), BaseCurrency = "IRR" };
        db.Companies.Add(company); db.CompanyMemberships.Add(new CompanyMembership { UserId = user.Id, Company = company, Role = "CompanyAdmin" });
        db.Branches.Add(new Branch { Company = company, Code = "MAIN", Name = "دفتر مرکزی", IsHeadOffice = true });
        await db.SaveChangesAsync(ct);
        var (access, refresh, expires) = await tokens.CreateAsync(user, company.Id, ct);
        return Ok(await BuildResponse(user, company.Id, access, refresh, expires, ct));
    }

    [AllowAnonymous, HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
        {
            await RecordLoginEvent(null, normalizedEmail, null, "Failed", "InvalidCredentials", ct);
            return Unauthorized(new { message = "Invalid email or password." });
        }
        var passwordResult = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!passwordResult.Succeeded)
        {
            await RecordLoginEvent(user.Id, normalizedEmail, null, "Failed", passwordResult.IsLockedOut ? "AccountLocked" : "InvalidCredentials", ct);
            return Unauthorized(new { message = passwordResult.IsLockedOut ? "Account temporarily locked. Try again later." : "Invalid email or password." });
        }
        if (await users.GetTwoFactorEnabledAsync(user))
        {
            if (string.IsNullOrWhiteSpace(request.TwoFactorCode))
                return Ok(new { requiresTwoFactor = true, message = "Enter the authenticator code to continue." });
            var validCode = await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, request.TwoFactorCode.Replace(" ", "").Replace("-", ""));
            if (!validCode)
            {
                await RecordLoginEvent(user.Id, normalizedEmail, null, "Failed", "InvalidMfa", ct);
                return Unauthorized(new { message = "The authenticator code is invalid." });
            }
        }
        var companies = await db.CompanyMemberships.AsNoTracking().Where(x => x.UserId == user.Id && x.IsActive && x.Company.IsActive).Select(x => new CompanySummary(x.CompanyId, x.Company.Name, x.Role)).ToListAsync(ct);
        if (companies.Count == 0) return Forbid();
        var selected = request.CompanyId ?? (companies.Count == 1 ? companies[0].Id : (Guid?)null);
        if (selected is null) return Ok(new { requiresCompanySelection = true, user = new { user.Id, user.DisplayName, user.Email }, companies });
        if (!companies.Any(x => x.Id == selected)) return Forbid();
        await RecordLoginEvent(user.Id, normalizedEmail, selected, "Succeeded", "PasswordAndMfaVerified", ct);
        var (access, refresh, expires) = await tokens.CreateAsync(user, selected, ct);
        return Ok(await BuildResponse(user, selected, access, refresh, expires, ct));
    }

    [AllowAnonymous, HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var hash = TokenService.Hash(request.RefreshToken);
        var stored = await db.RefreshTokens.Include(x => x.User).FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (stored is null || !stored.IsActive || !stored.User.IsActive) return Unauthorized(new { message = "Refresh token is invalid or expired." });
        stored.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        try
        {
            var (access, refresh, expires) = await tokens.CreateAsync(stored.User, stored.CompanyId, ct);
            return Ok(await BuildResponse(stored.User, stored.CompanyId, access, refresh, expires, ct));
        }
        catch (Microsoft.IdentityModel.Tokens.SecurityTokenException)
        {
            return Unauthorized(new { message = "The account no longer has access to this company." });
        }
    }

    [Authorize, HttpPost("switch-company")]
    public async Task<IActionResult> SwitchCompany(SwitchCompanyRequest request, CancellationToken ct)
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(id, out var userId)) return Unauthorized();
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive) return Unauthorized();
        try
        {
            var (access, refresh, expires) = await tokens.CreateAsync(user, request.CompanyId, ct);
            return Ok(await BuildResponse(user, request.CompanyId, access, refresh, expires, ct));
        }
        catch (Microsoft.IdentityModel.Tokens.SecurityTokenException) { return Forbid(); }
    }

    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout(RevokeRequest request, CancellationToken ct)
    {
        var hash = TokenService.Hash(request.RefreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (stored is not null && stored.RevokedAtUtc is null && stored.UserId.ToString() == currentUserId) { stored.RevokedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(ct); }
        return NoContent();
    }

    [Authorize, HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(id, out var userId)) return Unauthorized();
        var user = await users.FindByIdAsync(userId.ToString()); if (user is null || !user.IsActive) return Unauthorized();
        var companies = await db.CompanyMemberships.AsNoTracking().Where(x => x.UserId == userId && x.IsActive && x.Company.IsActive).Select(x => new CompanySummary(x.CompanyId, x.Company.Name, x.Role)).ToListAsync(ct);
        return Ok(new { user = new { user.Id, user.DisplayName, user.Email }, companies, activeCompanyId = User.FindFirst("company_id")?.Value });
    }

    [Authorize, HttpGet("mfa/status")]
    public async Task<IActionResult> MfaStatus()
    {
        var user = await users.GetUserAsync(User);
        return user is null ? Unauthorized() : Ok(new { enabled = await users.GetTwoFactorEnabledAsync(user) });
    }

    [Authorize, HttpPost("mfa/setup")]
    public async Task<IActionResult> SetupMfa(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var key = await users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            var reset = await users.ResetAuthenticatorKeyAsync(user);
            if (!reset.Succeeded) return BadRequest(new { errors = reset.Errors.Select(x => x.Description) });
            key = await users.GetAuthenticatorKeyAsync(user);
        }
        var email = Uri.EscapeDataString(user.Email ?? user.UserName ?? "account");
        var issuer = Uri.EscapeDataString("Ashkan Accounting");
        return Ok(new { sharedKey = key, otpauthUri = $"otpauth://totp/{issuer}:{email}?secret={key}&issuer={issuer}&digits=6" });
    }

    [Authorize, HttpPost("mfa/enable")]
    public async Task<IActionResult> EnableMfa(MfaCodeRequest request)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var code = request.Code.Replace(" ", "").Replace("-", "");
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
            return BadRequest(new { message = "Invalid authenticator code." });
        var result = await users.SetTwoFactorEnabledAsync(user, true);
        return result.Succeeded ? Ok(new { enabled = true }) : BadRequest(new { errors = result.Errors.Select(x => x.Description) });
    }

    [Authorize, HttpPost("mfa/disable")]
    public async Task<IActionResult> DisableMfa(MfaCodeRequest request)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var code = request.Code.Replace(" ", "").Replace("-", "");
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
            return BadRequest(new { message = "Invalid authenticator code." });
        var result = await users.SetTwoFactorEnabledAsync(user, false);
        return result.Succeeded ? Ok(new { enabled = false }) : BadRequest(new { errors = result.Errors.Select(x => x.Description) });
    }

    private async Task RecordLoginEvent(Guid? userId, string normalizedEmail, Guid? companyId, string outcome, string reason, CancellationToken ct)
    {
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail)));
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var agent = Request.Headers.UserAgent.ToString();
        var recentFailures = await db.LoginSecurityEvents.CountAsync(x =>
            x.EmailFingerprint == fingerprint && x.Outcome == "Failed" &&
            x.OccurredAtUtc >= DateTime.UtcNow.AddMinutes(-15), ct);
        var priorIp = userId.HasValue
            ? await db.LoginSecurityEvents.AsNoTracking().Where(x => x.UserId == userId && x.Outcome == "Succeeded")
                .OrderByDescending(x => x.OccurredAtUtc).Select(x => x.IpAddress).FirstOrDefaultAsync(ct)
            : null;
        var isNewIp = outcome == "Succeeded" && !string.IsNullOrWhiteSpace(ip) &&
            !string.IsNullOrWhiteSpace(priorIp) && !string.Equals(ip, priorIp, StringComparison.OrdinalIgnoreCase);
        var score = Math.Min(100, (recentFailures * 15) + (isNewIp ? 35 : 0) + (reason == "InvalidMfa" ? 30 : 0));
        db.LoginSecurityEvents.Add(new LoginSecurityEvent
        {
            UserId = userId, EmailFingerprint = fingerprint, CompanyId = companyId,
            Outcome = outcome, Reason = reason, IpAddress = ip,
            UserAgent = string.IsNullOrWhiteSpace(agent) ? null : agent[..Math.Min(agent.Length, 500)],
            RiskScore = score, IsNewIp = isNewIp
        });
        await db.SaveChangesAsync(ct);
    }

    private async Task<AuthResponse> BuildResponse(AppUser user, Guid? activeCompanyId, string access, string refresh, DateTime expires, CancellationToken ct)
    {
        var companies = await db.CompanyMemberships.AsNoTracking().Where(x => x.UserId == user.Id && x.IsActive && x.Company.IsActive).Select(x => new CompanySummary(x.CompanyId, x.Company.Name, x.Role)).ToListAsync(ct);
        return new AuthResponse(access, refresh, expires, activeCompanyId, new { user.Id, user.DisplayName, user.Email }, companies);
    }
}
