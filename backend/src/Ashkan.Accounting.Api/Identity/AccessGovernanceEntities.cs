namespace Ashkan.Accounting.Api.Identity;

public sealed class TrustedDevice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string DeviceKeyHash { get; set; } = string.Empty;
    public string DeviceName { get; set; } = "Trusted device";
    public string? LastIpAddress { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

public sealed class CompanyAccessPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public bool RequireMfaForAdmins { get; set; } = true;
    public bool RequireStepUpForSensitiveOperations { get; set; } = true;
    public int SessionIdleMinutes { get; set; } = 60;
    public int MaximumSessionHours { get; set; } = 12;
    public string AllowedIpRangesJson { get; set; } = "[]";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? UpdatedByUserId { get; set; }
}
