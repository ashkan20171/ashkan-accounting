namespace Ashkan.Accounting.Api.Identity;

public sealed class SecurityOperationsEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? CompanyId { get; set; }
    public Guid? UserId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string Category { get; set; } = "Access";
    public string EventType { get; set; } = "AccessDenied";
    public string Severity { get; set; } = "High";
    public string Outcome { get; set; } = "Denied";
    public string? RemoteIp { get; set; }
    public string? RequestPath { get; set; }
    public string Details { get; set; } = string.Empty;
}

public sealed class SecurityIncident
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid? SourceEventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Severity { get; set; } = "Medium";
    public string Status { get; set; } = "Open";
    public string? AssignedTo { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime? FirstResponseAtUtc { get; set; }
}

public sealed class SecurityDetectionRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = "Failed login burst";
    public string RuleType { get; set; } = "FailedLoginBurst";
    public int Threshold { get; set; } = 5;
    public int WindowMinutes { get; set; } = 15;
    public string Severity { get; set; } = "High";
    public bool IsEnabled { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SecurityDetectionRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid RuleId { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public int SignalsDetected { get; set; }
    public int IncidentsCreated { get; set; }
    public string Status { get; set; } = "Completed";
    public string Summary { get; set; } = string.Empty;
}


public sealed class SecurityComplianceEvaluation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public DateTime EvaluatedAtUtc { get; set; } = DateTime.UtcNow;
    public int Score { get; set; }
    public string OverallStatus { get; set; } = "Warning";
    public string Summary { get; set; } = string.Empty;
    public Guid EvaluatedByUserId { get; set; }
}

public sealed class SecurityComplianceCheckResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EvaluationId { get; set; }
    public Guid CompanyId { get; set; }
    public string CheckCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = "Warning";
    public string Evidence { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
}


public sealed class SecurityRiskPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public int FailedLoginWarningThreshold { get; set; } = 20;
    public int FailedLoginCriticalThreshold { get; set; } = 100;
    public int OpenIncidentWarningThreshold { get; set; } = 5;
    public int CriticalIncidentEscalationThreshold { get; set; } = 1;
    public int HighRiskLoginThreshold { get; set; } = 10;
    public bool CreateIncidentForCriticalSignals { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
}

public sealed class SecurityResponseAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid IncidentId { get; set; }
    public Guid PerformedByUserId { get; set; }
    public string ActionType { get; set; } = "Escalate";
    public string Notes { get; set; } = string.Empty;
    public DateTime PerformedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class SecurityIncidentActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid IncidentId { get; set; }
    public Guid ActorUserId { get; set; }
    public string ActivityType { get; set; } = "Comment";
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class SecurityIncidentSlaPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public int WarningLeadHours { get; set; } = 4;
    public int EscalateAfterOverdueHours { get; set; } = 2;
    public bool NotifyCompanyAdmins { get; set; } = true;
    public bool AutoEscalateSeverity { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
}
