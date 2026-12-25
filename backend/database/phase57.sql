/*
 Phase 57 — Automated SOC Operations
 No new schema objects. Requires Phase 55 and Phase 56 tables plus existing InAppNotifications.
 This script verifies prerequisites.
*/
IF OBJECT_ID(N'dbo.SecurityDetectionRules', N'U') IS NULL
 THROW 57001, 'SecurityDetectionRules missing; apply phase56.sql.', 1;
IF OBJECT_ID(N'dbo.SecurityDetectionRuns', N'U') IS NULL
 THROW 57002, 'SecurityDetectionRuns missing; apply phase56.sql.', 1;
IF OBJECT_ID(N'dbo.SecurityIncidents', N'U') IS NULL
 THROW 57003, 'SecurityIncidents missing; apply phase55.sql.', 1;
IF OBJECT_ID(N'dbo.InAppNotifications', N'U') IS NULL
 THROW 57004, 'InAppNotifications missing; apply notification schema migrations.', 1;
SELECT
 (SELECT COUNT(*) FROM dbo.SecurityDetectionRules WHERE IsEnabled = 1) AS EnabledDetectionRules,
 (SELECT COUNT(*) FROM dbo.SecurityIncidents WHERE Status <> N'Resolved') AS ActiveSecurityIncidents,
 (SELECT COUNT(*) FROM dbo.InAppNotifications WHERE Category = N'security' AND ReadAtUtc IS NULL) AS UnreadSecurityNotifications;
