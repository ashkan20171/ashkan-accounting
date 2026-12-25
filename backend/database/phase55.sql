/*
 Phase 55 - Security Operations Center
 Apply after phase54.sql / phase53.sql.
*/
IF OBJECT_ID(N'dbo.SecurityOperationsEvents', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SecurityOperationsEvents (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityOperationsEvents PRIMARY KEY,
  CompanyId uniqueidentifier NULL, UserId uniqueidentifier NULL,
  OccurredAtUtc datetime2 NOT NULL, Category nvarchar(40) NOT NULL,
  EventType nvarchar(80) NOT NULL, Severity nvarchar(16) NOT NULL,
  Outcome nvarchar(24) NOT NULL, RemoteIp nvarchar(64) NULL,
  RequestPath nvarchar(500) NULL, Details nvarchar(2000) NOT NULL
 );
 CREATE INDEX IX_SecurityOperationsEvents_CompanyId_OccurredAtUtc
  ON dbo.SecurityOperationsEvents(CompanyId, OccurredAtUtc);
 CREATE INDEX IX_SecurityOperationsEvents_EventType_OccurredAtUtc
  ON dbo.SecurityOperationsEvents(EventType, OccurredAtUtc);
END;
IF OBJECT_ID(N'dbo.SecurityIncidents', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SecurityIncidents (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityIncidents PRIMARY KEY,
  CompanyId uniqueidentifier NOT NULL, SourceEventId uniqueidentifier NULL,
  Title nvarchar(200) NOT NULL, Severity nvarchar(16) NOT NULL,
  Status nvarchar(24) NOT NULL, AssignedTo nvarchar(160) NULL,
  ResolutionNote nvarchar(2000) NULL, CreatedAtUtc datetime2 NOT NULL,
  UpdatedAtUtc datetime2 NOT NULL, ResolvedAtUtc datetime2 NULL
 );
 CREATE UNIQUE INDEX IX_SecurityIncidents_SourceEventId
  ON dbo.SecurityIncidents(SourceEventId) WHERE SourceEventId IS NOT NULL;
 CREATE INDEX IX_SecurityIncidents_CompanyId_Status_CreatedAtUtc
  ON dbo.SecurityIncidents(CompanyId, Status, CreatedAtUtc);
END;
