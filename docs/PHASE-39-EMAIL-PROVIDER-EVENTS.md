# Phase 39 — Provider Event Integration & Reputation Controls

## Delivered
- Provider-neutral inbound event endpoint:
  `POST /api/integrations/email-provider/events`
- HMAC-SHA256 signature validation over `timestamp.body`.
- Timestamp freshness check (default 5 minutes; configurable within 1–15 minutes).
- Constant-time signature comparison and 64 KB request size limit.
- Idempotent provider event audit using unique ProviderEventId.
- Supported normalized events: `delivered`, `bounce`, `complaint`.
- Delivery status updates to Delivered, Bounced, or Complained.
- Bounce and complaint events automatically add company-scoped suppression records.
- A later delivered event cannot overwrite Bounced or Complained status.
- Provider event history is stored with company and matching delivery identifiers.

## Configuration
Set a random secret of at least 32 bytes:
```powershell
dotnet user-secrets set "Email:ProviderWebhookSecret" "replace-with-a-long-random-secret-at-least-32-bytes"
dotnet user-secrets set "Email:ProviderWebhookToleranceSeconds" "300"
```
The same secret must be configured in the provider-side webhook adapter. Do not expose it in frontend code or commit it.

## Webhook signing contract
Headers:
- `X-Ashkan-Timestamp`: Unix timestamp in seconds.
- `X-Ashkan-Signature`: lowercase or uppercase hex HMAC-SHA256.

Signed bytes are UTF-8 of `timestamp + "." + rawRequestBody`.

Example JSON:
```json
{
  "providerEventId": "provider-unique-event-id",
  "eventType": "bounce",
  "outboxMessageId": "00000000-0000-0000-0000-000000000000",
  "recipient": "user@example.com",
  "occurredAtUtc": "2026-12-25T10:00:00Z",
  "detail": "mailbox unavailable"
}
```

## Database
Apply `backend/database/phase39.sql` after Phase 38.

## Important boundaries
- This is a provider-neutral adapter contract, not a prebuilt integration with SendGrid, Amazon SES, Mailgun, or another vendor. A vendor-specific adapter must map its verified event payload to this contract and preserve the original event ID.
- The API trusts only the delivery lookup to determine CompanyId; company scope is never accepted from the webhook body.
- SMTP by itself does not emit standardized bounce/complaint webhooks. Configure a provider capable of signed event callbacks.
- Only `delivered`, `bounce`, and `complaint` are supported; opens/clicks/deferred events are intentionally not used for accounting or compliance decisions.
- Bounce is treated as a hard-bounce suppression signal in this generic contract. A provider adapter should classify soft vs hard bounce before mapping; do not map transient deferrals to `bounce`.
- Build, SQL execution, provider callback tests and live delivery tests were not run.

## Suggested verification
1. Apply Phase 39 SQL in staging.
2. Configure webhook secret in user-secrets.
3. Generate an HMAC signature over the exact raw JSON body and timestamp.
4. Send delivered, bounce and complaint test events; replay each event and verify idempotency.
5. Confirm bounce/complaint creates suppression and subsequent email sends are suppressed.
6. Verify stale timestamps, bad signatures and oversized payloads are rejected.
