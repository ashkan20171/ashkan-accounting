namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class AutomationWorkerHeartbeat
{
    public string WorkerId { get; set; } = string.Empty;
    public DateTime LastSeenAtUtc { get; set; } = DateTime.UtcNow;
    public string HostName { get; set; } = string.Empty;
    public string Status { get; set; } = "Running";
    public string? LastError { get; set; }
}
