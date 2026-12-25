# Phase 48 — Enterprise Privacy Center & Data Governance Dashboard

## Delivered
- CompanyAdmin-only overview endpoint aggregates privacy request status, consent totals and email-delivery retention readiness.
- CompanyAdmin-only paginated privacy request listing with optional status filter.
- React dashboard with request KPIs, consent totals, email delivery retention status, eligible anonymization count, recent executions and latest requests.
- Persian RTL / English LTR responsive interface.
- Stimulsoft starter report `backend/reports/PrivacyGovernanceOverview.mrt`.
- `backend/database/phase48.sql` validates Phase 45–47 database prerequisites; no new tables are introduced.

## API
- `GET /api/companies/{companyId}/privacy-center/overview`
- `GET /api/companies/{companyId}/privacy-center/requests?page=1&pageSize=25&status=Submitted`

## Scope
- The dashboard aggregates existing Phase 45–47 records; it does not create new consent or privacy-request records.
- Retention coverage remains limited to `EmailDelivery`, the only category supported by the Phase 47 execution controller. The dashboard explicitly reports this scope.
- Eligible-for-anonymization is a count based on the configured cutoff; it is not an automatic schedule or proof that every record can legally be anonymized.
- No new authorization tiers, dual-control approval or background retention scheduler are added in this phase.
- The MRT is a starter template; connect the API response/data source and finalize layout in Stimulsoft Designer.

## Apply
Run `backend/database/phase48.sql` after `phase45.sql`, `phase46.sql` and `phase47.sql` to verify prerequisites. It makes no schema changes.

## Validation
Static source checks, MRT XML parsing and ZIP integrity checks only. .NET build, SQL execution, frontend build and integration/browser tests were not run.
