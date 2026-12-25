# Phase 32 — Enterprise Notification Center & External Integrations

## Features
- Per-user notification inbox, unread count, mark-as-read and channel preferences.
- CompanyAdmin-managed HTTPS webhook subscriptions with event filters and one-time signing-secret display.
- HMAC-SHA256 request signatures (`X-Ashkan-Signature`), event and delivery headers.
- Webhook delivery history including status code, response excerpt and errors.
- Outbox webhook handler; outbound HTTP timeout 15 seconds and redirects disabled.
- Basic SSRF defenses: HTTPS only, reject URL user-info, resolve host and reject loopback/private/link-local/multicast addresses.
- Four Stimulsoft starter reports.

## API
- `GET /api/companies/{companyId}/notifications`
- `GET /api/companies/{companyId}/notifications/unread-count`
- `POST /api/companies/{companyId}/notifications/{id}/read`
- `GET/PUT /api/companies/{companyId}/notifications/preferences`
- `GET/POST /api/companies/{companyId}/workflow-automation/webhooks`
- `PATCH /api/companies/{companyId}/workflow-automation/webhooks/{id}/enabled`
- `GET /api/companies/{companyId}/workflow-automation/webhooks/{id}/deliveries`

Webhook creation returns the signing secret once. Store it securely at the receiver; the database currently stores the secret in the subscription row, so protect SQL Server backups and access accordingly.

## SQL Server migration
From `backend/src/Ashkan.Accounting.Api`:
```powershell
dotnet ef migrations add AddEnterpriseNotificationCenterAndWebhooks
dotnet ef database update
```
Review generated migration and SQL before applying.

## Important limitations
- Email channel preference is persisted, but SMTP/email delivery is not implemented in this phase.
- Webhook delivery is at-least-once and can duplicate on worker restart; receivers should deduplicate using `X-Ashkan-Delivery`.
- DNS validation is a baseline SSRF defense; production deployments should additionally enforce outbound network egress controls and defend against DNS rebinding at connection time.
- Webhook delivery errors are recorded; a failed individual webhook does not currently have a dedicated per-subscription retry queue. The outbox event itself can retry, potentially redelivering to successful subscribers.
- In-app notification preferences are stored but the current automation action handler does not yet consult them.
- MRT templates are starter shells and need Data Source binding and layout work in Stimulsoft Designer.
- Build, migration, live webhook tests and integration tests have not been run in this packaging environment.
