# Phase 51 — Enterprise Identity & Access Security

## Delivered
- Authenticator-app TOTP MFA enrollment, verification, enable/disable, and login challenge.
- Session inventory for the signed-in user, including device/user-agent, IP, creation, last-use and expiry metadata.
- Per-session revocation and revoke-all sessions.
- Existing ASP.NET Core Identity password lockout policy remains active (5 failed attempts, 15-minute lockout).
- Session metadata is captured when refresh tokens are issued.
- Bilingual Persian/English responsive Identity & Access Security screen.
- Stimulsoft starter reports: `IdentitySessionRegister.mrt`, `IdentitySecurityActivity.mrt`.

## API
- `GET /api/account/sessions`
- `DELETE /api/account/sessions/{sessionId}`
- `DELETE /api/account/sessions`
- `GET /api/auth/mfa/status`
- `POST /api/auth/mfa/setup`
- `POST /api/auth/mfa/enable` with `{ "code": "123456" }`
- `POST /api/auth/mfa/disable` with `{ "code": "123456" }`
- Login accepts optional `twoFactorCode`; when MFA is enabled, login returns `requiresTwoFactor` until a valid authenticator code is supplied.

## Database
Run `backend/database/phase51.sql` after `phase50.sql`. It adds metadata columns and an index to `RefreshTokens`; Identity MFA state is stored in the existing ASP.NET Core Identity user columns.

## Security notes and limitations
- TOTP uses ASP.NET Core Identity's authenticator token provider. Users must enroll a compatible authenticator app and safely retain recovery access; recovery codes and administrator-assisted recovery are not included in this phase.
- Session revocation invalidates the refresh token. Already-issued access JWTs remain valid until their short expiry (normally 15 minutes); immediate JWT revocation is not implemented.
- Device name is a bounded user-agent snapshot, not a trusted hardware identity. IP values may be affected by reverse proxies; configure forwarded headers only behind trusted proxies.
- MFA setup key is shown to the authenticated user and must be treated as a secret. The setup endpoint should be served only over HTTPS.
- Existing lockout policy is retained; no adaptive risk scoring, geo-velocity, passkeys, SSO, or login-event analytics are included.
- Reports are starter MRT templates and require data-source binding and final layout in Stimulsoft Designer.

## Validation
Static source inspection and MRT XML parsing performed. Runtime .NET build, SQL Server migration execution, frontend build and end-to-end MFA/session tests were not performed in this environment.
