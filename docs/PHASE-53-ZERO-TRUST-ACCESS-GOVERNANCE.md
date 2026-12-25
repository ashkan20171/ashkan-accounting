# Phase 53 — Zero Trust & Access Governance

## Delivered
- Company-scoped access policy configuration: administrator MFA requirement flag, step-up requirement flag, session idle/max-age limits, and allowed IPv4/IPv6 CIDR ranges.
- Trusted browser registration using a random secret stored only as a SHA-256 hash in SQL Server and an HttpOnly, Secure, SameSite=Strict cookie. Trusted-device records can be listed and revoked by their owner.
- Step-up re-authentication endpoint validates the current password and, when MFA is enabled, an authenticator code. It issues a random, purpose-bound, five-minute one-time grant. Grants are stored hashed and can be consumed once.
- Bilingual responsive Access Governance UI.
- Stimulsoft starter reports: `ZeroTrustAccessPolicy.mrt`, `TrustedDeviceRegister.mrt`, `StepUpVerificationAudit.mrt`.

## API
- `GET /api/companies/{companyId}/access-governance/policy`
- `PUT /api/companies/{companyId}/access-governance/policy`
- `GET /api/companies/{companyId}/access-governance/devices`
- `POST /api/companies/{companyId}/access-governance/devices`
- `GET /api/companies/{companyId}/access-governance/devices/current`
- `DELETE /api/companies/{companyId}/access-governance/devices/{deviceId}`
- `POST /api/companies/{companyId}/access-governance/step-up/verify`
- `POST /api/companies/{companyId}/access-governance/step-up/consume`

## Database
Run `backend/database/phase53.sql` after `phase52.sql`.

## Important enforcement boundaries
- This phase establishes policy storage and management APIs. Allowed IP CIDRs, idle timeout, maximum session age, and RequireMfaForAdmins are **not yet globally enforced** by authentication middleware.
- Trusted device enrollment is recorded and can be revoked, but login does not yet bypass or strengthen MFA based on the trust record.
- Step-up grants are issued and consumable, but existing payment, journal, payroll, privacy and other sensitive commands are not yet wired to demand and consume a grant. Do not treat the feature toggle as active protection until that integration is completed.
- The step-up consume endpoint is a demonstration/primitive for downstream integration; use atomic conditional updates and bind it to a specific operation in the next phase to prevent races and replay.
- CIDR validation checks address and prefix syntax, not whether the range is appropriate for the company's network.
- Device cookies require HTTPS. Deploy behind correctly configured trusted reverse proxies before relying on IP addresses.
- Reports are starter MRT templates; bind data and finalize in Stimulsoft Designer.

## Validation
Static route/entity/UI checks, SQL script presence, MRT XML parsing and ZIP integrity validation performed. Runtime .NET build, SQL Server execution, frontend build and end-to-end security tests were not performed.
