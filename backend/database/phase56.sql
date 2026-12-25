/*
 Phase 56 — Advanced Threat Detection
 Apply after phase55.sql. Includes rule configuration and evaluation audit.
*/
IF OBJECT_ID(N'dbo.SecurityDetectionRules', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SecurityDetectionRules (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityDetectionRules PRIMARY KEY,
  CompanyId uniqueidentifier NOT NULL, Name nvarchar(160) NOT NULL,
  RuleType nvarchar(60) NOT NULL, Threshold int NOT NULL,
  WindowMinutes int NOT NULL, Severity nvarchar(16) NOT NULL,
  IsEnabled bit NOT NULL, CreatedAtUtc datetime2 NOT NULL, UpdatedAtUtc datetime2 NOT NULL
 );
 CREATE INDEX IX_SecurityDetectionRules_CompanyId_IsEnabled_RuleType
 ON dbo.SecurityDetectionRules(CompanyId, IsEnabled, RuleType);
END;
IF OBJECT_ID(N'dbo.SecurityDetectionRuns', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SecurityDetectionRuns (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityDetectionRuns PRIMARY KEY,
  CompanyId uniqueidentifier NOT NULL, RuleId uniqueidentifier NOT NULL,
  StartedAtUtc datetime2 NOT NULL, SignalsDetected int NOT NULL,
  IncidentsCreated int NOT NULL, Status nvarchar(24) NOT NULL,
  Summary nvarchar(2000) NOT NULL
 );
 CREATE INDEX IX_SecurityDetectionRuns_CompanyId_StartedAtUtc
 ON dbo.SecurityDetectionRuns(CompanyId, StartedAtUtc);
 CREATE INDEX IX_SecurityDetectionRuns_RuleId ON dbo.SecurityDetectionRuns(RuleId);
END;
