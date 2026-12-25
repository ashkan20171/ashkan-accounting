/*
 Phase 54 - Security Enforcement
 No schema changes. Run after phase53.sql to verify required policy/grant tables.
*/
IF OBJECT_ID(N'dbo.CompanyAccessPolicies', N'U') IS NULL
    THROW 54001, 'CompanyAccessPolicies is missing. Apply phase53.sql first.', 1;
IF OBJECT_ID(N'dbo.StepUpGrants', N'U') IS NULL
    THROW 54002, 'StepUpGrants is missing. Apply phase53.sql first.', 1;

SELECT
    (SELECT COUNT(*) FROM dbo.CompanyAccessPolicies) AS ConfiguredCompanyPolicies,
    (SELECT COUNT(*) FROM dbo.StepUpGrants WHERE ConsumedAtUtc IS NULL AND ExpiresAtUtc > SYSUTCDATETIME()) AS ActiveStepUpGrants;
