# Phase 41 — Native SendGrid Event Webhook

## Delivered
- Native endpoint: `POST /api/integrations/sendgrid/events`.
- Verifies SendGrid's `X-Twilio-Email-Event-Webhook-Signature` and timestamp headers using ECDSA/SHA-256 and the configured PEM public key.
- Signature is calculated over timestamp bytes followed by the exact raw request-body bytes (no JSON reserialization).
- 5-minute timestamp freshness window; 256 KB request limit.
- Outbound SendGrid personalizations now include `custom_args.outboxMessageId` for reliable event-to-delivery correlation.
- Idempotency based on SendGrid `sg_event_id` with a unique provider-event key.
- Maps `delivered`, `bounce`, `spamreport`, `dropped` and `deferred`.
- Hard bounce and complaint add suppression records; soft bounce is recorded separately and does not suppress.
- Negative reputation signals are not overwritten by later delivered events.
- Stimulsoft starter report: `SendGridEventDeliveryAudit.mrt`.

## Configuration
Copy the public verification key from the SendGrid Event Webhook security settings (PEM format):
```powershell
dotnet user-secrets set "Email:SendGridEventWebhookPublicKey" "-----BEGIN PUBLIC KEY-----`nPASTE_KEY_CONTENT`n-----END PUBLIC KEY-----"
```
For multiline PEM secrets, prefer an environment variable or a JSON configuration provider that preserves newlines. Never commit the private key; only the public verification key is required.

Enable **Signed Event Webhook** in SendGrid and configure the callback URL:
`https://YOUR_API_HOST/api/integrations/sendgrid/events`

SendGrid header names are documented by Twilio SendGrid. The endpoint must receive the original raw body unchanged.

## Event correlation
The SendGrid sender adds `custom_args.outboxMessageId` to each personalization. This is the correlation key used to locate the local EmailDelivery row. Existing deliveries created before this phase do not carry that custom argument and cannot be reliably correlated by this endpoint.

## Operational notes
- SendGrid signs the timestamp concatenated directly with the raw payload; this differs from the Phase 39 HMAC relay format.
- Soft bounce detection uses SendGrid `type=soft` or a 4xx SMTP status. Provider payloads should be reviewed against the current SendGrid Event Webhook reference before production rollout.
- Unknown event types are retained in the event audit but do not change delivery status.
- Batch processing is one database save per request. A concurrent unique-key collision returns HTTP 409 so SendGrid can retry; operational monitoring should watch repeated conflicts.
- Build, SQL execution, cryptographic fixture tests, live webhook tests and SendGrid delivery tests were not run in this environment.
