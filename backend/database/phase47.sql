-- Phase 47: email delivery retention policies and execution audit.
IF OBJECT_ID('dbo.DataRetentionPolicies','U') IS NULL
BEGIN
 CREATE TABLE dbo.DataRetentionPolicies(
  Id uniqueidentifier NOT NULL CONSTRAINT PK_DataRetentionPolicies PRIMARY KEY,
  CompanyId uniqueidentifier NOT NULL,
  DataCategory nvarchar(60) NOT NULL,
  RetentionDays int NOT NULL,
  AnonymizeAfterRetention bit NOT NULL,
  IsEnabled bit NOT NULL,
  UpdatedAtUtc datetime2 NOT NULL,
  UpdatedByUserId uniqueidentifier NOT NULL
 );
 CREATE UNIQUE INDEX IX_DataRetentionPolicies_Company_Category ON dbo.DataRetentionPolicies(CompanyId,DataCategory);
END;
IF OBJECT_ID('dbo.DataRetentionExecutions','U') IS NULL
BEGIN
 CREATE TABLE dbo.DataRetentionExecutions(
  Id uniqueidentifier NOT NULL CONSTRAINT PK_DataRetentionExecutions PRIMARY KEY,
  CompanyId uniqueidentifier NOT NULL,
  DataCategory nvarchar(60) NOT NULL,
  CutoffUtc datetime2 NOT NULL,
  RecordsAnonymized int NOT NULL,
  ExecutedAtUtc datetime2 NOT NULL,
  ExecutedByUserId uniqueidentifier NOT NULL,
  Operation nvarchar(80) NOT NULL
 );
 CREATE INDEX IX_DataRetentionExecutions_Company_Executed ON dbo.DataRetentionExecutions(CompanyId,ExecutedAtUtc);
END;
GO
