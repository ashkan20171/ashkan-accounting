# Phase 44 — Enterprise Email Reputation & Suppression Management

## Delivered
- CompanyAdmin-only reputation overview with 7/30/90-day window.
- Internal heuristic reputation score (0–100), status band and threshold alerts for hard-bounce and complaint rates.
- Company-scoped suppression list with search, pagination and manual suppression creation/removal.
- Provider-generated HardBounce and Complaint suppressions cannot be removed through the manual API.
- Company-scoped allowlist with add/remove, unique address constraint and note.
- Suppressed addresses cannot be added to allowlist until the suppression is resolved.
- Responsive React interface in Persian RTL and English LTR, integrated into main navigation.
- SQL migration `backend/database/phase44.sql`.

## API
- `GET /api/companies/{companyId}/email-management/reputation?days=30`
- `GET /api/companies/{companyId}/email-management/suppressions?search=&page=1&pageSize=50`
- `POST /api/companies/{companyId}/email-management/suppressions`
- `DELETE /api/companies/{companyId}/email-management/suppressions/{id}`
- `GET /api/companies/{companyId}/email-management/allowlist`
- `POST /api/companies/{companyId}/email-management/allowlist`
- `DELETE /api/companies/{companyId}/email-management/allowlist/{id}`

## Important semantics
- The reputation score is an internal heuristic based on delivery outcome rates. It is not a provider-issued domain/IP reputation score.
- Allowlist is an administrative reference list only in this phase; it does not override suppression checks or bypass provider policy.
- Provider hard-bounce and complaint suppression is intentionally protected from manual deletion. A verified remediation/recovery workflow is future work.
- Reputation alert thresholds are currently fixed in code: complaint warning 0.10%, critical 0.30%; hard-bounce warning 1%, critical 2%.
- API operations require CompanyAdmin membership.

## Apply
Run `backend/database/phase44.sql` after Phase 43 SQL scripts. It creates EmailAllowlists and indexes EmailSuppressions/EmailDeliveries.

## Validation
Static source checks and ZIP integrity checks only. .NET build, SQL execution, frontend npm build, browser tests and live provider tests were not run.
