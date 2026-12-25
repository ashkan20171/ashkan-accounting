-- Ashkan Accounting Phase 36 — email campaigns
-- Backup database before applying. This script is idempotent.
IF OBJECT_ID(N'dbo.EmailCampaigns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailCampaigns (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailCampaigns PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        Name nvarchar(160) NOT NULL,
        Language nvarchar(5) NOT NULL,
        Subject nvarchar(160) NOT NULL,
        Message nvarchar(4000) NOT NULL,
        TemplateKey nvarchar(100) NULL,
        ScheduledAtUtc datetime2 NOT NULL,
        QueuedAtUtc datetime2 NULL,
        Status int NOT NULL,
        RecipientCount int NOT NULL,
        SuppressedCount int NOT NULL,
        LastError nvarchar(1000) NULL,
        CreatedByUserId uniqueidentifier NOT NULL,
        CreatedAtUtc datetime2 NOT NULL
    );
    CREATE INDEX IX_EmailCampaigns_CompanyId_Status_ScheduledAtUtc
        ON dbo.EmailCampaigns(CompanyId, Status, ScheduledAtUtc);
END;
