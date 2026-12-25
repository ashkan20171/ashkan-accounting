using System.ComponentModel.DataAnnotations;

namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class ManagedEmailTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    [MaxLength(100)] public string Key { get; set; } = string.Empty;
    [MaxLength(160)] public string Name { get; set; } = string.Empty;
    [MaxLength(5)] public string Language { get; set; } = "en";
    [MaxLength(250)] public string SubjectTemplate { get; set; } = string.Empty;
    public string BodyTemplate { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EmailSuppression
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    [MaxLength(254)] public string Email { get; set; } = string.Empty;
    [MaxLength(40)] public string Reason { get; set; } = "UserRequest";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EmailAllowlist
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    [MaxLength(254)] public string Email { get; set; } = string.Empty;
    [MaxLength(160)] public string Note { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public enum EmailConsentStatus { Granted = 1, Withdrawn = 2 }

public sealed class EmailConsent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    [MaxLength(254)] public string Email { get; set; } = string.Empty;
    [MaxLength(40)] public string Purpose { get; set; } = "Marketing";
    public EmailConsentStatus Status { get; set; } = EmailConsentStatus.Granted;
    [MaxLength(80)] public string Source { get; set; } = "Admin";
    [MaxLength(80)] public string ConsentVersion { get; set; } = "1";
    [MaxLength(1000)] public string? EvidenceReference { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? WithdrawnAtUtc { get; set; }
}

public sealed class EmailConsentAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid ConsentId { get; set; }
    [MaxLength(254)] public string Email { get; set; } = string.Empty;
    [MaxLength(40)] public string Purpose { get; set; } = "Marketing";
    [MaxLength(20)] public string Action { get; set; } = string.Empty;
    [MaxLength(80)] public string Source { get; set; } = string.Empty;
    [MaxLength(80)] public string ConsentVersion { get; set; } = string.Empty;
    [MaxLength(1000)] public string? EvidenceReference { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}


public enum EmailPrivacyRequestType { Access = 1, Erasure = 2, Rectification = 3 }
public enum EmailPrivacyRequestStatus { Submitted = 1, InReview = 2, Completed = 3, Rejected = 4 }

public sealed class EmailPrivacyRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid RequesterUserId { get; set; }
    [MaxLength(254)] public string RequesterEmail { get; set; } = string.Empty;
    public EmailPrivacyRequestType RequestType { get; set; }
    public EmailPrivacyRequestStatus Status { get; set; } = EmailPrivacyRequestStatus.Submitted;
    [MaxLength(2000)] public string Details { get; set; } = string.Empty;
    [MaxLength(2000)] public string? ResolutionNote { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
    public Guid? ResolvedByUserId { get; set; }
}


public sealed class DataRetentionPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    [MaxLength(60)] public string DataCategory { get; set; } = "EmailDelivery";
    public int RetentionDays { get; set; } = 365;
    public bool AnonymizeAfterRetention { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
}

public sealed class DataRetentionExecution
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    [MaxLength(60)] public string DataCategory { get; set; } = "EmailDelivery";
    public DateTime CutoffUtc { get; set; }
    public int RecordsAnonymized { get; set; }
    public DateTime ExecutedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid ExecutedByUserId { get; set; }
    [MaxLength(80)] public string Operation { get; set; } = "Anonymize";
}


public sealed class SensitiveOperationApproval
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string OperationType { get; set; } = "EmailDeliveryAnonymization";
    public string Status { get; set; } = "Pending";
    public Guid RequestedByUserId { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public Guid? ExecutedByUserId { get; set; }
    public Guid? RejectedByUserId { get; set; }
    public DateTime CutoffUtc { get; set; }
    public int RetentionDaysSnapshot { get; set; }
    public int EligibleRecordsSnapshot { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? DecisionNote { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? ExecutedAtUtc { get; set; }
    public DateTime? RejectedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}

public sealed class SensitiveOperationAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid ApprovalId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid ActorUserId { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
