-- Phase 44: email reputation allowlist and query indexes.
-- Apply after phase43.sql. EmailSuppressions already exists from Phase 35/39.
IF OBJECT_ID('dbo.EmailSuppressions', 'U') IS NULL
    THROW 51044, 'EmailSuppressions table is missing. Apply prior email migrations first.', 1;
IF OBJECT_ID('dbo.EmailAllowlists', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailAllowlists
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailAllowlists PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        Email nvarchar(254) NOT NULL,
        Note nvarchar(160) NOT NULL CONSTRAINT DF_EmailAllowlists_Note DEFAULT N'',
        CreatedAtUtc datetime2 NOT NULL
    );
    CREATE UNIQUE INDEX IX_EmailAllowlists_CompanyId_Email ON dbo.EmailAllowlists(CompanyId, Email);
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_EmailSuppressions_CompanyId_CreatedAtUtc' AND object_id=OBJECT_ID('dbo.EmailSuppressions'))
    CREATE INDEX IX_EmailSuppressions_CompanyId_CreatedAtUtc ON dbo.EmailSuppressions(CompanyId, CreatedAtUtc DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_EmailDeliveries_Company_Created_Status' AND object_id=OBJECT_ID('dbo.EmailDeliveries'))
    CREATE INDEX IX_EmailDeliveries_Company_Created_Status ON dbo.EmailDeliveries(CompanyId, CreatedAtUtc, Status);
GO
