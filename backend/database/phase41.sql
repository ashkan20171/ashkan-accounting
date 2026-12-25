-- Phase 41: SendGrid native signed event webhook.
-- No schema change is required: EmailDelivery.Status is stored as an integer and
-- EmailProviderEvents.EventType is a bounded string. SoftBounced uses enum value 7.
-- Apply after phase40.sql. This file is retained as an explicit phase marker.
IF OBJECT_ID('dbo.EmailProviderEvents', 'U') IS NULL
    THROW 51041, 'EmailProviderEvents is missing. Apply Phase 39 migration first.', 1;
GO
