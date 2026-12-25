/*
 Phase 58 — SOC dashboard and controlled response
 No new schema objects. Run after Phase 55–57 migrations to verify prerequisites.
*/
IF OBJECT_ID(N'dbo.SecurityOperationsEvents', N'U') IS NULL
 THROW 58001, 'SecurityOperationsEvents missing; apply phase55.sql.', 1;
IF OBJECT_ID(N'dbo.SecurityIncidents', N'U') IS NULL
 THROW 58002, 'SecurityIncidents missing; apply phase55.sql.', 1;
IF OBJECT_ID(N'dbo.SecurityDetectionRules', N'U') IS NULL
 THROW 58003, 'SecurityDetectionRules missing; apply phase56.sql.', 1;
IF OBJECT_ID(N'dbo.SecurityDetectionRuns', N'U') IS NULL
 THROW 58004, 'SecurityDetectionRuns missing; apply phase56.sql.', 1;
IF OBJECT_ID(N'dbo.RefreshTokens', N'U') IS NULL
 THROW 58005, 'RefreshTokens missing; apply identity/session migrations.', 1;
SELECT
 (SELECT COUNT(*) FROM dbo.SecurityIncidents WHERE Status <> N'Resolved') AS ActiveIncidents,
 (SELECT COUNT(*) FROM dbo.SecurityDetectionRules WHERE IsEnabled = 1) AS EnabledDetectionRules,
 (SELECT COUNT(*) FROM dbo.RefreshTokens WHERE RevokedAtUtc IS NULL AND ExpiresAtUtc > SYSUTCDATETIME()) AS ActiveRefreshSessions;
