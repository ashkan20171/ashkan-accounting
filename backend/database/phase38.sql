-- Ashkan Accounting Phase 38
-- Apply after Phase 37. The unique minute/slot index coordinates all API instances.
IF OBJECT_ID(N'dbo.EmailRateLimitSlots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailRateLimitSlots (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailRateLimitSlots PRIMARY KEY,
        WindowStartUtc datetime2 NOT NULL,
        SlotNumber int NOT NULL,
        OutboxMessageId uniqueidentifier NOT NULL,
        ReservedAtUtc datetime2 NOT NULL
    );
    CREATE UNIQUE INDEX IX_EmailRateLimitSlots_WindowStartUtc_SlotNumber
        ON dbo.EmailRateLimitSlots(WindowStartUtc, SlotNumber);
    CREATE INDEX IX_EmailRateLimitSlots_OutboxMessageId
        ON dbo.EmailRateLimitSlots(OutboxMessageId);
END;
