-- Ashkan Accounting Phase 39
-- Apply after Phase 38. Use staging and a database backup first.
IF OBJECT_ID(N'dbo.EmailProviderEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailProviderEvents (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailProviderEvents PRIMARY KEY,
        ProviderEventId nvarchar(160) NOT NULL,
        EventType nvarchar(40) NOT NULL,
        OutboxMessageId uniqueidentifier NOT NULL,
        CompanyId uniqueidentifier NOT NULL,
        Recipient nvarchar(254) NOT NULL,
        ProviderOccurredAtUtc datetime2 NOT NULL,
        ReceivedAtUtc datetime2 NOT NULL,
        Detail nvarchar(1000) NULL
    );
    CREATE UNIQUE INDEX IX_EmailProviderEvents_ProviderEventId
        ON dbo.EmailProviderEvents(ProviderEventId);
    CREATE INDEX IX_EmailProviderEvents_CompanyId_ReceivedAtUtc
        ON dbo.EmailProviderEvents(CompanyId, ReceivedAtUtc);
END;
