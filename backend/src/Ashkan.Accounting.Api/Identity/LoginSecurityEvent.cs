namespace Ashkan.Accounting.Api.Identity;

public sealed class LoginSecurityEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public string EmailFingerprint { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string Outcome { get; set; } = "Failed";
    public string Reason { get; set; } = "InvalidCredentials";
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public int RiskScore { get; set; }
    public bool IsNewIp { get; set; }
}
