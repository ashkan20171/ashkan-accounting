namespace Ashkan.Accounting.Api.Domain.Entities;

public enum BankAccountingAttemptStatus { Started=1, Succeeded=2, Failed=3, Recovered=4 }

public sealed class BankAccountingJobAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid JobId { get; set; }
    public int AttemptNumber { get; set; }
    public string WorkerId { get; set; } = string.Empty;
    public BankAccountingAttemptStatus Status { get; set; } = BankAccountingAttemptStatus.Started;
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAtUtc { get; set; }
    public long? DurationMilliseconds { get; set; }
    public string? ErrorMessage { get; set; }
}
