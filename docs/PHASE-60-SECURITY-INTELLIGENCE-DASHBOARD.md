# Phase 60 — Security Intelligence Dashboard

## Delivered
- Added bilingual React `SecurityIntelligenceCenter` dashboard.
- Connected to Phase 59 endpoints:
  - `POST /api/companies/{companyId}/security-compliance/evaluate`
  - `GET /api/companies/{companyId}/security-compliance/history?page=1&pageSize=30`
  - `GET /api/companies/{companyId}/security-compliance/{evaluationId}`
- Displays the latest internal security score, overall status, counts of Pass/Warning/Fail controls, evaluation history, evidence and remediation recommendations.
- Supports manual refresh, new evaluation, selecting historical evaluations, Persian RTL and English LTR.
- Added navigation: `هوشمندی امنیتی` / `Security Intelligence`.

## Notes
- Uses the existing CompanyAdmin-protected Phase 59 API; the UI does not bypass backend authorization.
- API base URL follows the existing frontend convention: `VITE_API_URL` or `https://localhost:7001`.
- Active company ID is read from `ashkan.companyId` or `ashkan.activeCompanyId`; access token from `ashkan.accessToken`.
- The dashboard is a client UI over point-in-time assessments; it does not continuously score or remediate controls.
- The score remains an internal heuristic, not formal certification or legal compliance attestation.

## Verification
Source-level integration checks and ZIP integrity were performed. Frontend build, .NET build, browser tests, API integration tests and live SQL Server validation were not run.
