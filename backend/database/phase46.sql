-- Phase 46: company-scoped data subject privacy request workflow.
IF OBJECT_ID('dbo.EmailPrivacyRequests','U') IS NULL
BEGIN
 CREATE TABLE dbo.EmailPrivacyRequests(
  Id uniqueidentifier NOT NULL CONSTRAINT PK_EmailPrivacyRequests PRIMARY KEY,
  CompanyId uniqueidentifier NOT NULL,
  RequesterUserId uniqueidentifier NOT NULL,
  RequesterEmail nvarchar(254) NOT NULL,
  RequestType int NOT NULL,
  Status int NOT NULL,
  Details nvarchar(2000) NOT NULL,
  ResolutionNote nvarchar(2000) NULL,
  SubmittedAtUtc datetime2 NOT NULL,
  ResolvedAtUtc datetime2 NULL,
  ResolvedByUserId uniqueidentifier NULL
 );
 CREATE INDEX IX_EmailPrivacyRequests_Company_Requester_Submitted
  ON dbo.EmailPrivacyRequests(CompanyId,RequesterUserId,SubmittedAtUtc);
 CREATE INDEX IX_EmailPrivacyRequests_Company_Status_Submitted
  ON dbo.EmailPrivacyRequests(CompanyId,Status,SubmittedAtUtc);
END;
GO
