-- Phase 48: no schema changes. Privacy center aggregates Phase 45–47 records.
-- Ensure migrations/scripts phase45.sql, phase46.sql and phase47.sql have been applied.
IF OBJECT_ID('dbo.EmailConsents','U') IS NULL OR
   OBJECT_ID('dbo.EmailPrivacyRequests','U') IS NULL OR
   OBJECT_ID('dbo.DataRetentionPolicies','U') IS NULL OR
   OBJECT_ID('dbo.DataRetentionExecutions','U') IS NULL
    THROW 51048, 'Apply Phase 45, 46 and 47 database scripts before using the Privacy Center.', 1;
PRINT 'Phase 48 prerequisites verified. No schema changes required.';
GO
