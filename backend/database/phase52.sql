/*
 Phase 52 — Login Intelligence & Security Events
 Apply after phase51.sql.
 Stores only a SHA-256 fingerprint of normalized email for unknown-account failures.
*/
IF OBJECT_ID('dbo.LoginSecurityEvents', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoginSecurityEvents
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_LoginSecurityEvents PRIMARY KEY,
        UserId uniqueidentifier NULL,
        EmailFingerprint nvarchar(64) NOT NULL,
        CompanyId uniqueidentifier NULL,
        OccurredAtUtc datetime2 NOT NULL,
        Outcome nvarchar(20) NOT NULL,
        Reason nvarchar(80) NOT NULL,
        IpAddress nvarchar(64) NULL,
        UserAgent nvarchar(500) NULL,
        RiskScore int NOT NULL CONSTRAINT DF_LoginSecurityEvents_RiskScore DEFAULT 0,
        IsNewIp bit NOT NULL CONSTRAINT DF_LoginSecurityEvents_IsNewIp DEFAULT 0
    );
    CREATE INDEX IX_LoginSecurityEvents_UserId_OccurredAtUtc
        ON dbo.LoginSecurityEvents(UserId, OccurredAtUtc DESC);
    CREATE INDEX IX_LoginSecurityEvents_EmailFingerprint_OccurredAtUtc
        ON dbo.LoginSecurityEvents(EmailFingerprint, OccurredAtUtc DESC);
    CREATE INDEX IX_LoginSecurityEvents_CompanyId_OccurredAtUtc
        ON dbo.LoginSecurityEvents(CompanyId, OccurredAtUtc DESC);
END;
