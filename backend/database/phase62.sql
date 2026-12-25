-- Phase 62: Incident management SLA and activity timeline
IF COL_LENGTH(N'dbo.SecurityIncidents', N'DueAtUtc') IS NULL
    ALTER TABLE dbo.SecurityIncidents ADD DueAtUtc datetime2 NULL;
IF COL_LENGTH(N'dbo.SecurityIncidents', N'FirstResponseAtUtc') IS NULL
    ALTER TABLE dbo.SecurityIncidents ADD FirstResponseAtUtc datetime2 NULL;
IF OBJECT_ID(N'dbo.SecurityIncidentActivities', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityIncidentActivities
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityIncidentActivities PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        IncidentId uniqueidentifier NOT NULL,
        ActorUserId uniqueidentifier NOT NULL,
        ActivityType nvarchar(30) NOT NULL,
        Content nvarchar(4000) NOT NULL,
        CreatedAtUtc datetime2 NOT NULL
    );
    CREATE INDEX IX_SecurityIncidentActivities_CompanyId_IncidentId_CreatedAtUtc
        ON dbo.SecurityIncidentActivities(CompanyId, IncidentId, CreatedAtUtc);
END;
