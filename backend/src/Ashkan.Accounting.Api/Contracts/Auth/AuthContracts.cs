using System.ComponentModel.DataAnnotations;

namespace Ashkan.Accounting.Api.Contracts.Auth;

public sealed record RegisterRequest(
    [Required, StringLength(160, MinimumLength = 2)] string DisplayName,
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, MinLength(10), StringLength(100)] string Password,
    [Required, StringLength(200, MinimumLength = 2)] string CompanyName);

public sealed record LoginRequest([Required, EmailAddress] string Email, [Required] string Password, Guid? CompanyId, string? TwoFactorCode = null);
public sealed record RefreshRequest([Required] string RefreshToken);
public sealed record RevokeRequest([Required] string RefreshToken);
public sealed record CompanySummary(Guid Id, string Name, string Role);
public sealed record AuthResponse(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAtUtc, Guid? ActiveCompanyId, object User, IReadOnlyList<CompanySummary> Companies);
public sealed record CreateCompanyRequest([Required, StringLength(200, MinimumLength = 2)] string Name, [StringLength(20)] string? BaseCurrency);

public sealed record MfaCodeRequest([Required, StringLength(10, MinimumLength = 6)] string Code);
