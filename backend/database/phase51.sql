/*
  Phase 51 - Identity & Access Security
  Apply after phase50.sql. Existing RefreshTokens table is extended with session metadata.
*/
IF COL_LENGTH('dbo.RefreshTokens', 'LastUsedAtUtc') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD LastUsedAtUtc datetime2 NULL;
IF COL_LENGTH('dbo.RefreshTokens', 'IpAddress') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD IpAddress nvarchar(64) NULL;
IF COL_LENGTH('dbo.RefreshTokens', 'UserAgent') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD UserAgent nvarchar(500) NULL;
IF COL_LENGTH('dbo.RefreshTokens', 'DeviceName') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD DeviceName nvarchar(120) NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RefreshTokens_UserId_RevokedAtUtc_ExpiresAtUtc')
    CREATE INDEX IX_RefreshTokens_UserId_RevokedAtUtc_ExpiresAtUtc
    ON dbo.RefreshTokens(UserId, RevokedAtUtc, ExpiresAtUtc);
