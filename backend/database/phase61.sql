-- Phase 61: Enterprise risk policy and incident response action history
IF OBJECT_ID(N'dbo.SecurityRiskPolicies', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityRiskPolicies
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityRiskPolicies PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        FailedLoginWarningThreshold int NOT NULL,
        FailedLoginCriticalThreshold int NOT NULL,
        OpenIncidentWarningThreshold int NOT NULL,
        CriticalIncidentEscalationThreshold int NOT NULL,
        HighRiskLoginThreshold int NOT NULL,
        CreateIncidentForCriticalSignals bit NOT NULL,
        UpdatedAtUtc datetime2 NOT NULL,
        UpdatedByUserId uniqueidentifier NOT NULL
    );
    CREATE UNIQUE INDEX IX_SecurityRiskPolicies_CompanyId ON dbo.SecurityRiskPolicies(CompanyId);
END;
IF OBJECT_ID(N'dbo.SecurityResponseActions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityResponseActions
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityResponseActions PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        IncidentId uniqueidentifier NOT NULL,
        PerformedByUserId uniqueidentifier NOT NULL,
        ActionType nvarchar(40) NOT NULL,
        Notes nvarchar(1200) NOT NULL,
        PerformedAtUtc datetime2 NOT NULL
    );
    CREATE INDEX IX_SecurityResponseActions_CompanyId_IncidentId_PerformedAtUtc
        ON dbo.SecurityResponseActions(CompanyId, IncidentId, PerformedAtUtc);
END;
