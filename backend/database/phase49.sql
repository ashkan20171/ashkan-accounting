/* Phase 49 - Dual-control sensitive privacy operations. Run after phase48.sql. */
IF OBJECT_ID(N'dbo.SensitiveOperationApprovals', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SensitiveOperationApprovals (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_SensitiveOperationApprovals PRIMARY KEY,
  CompanyId uniqueidentifier NOT NULL,
  OperationType nvarchar(80) NOT NULL,
  Status nvarchar(24) NOT NULL,
  RequestedByUserId uniqueidentifier NOT NULL,
  ApprovedByUserId uniqueidentifier NULL,
  ExecutedByUserId uniqueidentifier NULL,
  RejectedByUserId uniqueidentifier NULL,
  CutoffUtc datetime2 NOT NULL,
  RetentionDaysSnapshot int NOT NULL,
  EligibleRecordsSnapshot int NOT NULL,
  Reason nvarchar(1000) NOT NULL,
  DecisionNote nvarchar(1000) NULL,
  RequestedAtUtc datetime2 NOT NULL,
  ApprovedAtUtc datetime2 NULL,
  ExecutedAtUtc datetime2 NULL,
  RejectedAtUtc datetime2 NULL,
  ExpiresAtUtc datetime2 NOT NULL
 );
 CREATE INDEX IX_SensitiveOperationApprovals_CompanyId_Status_RequestedAtUtc ON dbo.SensitiveOperationApprovals(CompanyId,Status,RequestedAtUtc DESC);
END;
IF OBJECT_ID(N'dbo.SensitiveOperationAudits', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SensitiveOperationAudits (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_SensitiveOperationAudits PRIMARY KEY,
  CompanyId uniqueidentifier NOT NULL,
  ApprovalId uniqueidentifier NOT NULL,
  EventType nvarchar(40) NOT NULL,
  ActorUserId uniqueidentifier NOT NULL,
  Details nvarchar(2000) NOT NULL,
  OccurredAtUtc datetime2 NOT NULL
 );
 CREATE INDEX IX_SensitiveOperationAudits_CompanyId_OccurredAtUtc ON dbo.SensitiveOperationAudits(CompanyId,OccurredAtUtc DESC);
 CREATE INDEX IX_SensitiveOperationAudits_ApprovalId_OccurredAtUtc ON dbo.SensitiveOperationAudits(ApprovalId,OccurredAtUtc);
END;
