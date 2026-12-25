-- Phase 40: provider transport metadata on email deliveries.
-- Run after phase39.sql.
IF COL_LENGTH('dbo.EmailDeliveries', 'Provider') IS NULL
    ALTER TABLE dbo.EmailDeliveries ADD Provider nvarchar(40) NULL;
IF COL_LENGTH('dbo.EmailDeliveries', 'ProviderMessageId') IS NULL
    ALTER TABLE dbo.EmailDeliveries ADD ProviderMessageId nvarchar(200) NULL;
GO
