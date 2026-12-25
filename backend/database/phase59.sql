-- Phase 59: Security intelligence and internal compliance assessment
-- Run after Phase 58 scripts. Review against the target database before production execution.
IF OBJECT_ID(N'dbo.SecurityComplianceEvaluations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityComplianceEvaluations
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityComplianceEvaluations PRIMARY KEY,
        CompanyId uniqueidentifier NOT NULL,
        EvaluatedAtUtc datetime2 NOT NULL,
        Score int NOT NULL,
        OverallStatus nvarchar(16) NOT NULL,
        Summary nvarchar(2000) NOT NULL,
        EvaluatedByUserId uniqueidentifier NOT NULL
    );
    CREATE INDEX IX_SecurityComplianceEvaluations_CompanyId_EvaluatedAtUtc
        ON dbo.SecurityComplianceEvaluations(CompanyId, EvaluatedAtUtc);
END;

IF OBJECT_ID(N'dbo.SecurityComplianceCheckResults', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityComplianceCheckResults
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_SecurityComplianceCheckResults PRIMARY KEY,
        EvaluationId uniqueidentifier NOT NULL,
        CompanyId uniqueidentifier NOT NULL,
        CheckCode nvarchar(60) NOT NULL,
        Title nvarchar(180) NOT NULL,
        Status nvarchar(16) NOT NULL,
        Evidence nvarchar(1000) NOT NULL,
        Recommendation nvarchar(1000) NOT NULL
    );
    CREATE INDEX IX_SecurityComplianceCheckResults_CompanyId_EvaluationId
        ON dbo.SecurityComplianceCheckResults(CompanyId, EvaluationId);
    CREATE INDEX IX_SecurityComplianceCheckResults_EvaluationId
        ON dbo.SecurityComplianceCheckResults(EvaluationId);
END;
