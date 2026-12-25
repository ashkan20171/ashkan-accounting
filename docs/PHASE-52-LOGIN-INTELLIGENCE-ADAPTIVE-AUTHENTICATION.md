# Phase 52 — Login Intelligence & Adaptive Authentication

## Delivered
- Captures failed password attempts, locked-account attempts, failed authenticator codes, and successful sign-ins.
- Stores a SHA-256 fingerprint of normalized email instead of plaintext email for login event correlation.
- Records timestamp, IP address, bounded user-agent snapshot, outcome, reason, risk score and new-IP flag.
- Rule-based risk heuristic considers recent failures, invalid MFA and a successful sign-in from an IP different from the last successful IP.
- Authenticated user can inspect their own overview and paginated/filterable login history.
- Bilingual responsive dashboard with 7/30/90 day filters and event outcome filtering.
- Stimulsoft starter reports: `LoginSecurityEventRegister.mrt`, `LoginRiskSummary.mrt`.

## API
- `GET /api/account/login-intelligence/overview?days=30`
- `GET /api/account/login-intelligence/events?page=1&pageSize=25&days=30&outcome=Failed|Succeeded`

## Database
Run `backend/database/phase52.sql` after `phase51.sql`. It creates `LoginSecurityEvents` and indexes.

## Risk model
- Failed attempts in the preceding 15 minutes contribute 15 points each.
- Invalid MFA contributes 30 points.
- A successful login from a new IP compared with the most recent successful IP contributes 35 points.
- Score is capped at 100. This is a deterministic heuristic, not machine learning or proof of account compromise.

## Security and privacy limitations
- Unknown-account attempts are stored with an email fingerprint and no user ID; they are not visible in an individual user's dashboard.
- IP geolocation, country restrictions, geo-velocity, device fingerprinting, adaptive MFA challenges, and automated account blocking are not implemented.
- Reverse proxy deployments must configure trusted forwarded headers before relying on IP addresses.
- Event retention policy and cleanup are not included in this phase; define a retention schedule before production.
- User-agent and IP are potentially personal data. Apply access controls and an appropriate retention period.
- Reports are starter MRT templates; bind data and finalize layout in Stimulsoft Designer.

## Validation
Static route/entity/source checks, MRT XML parsing, and ZIP integrity validation performed. Runtime .NET build, SQL Server execution, frontend build and end-to-end authentication tests were not run.
