namespace Ashkan.Accounting.Api.Domain.Entities;

public enum ApprovalStatus { Pending = 1, Approved = 2, Rejected = 3, Cancelled = 4 }
public enum ApprovalStepStatus { Waiting = 1, Pending = 2, Approved = 3, Rejected = 4, Skipped = 5 }

public sealed class WorkflowApproval
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public Guid DocumentId { get; set; }
    public string DocumentTitle { get; set; } = string.Empty;
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public Guid SubmittedByUserId { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public ICollection<WorkflowApprovalStep> Steps { get; set; } = new List<WorkflowApprovalStep>();
}

public sealed class WorkflowApprovalStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ApprovalId { get; set; }
    public WorkflowApproval Approval { get; set; } = null!;
    public int Sequence { get; set; }
    public string RequiredRole { get; set; } = "CompanyAdmin";
    public ApprovalStepStatus Status { get; set; } = ApprovalStepStatus.Waiting;
    public Guid? DecidedByUserId { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? Comment { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime? SlaWarningSentAtUtc { get; set; }
    public DateTime? EscalatedAtUtc { get; set; }
    public int EscalationLevel { get; set; }
}
