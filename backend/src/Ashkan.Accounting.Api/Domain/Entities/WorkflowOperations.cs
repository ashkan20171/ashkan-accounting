namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class InAppNotification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid UserId { get; set; }
    public string Category { get; set; } = "workflow";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ResourceType { get; set; }
    public Guid? ResourceId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }
}

public sealed class WorkflowPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string ApprovalRolesJson { get; set; } = "[\"CompanyAdmin\"]";
    public bool IsEnabled { get; set; } = true;
    public int StepSlaHours { get; set; } = 24;
    public int WarningLeadHours { get; set; } = 4;
    public string EscalationRole { get; set; } = "CompanyAdmin";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
}

public sealed class WorkflowAuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid ApprovalId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public Guid ActorUserId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
