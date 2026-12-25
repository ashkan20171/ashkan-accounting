# Phase 59 — Security Intelligence & Internal Compliance Assessment

## Delivered
- CompanyAdmin-only compliance evaluation API.
- Eight deterministic controls covering administrator MFA policy, IP allowlist configuration, session policy, detection rules, detection freshness, unresolved incidents, failed-login activity, and administrator membership inventory.
- Persisted evaluation snapshots and per-control evidence/recommendations.
- Paginated evaluation history and evaluation detail endpoints.
- SQL Server script: `backend/database/phase59.sql`.
- Stimulsoft starter templates: `SecurityComplianceAssessment.mrt`, `SecurityControlEvidenceRegister.mrt`, and `SecurityPostureHistory.mrt`.

## API
- `POST /api/companies/{companyId}/security-compliance/evaluate`
- `GET /api/companies/{companyId}/security-compliance/history?page=1&pageSize=20`
- `GET /api/companies/{companyId}/security-compliance/{evaluationId}`

All endpoints require an authenticated CompanyAdmin.

## Scoring
Each Pass control contributes 100 points, Warning contributes 50, and Fail contributes 0. The score is the rounded average across eight checks. Overall status is Fail if any control fails; otherwise Warning if any control warns; otherwise Pass.

## Important boundaries
- This is a deterministic internal readiness score, not AI, a legal opinion, certification, or proof of compliance with ISO 27001, GDPR, or another standard.
- Some checks evaluate policy configuration and operational signals, not enforcement. In particular, the Phase 53 MFA-admin setting remains a stored policy unless separately enforced by the relevant authentication flow.
- Failed-login thresholds are simple operational heuristics, not an intrusion verdict.
- Trusted device count is collected for future evidence expansion; it does not independently determine the score in this phase.
- The evaluation is a point-in-time snapshot. It does not continuously monitor or automatically remediate findings.
- Stimulsoft templates are starter shells and require data-source binding and layout completion in Stimulsoft Designer.

## Apply
1. Back up the SQL Server database.
2. Run `backend/database/phase59.sql` after reviewing the schema against the target database.
3. Build the API and frontend in Visual Studio / terminal as appropriate.
4. Sign in as a CompanyAdmin and call the evaluation endpoint.
5. Bind the report templates to the evaluation and check-result data sources.

## Verification status
Source-level checks and archive integrity were performed. .NET compilation, SQL Server execution, frontend build, API integration tests, and live Stimulsoft rendering were not run in this environment.
