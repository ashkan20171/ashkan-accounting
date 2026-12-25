-- Phase 64: distributed SLA worker idempotency hardening
-- SQL Server application locks require no schema change.
-- Enforce one SLA notification per company/user/incident/alert title.
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_InAppNotifications_SecurityIncidentSla_Dedup'
      AND object_id = OBJECT_ID(N'dbo.InAppNotifications')
)
BEGIN
    CREATE UNIQUE INDEX IX_InAppNotifications_SecurityIncidentSla_Dedup
    ON dbo.InAppNotifications(CompanyId, UserId, ResourceType, ResourceId, Title)
    WHERE ResourceType = N'SecurityIncidentSla' AND ResourceId IS NOT NULL;
END;
