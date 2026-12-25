# Phase 47 — Data Retention & Audited Anonymization

## Delivered
- CompanyAdmin-managed retention policy for `EmailDelivery` only (30–3650 days).
- Preview endpoint calculates eligible records without changing data.
- Explicitly confirmed anonymization endpoint changes only old email delivery `Recipient`, `ProviderMessageId`, and `LastError` fields.
- Delivery status, timestamps, subject, company ownership, accounting records, consent records, provider event history and privacy request history are not deleted or changed.
- Every execution records cutoff, count, actor and timestamp in `DataRetentionExecutions`.
- React management screen in Persian RTL / English LTR.
- Stimulsoft starter report `backend/reports/DataRetentionExecutionAudit.mrt`.
- SQL migration `backend/database/phase47.sql`.

## API
- `GET /api/companies/{companyId}/data-retention/policies`
- `PUT /api/companies/{companyId}/data-retention/policies/EmailDelivery`
  body `{"retentionDays":365,"anonymizeAfterRetention":true,"isEnabled":true}`
- `GET /api/companies/{companyId}/data-retention/preview`
- `POST /api/companies/{companyId}/data-retention/execute`
  body `{"confirmation":"ANONYMIZE EMAIL DELIVERY DATA"}`
- `GET /api/companies/{companyId}/data-retention/executions`

## Safety and scope
- This phase supports only email delivery metadata; no automatic deletion/anonymization of accounting or financial records.
- Execution is admin-triggered, not an unattended background job. Preview first and keep required evidence before execution.
- Anonymization is irreversible and only updates the three fields listed above.
- This is not a complete GDPR retention program and does not determine legal retention periods. Set policy periods only after legal/compliance review.
- Report is a starter template and requires data source binding in Stimulsoft Designer.

## Apply
Run `backend/database/phase47.sql` after `phase46.sql`.

## Validation
Static source checks, MRT XML parsing and ZIP integrity checks only. .NET build, SQL execution, frontend build and integration/browser tests were not run.
