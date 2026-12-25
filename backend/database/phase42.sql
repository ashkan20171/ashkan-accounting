-- Phase 42: email analytics query indexes.
-- Apply after phase41.sql.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EmailDeliveries_Company_Created_Status' AND object_id = OBJECT_ID('dbo.EmailDeliveries'))
    CREATE INDEX IX_EmailDeliveries_Company_Created_Status
    ON dbo.EmailDeliveries (CompanyId, CreatedAtUtc, Status) INCLUDE (Provider);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EmailProviderEvents_Company_Received_Type' AND object_id = OBJECT_ID('dbo.EmailProviderEvents'))
    CREATE INDEX IX_EmailProviderEvents_Company_Received_Type
    ON dbo.EmailProviderEvents (CompanyId, ReceivedAtUtc, EventType);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EmailCampaignRecipients_Company_Queued_Status' AND object_id = OBJECT_ID('dbo.EmailCampaignRecipients'))
    CREATE INDEX IX_EmailCampaignRecipients_Company_Queued_Status
    ON dbo.EmailCampaignRecipients (CompanyId, QueuedAtUtc, Status) INCLUDE (CampaignId);
GO
