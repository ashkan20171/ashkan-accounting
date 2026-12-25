# Phase 46 — Privacy Operations & Data Subject Requests

## Delivered
- Authenticated company-member submission of Access, Erasure and Rectification requests.
- A member can view their own request history.
- CompanyAdmin can inspect the company queue, move requests to InReview, and complete or reject them with a resolution note.
- Duplicate open requests of the same type by the same user/company are blocked.
- Requester identity is taken from the authenticated account, not supplied by the browser.
- SQL migration: `backend/database/phase46.sql`.
- Stimulsoft starter report: `backend/reports/EmailPrivacyRequestRegister.mrt`.
- React screen in Persian RTL and English LTR.

## API
- `POST /api/companies/{companyId}/privacy-requests` — body `{"type":"Erasure","details":"Please review my personal data erasure request."}`
- `GET /api/companies/{companyId}/privacy-requests/mine`
- `GET /api/companies/{companyId}/privacy-requests?page=1&pageSize=50` — CompanyAdmin
- `POST /api/companies/{companyId}/privacy-requests/{requestId}/review` — body `{"status":"InReview","note":"Identity verification started."}`; terminal status values `Completed` or `Rejected` require a note.

## Important boundaries
- This is a request-management workflow, not an automated GDPR erasure engine.
- Marking an erasure request Completed records the administrator's resolution; it does not automatically delete user accounts, email delivery records, financial/accounting data, backups, or provider records. Administrators must verify identity, legal retention obligations, scope, and downstream systems before completing.
- No public anonymous request portal, identity-verification email, automated data export, retention scheduler, or automated anonymization is included.
- This module does not make a legal determination or guarantee GDPR compliance.
- The report is a starter template and requires data source binding/layout finalization in Stimulsoft Designer.

## Apply
Run `backend/database/phase46.sql` after `phase45.sql`.

## Validation
Static source checks, MRT XML parsing and ZIP integrity checks only. .NET build, SQL execution, frontend build, API integration tests and browser tests were not run.
