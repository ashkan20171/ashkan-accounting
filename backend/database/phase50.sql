/* Phase 50 — Security Monitoring & Risk Intelligence
   Read-only extension: no schema changes. Run after phase49.sql.
   The dashboard derives threshold-based signals from SensitiveOperationApprovals
   and SensitiveOperationAudits. Verify prerequisite objects before rollout. */
IF OBJECT_ID(N'dbo.SensitiveOperationApprovals', N'U') IS NULL
    THROW 50500, 'Missing prerequisite table dbo.SensitiveOperationApprovals. Apply Phase 49 first.', 1;
IF OBJECT_ID(N'dbo.SensitiveOperationAudits', N'U') IS NULL
    THROW 50501, 'Missing prerequisite table dbo.SensitiveOperationAudits. Apply Phase 49 first.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SensitiveOperationAudits_CompanyId_OccurredAtUtc' AND object_id = OBJECT_ID(N'dbo.SensitiveOperationAudits'))
    CREATE INDEX IX_SensitiveOperationAudits_CompanyId_OccurredAtUtc ON dbo.SensitiveOperationAudits(CompanyId, OccurredAtUtc DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SensitiveOperationApprovals_CompanyId_Status_RequestedAtUtc' AND object_id = OBJECT_ID(N'dbo.SensitiveOperationApprovals'))
    CREATE INDEX IX_SensitiveOperationApprovals_CompanyId_Status_RequestedAtUtc ON dbo.SensitiveOperationApprovals(CompanyId, Status, RequestedAtUtc DESC);
