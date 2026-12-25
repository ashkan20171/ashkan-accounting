-- Phase 45: explicit email consent ledger and append-only audit.
-- Apply after phase44.sql.
IF OBJECT_ID('dbo.EmailAllowlists','U') IS NULL
    THROW 51045, 'EmailAllowlists missing. Apply Phase 44 first.', 1;
IF OBJECT_ID('dbo.EmailConsents','U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailConsents(
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailConsents PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        Email nvarchar(254) NOT NULL,
        Purpose nvarchar(40) NOT NULL,
        Status int NOT NULL,
        Source nvarchar(80) NOT NULL,
        ConsentVersion nvarchar(80) NOT NULL,
        EvidenceReference nvarchar(1000) NULL,
        RecordedAtUtc datetime2 NOT NULL,
        WithdrawnAtUtc datetime2 NULL
    );
    CREATE UNIQUE INDEX IX_EmailConsents_Company_Email_Purpose ON dbo.EmailConsents(CompanyId,Email,Purpose);
END;
IF OBJECT_ID('dbo.EmailConsentAudits','U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailConsentAudits(
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailConsentAudits PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        ConsentId uniqueidentifier NOT NULL,
        Email nvarchar(254) NOT NULL,
        Purpose nvarchar(40) NOT NULL,
        Action nvarchar(20) NOT NULL,
        Source nvarchar(80) NOT NULL,
        ConsentVersion nvarchar(80) NOT NULL,
        EvidenceReference nvarchar(1000) NULL,
        OccurredAtUtc datetime2 NOT NULL
    );
    CREATE INDEX IX_EmailConsentAudits_Company_Email_Occurred ON dbo.EmailConsentAudits(CompanyId,Email,OccurredAtUtc);
END;
GO
