-- Ashkan Accounting Phase 34
-- Review database/schema and take a backup before applying.
IF OBJECT_ID(N'dbo.ManagedEmailTemplates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ManagedEmailTemplates (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_ManagedEmailTemplates PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        [Key] nvarchar(100) NOT NULL,
        Name nvarchar(160) NOT NULL,
        Language nvarchar(5) NOT NULL,
        SubjectTemplate nvarchar(250) NOT NULL,
        BodyTemplate nvarchar(max) NOT NULL,
        IsEnabled bit NOT NULL,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NOT NULL
    );
    CREATE UNIQUE INDEX IX_ManagedEmailTemplates_CompanyId_Key_Language
        ON dbo.ManagedEmailTemplates(CompanyId, [Key], Language);
END;

IF OBJECT_ID(N'dbo.EmailSuppressions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailSuppressions (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailSuppressions PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        Email nvarchar(254) NOT NULL,
        Reason nvarchar(40) NOT NULL,
        CreatedAtUtc datetime2 NOT NULL
    );
    CREATE UNIQUE INDEX IX_EmailSuppressions_CompanyId_Email
        ON dbo.EmailSuppressions(CompanyId, Email);
END;
