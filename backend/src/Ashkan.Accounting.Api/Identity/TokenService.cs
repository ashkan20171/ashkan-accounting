using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Ashkan.Accounting.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Identity;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "AshkanAccounting";
    public string Audience { get; set; } = "AshkanAccounting.Client";
    public string Secret { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;
}

public sealed class TokenService(IOptions<JwtOptions> options, AccountingDbContext db, IHttpContextAccessor httpContextAccessor)
{
    private readonly JwtOptions _options = options.Value;
    public async Task<(string Access, string Refresh, DateTime Expires)> CreateAsync(AppUser user, Guid? companyId, CancellationToken ct)
    {
        var now = DateTime.UtcNow; var expires = now.AddMinutes(_options.AccessTokenMinutes);
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, user.Id.ToString()), new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.DisplayName), new(JwtRegisteredClaimNames.Email, user.Email ?? "") };
        if (companyId.HasValue)
        {
            var membership = await db.CompanyMemberships.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == user.Id && x.CompanyId == companyId && x.IsActive && x.Company.IsActive, ct);
            if (membership is null) throw new SecurityTokenException("The selected company is not available to this user.");
            claims.Add(new Claim("company_id", companyId.Value.ToString())); claims.Add(new Claim(ClaimTypes.Role, membership.Role));
        }
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
        var jwt = new JwtSecurityToken(_options.Issuer, _options.Audience, claims, now, expires, new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var http = httpContextAccessor.HttpContext;
        var agent = http?.Request.Headers.UserAgent.ToString();
        db.RefreshTokens.Add(new RefreshToken {
            UserId = user.Id, CompanyId = companyId, TokenHash = Hash(refresh),
            ExpiresAtUtc = now.AddDays(_options.RefreshTokenDays),
            IpAddress = http?.Connection.RemoteIpAddress?.ToString(),
            UserAgent = string.IsNullOrWhiteSpace(agent) ? null : agent[..Math.Min(agent.Length, 500)],
            DeviceName = string.IsNullOrWhiteSpace(agent) ? "Unknown device" : agent[..Math.Min(agent.Length, 120)],
            LastUsedAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        return (new JwtSecurityTokenHandler().WriteToken(jwt), refresh, expires);
    }
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
