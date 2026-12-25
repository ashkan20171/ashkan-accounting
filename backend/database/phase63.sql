-- Phase 63: Automated incident SLA notifications and escalation policy
IF OBJECT_ID(N'dbo.SecurityIncidentSlaPolicies', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityIncidentSlaPolicies
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityIncidentSlaPolicies PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        WarningLeadHours int NOT NULL,
        EscalateAfterOverdueHours int NOT NULL,
        NotifyCompanyAdmins bit NOT NULL,
        AutoEscalateSeverity bit NOT NULL,
        UpdatedAtUtc datetime2 NOT NULL,
        UpdatedByUserId uniqueidentifier NOT NULL
    );
    CREATE UNIQUE INDEX IX_SecurityIncidentSlaPolicies_CompanyId
        ON dbo.SecurityIncidentSlaPolicies(CompanyId);
END;
