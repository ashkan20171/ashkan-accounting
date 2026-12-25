using System.ComponentModel.DataAnnotations;

namespace Ashkan.Accounting.Api.Contracts.AccessGovernance;

public sealed record UpdateAccessPolicyRequest(
    bool RequireMfaForAdmins,
    bool RequireStepUpForSensitiveOperations,
    [Range(5, 1440)] int SessionIdleMinutes,
    [Range(1, 72)] int MaximumSessionHours,
    string[] AllowedIpRanges);

public sealed record TrustDeviceRequest([Required, StringLength(120, MinimumLength = 2)] string DeviceName);
public sealed record StepUpRequest([Required] string Password, string? TwoFactorCode, [Required, StringLength(100, MinimumLength = 3)] string Purpose);
public sealed record ConsumeStepUpRequest([Required] string GrantToken, [Required] string Purpose);
