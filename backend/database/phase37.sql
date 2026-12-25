-- Ashkan Accounting Phase 37
-- Apply after Phase 36; take a backup and validate in a staging database first.
IF COL_LENGTH('dbo.EmailCampaigns', 'LeaseOwner') IS NULL
    ALTER TABLE dbo.EmailCampaigns ADD LeaseOwner nvarchar(120) NULL;
IF COL_LENGTH('dbo.EmailCampaigns', 'LeaseExpiresAtUtc') IS NULL
    ALTER TABLE dbo.EmailCampaigns ADD LeaseExpiresAtUtc datetime2 NULL;
IF COL_LENGTH('dbo.EmailCampaigns', 'DispatchAttemptCount') IS NULL
    ALTER TABLE dbo.EmailCampaigns ADD DispatchAttemptCount int NOT NULL CONSTRAINT DF_EmailCampaigns_DispatchAttemptCount DEFAULT 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EmailCampaigns_Status_LeaseExpiresAtUtc' AND object_id = OBJECT_ID('dbo.EmailCampaigns'))
    CREATE INDEX IX_EmailCampaigns_Status_LeaseExpiresAtUtc ON dbo.EmailCampaigns(Status, LeaseExpiresAtUtc);

IF OBJECT_ID(N'dbo.EmailCampaignRecipients', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailCampaignRecipients (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailCampaignRecipients PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        CampaignId uniqueidentifier NOT NULL,
        UserId uniqueidentifier NOT NULL,
        OutboxMessageId uniqueidentifier NOT NULL,
        Email nvarchar(254) NOT NULL,
        Status nvarchar(24) NOT NULL,
        AttemptCount int NOT NULL,
        QueuedAtUtc datetime2 NOT NULL,
        CompletedAtUtc datetime2 NULL,
        LastError nvarchar(1000) NULL,
        CONSTRAINT FK_EmailCampaignRecipients_EmailCampaigns FOREIGN KEY (CampaignId)
            REFERENCES dbo.EmailCampaigns(Id)
    );
    CREATE UNIQUE INDEX IX_EmailCampaignRecipients_CampaignId_UserId
        ON dbo.EmailCampaignRecipients(CampaignId, UserId);
    CREATE UNIQUE INDEX IX_EmailCampaignRecipients_OutboxMessageId
        ON dbo.EmailCampaignRecipients(OutboxMessageId);
    CREATE INDEX IX_EmailCampaignRecipients_CompanyId_Status_QueuedAtUtc
        ON dbo.EmailCampaignRecipients(CompanyId, Status, QueuedAtUtc);
END;
