# Phase 34 — Email Management & Delivery Intelligence

## Delivered
- Company-scoped managed email templates with Persian and English variants.
- Allow-listed placeholders: `{{displayName}}`, `{{companyName}}`, `{{period}}`, `{{actionUrl}}`.
- Template preview endpoint with sample values; preview is not an email send.
- CompanyAdmin/Owner-only template creation and enable/disable operations.
- Company-scoped suppression list with reasons: UserRequest, HardBounce, Complaint, Administrative.
- CompanyAdmin/Owner-only suppression management.
- Phase 33 self-service email enqueue checks suppression before creating an Outbox message.
- CompanyAdmin/Owner-only delivery dashboard API with status filtering, pagination, and bounded page size.
- Three Stimulsoft starter report shells.

## API
- `GET /api/companies/{companyId}/email-management/templates`
- `POST /api/companies/{companyId}/email-management/templates`
- `PATCH /api/companies/{companyId}/email-management/templates/{id}/enabled`
- `POST /api/companies/{companyId}/email-management/templates/preview`
- `GET /api/companies/{companyId}/email-management/suppressions`
- `POST /api/companies/{companyId}/email-management/suppressions`
- `DELETE /api/companies/{companyId}/email-management/suppressions/{id}`
- `GET /api/companies/{companyId}/email-management/deliveries?page=1&pageSize=25&status=Sent`

## Database setup
This repository uses EF Core SQL Server. Apply the supplied SQL script in `backend/database/phase34.sql` to the target database before running this phase. If the project is later consolidated around EF migrations, scaffold a migration for the two new tables and indexes.

## Important boundaries
- The template registry and preview are management capabilities; Phase 34 does not yet route Phase 33 transactional email sends through managed templates.
- Suppression is enforced on the existing `email-me` enqueue endpoint. Other future email producers must call the same suppression policy before enqueueing.
- HardBounce and Complaint are administrative classifications only. No provider webhook or automatic bounce/complaint ingestion is implemented.
- No public unsubscribe token/one-click unsubscribe flow or bulk campaign scheduler is implemented in this phase.
- Template HTML is not interpreted as executable code; only the four documented placeholders are substituted in preview.
- Stimulsoft files are starter shells and require data-source binding and layout completion in Stimulsoft Designer.
- Build, SQL execution, frontend build, SMTP tests, and integration tests were not run in this environment.

## Suggested verification
1. Apply `backend/database/phase34.sql`.
2. Run API and verify the management routes with CompanyAdmin and ordinary member accounts.
3. Confirm an address in EmailSuppressions causes `email-me` to return HTTP 409.
4. Verify page/pageSize/status behavior and ensure non-admin access to delivery analytics returns 403.
