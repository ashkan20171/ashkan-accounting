/*
 Phase 53 — Zero Trust & Access Governance
 Apply after phase52.sql.
*/
IF OBJECT_ID('dbo.TrustedDevices', 'U') IS NULL
BEGIN
 CREATE TABLE dbo.TrustedDevices
 (
   Id uniqueidentifier NOT NULL CONSTRAINT PK_TrustedDevices PRIMARY KEY,
   UserId uniqueidentifier NOT NULL,
   DeviceKeyHash nvarchar(64) NOT NULL,
   DeviceName nvarchar(120) NOT NULL,
   LastIpAddress nvarchar(64) NULL,
   CreatedAtUtc datetime2 NOT NULL,
   LastSeenAtUtc datetime2 NOT NULL,
   ExpiresAtUtc datetime2 NULL,
   RevokedAtUtc datetime2 NULL,
   CONSTRAINT FK_TrustedDevices_AspNetUsers FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
 );
 CREATE UNIQUE INDEX IX_TrustedDevices_UserId_DeviceKeyHash ON dbo.TrustedDevices(UserId, DeviceKeyHash);
 CREATE INDEX IX_TrustedDevices_UserId_RevokedAtUtc_ExpiresAtUtc ON dbo.TrustedDevices(UserId, RevokedAtUtc, ExpiresAtUtc);
END;

IF OBJECT_ID('dbo.CompanyAccessPolicies', 'U') IS NULL
BEGIN
 CREATE TABLE dbo.CompanyAccessPolicies
 (
   Id uniqueidentifier NOT NULL CONSTRAINT PK_CompanyAccessPolicies PRIMARY KEY,
   CompanyId uniqueidentifier NOT NULL,
   RequireMfaForAdmins bit NOT NULL,
   RequireStepUpForSensitiveOperations bit NOT NULL,
   SessionIdleMinutes int NOT NULL,
   MaximumSessionHours int NOT NULL,
   AllowedIpRangesJson nvarchar(4000) NOT NULL,
   UpdatedAtUtc datetime2 NOT NULL,
   UpdatedByUserId uniqueidentifier NULL,
   CONSTRAINT FK_CompanyAccessPolicies_Companies FOREIGN KEY(CompanyId) REFERENCES dbo.Companies(Id) ON DELETE CASCADE,
   CONSTRAINT CK_CompanyAccessPolicies_SessionIdle CHECK(SessionIdleMinutes BETWEEN 5 AND 1440),
   CONSTRAINT CK_CompanyAccessPolicies_MaxSession CHECK(MaximumSessionHours BETWEEN 1 AND 72)
 );
 CREATE UNIQUE INDEX IX_CompanyAccessPolicies_CompanyId ON dbo.CompanyAccessPolicies(CompanyId);
END;

IF OBJECT_ID('dbo.StepUpGrants', 'U') IS NULL
BEGIN
 CREATE TABLE dbo.StepUpGrants
 (
   Id uniqueidentifier NOT NULL CONSTRAINT PK_StepUpGrants PRIMARY KEY,
   UserId uniqueidentifier NOT NULL,
   TokenHash nvarchar(64) NOT NULL,
   Purpose nvarchar(100) NOT NULL,
   CreatedAtUtc datetime2 NOT NULL,
   ExpiresAtUtc datetime2 NOT NULL,
   ConsumedAtUtc datetime2 NULL,
   CONSTRAINT FK_StepUpGrants_AspNetUsers FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
 );
 CREATE UNIQUE INDEX IX_StepUpGrants_TokenHash ON dbo.StepUpGrants(TokenHash);
 CREATE INDEX IX_StepUpGrants_UserId_ExpiresAtUtc_ConsumedAtUtc ON dbo.StepUpGrants(UserId, ExpiresAtUtc, ConsumedAtUtc);
END;
