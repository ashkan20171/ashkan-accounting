# Phase 35 — Managed Template Delivery & Email Preference Controls

## Delivered
- Connected Phase 34 managed templates to the Phase 33 Outbox email delivery handler.
- `email-me` accepts optional `templateKey`; the API verifies an enabled company-owned template for the requested language before queueing.
- The Outbox handler resolves the template at delivery time and substitutes only `displayName`, `companyName`, `period`, and `actionUrl`.
- Existing HTML encoding in `EmailTemplateRenderer` remains the rendering boundary; template body text is not executed as HTML or code.
- Suppression is checked again inside the Outbox handler, covering all email events that use this handler, not just `email-me`.
- Added authenticated self-service email unsubscribe endpoint that disables the user's Email notification preference for the selected company.

## API changes
- `POST /api/companies/{companyId}/notifications/email-me`
  - Optional JSON field: `templateKey`
  - Example: `{"title":"Monthly notice","message":"Fallback body","language":"fa","templateKey":"monthly-summary"}`
  - When `templateKey` is supplied, the enabled company template for that language is used instead of the fallback title/body.
- `POST /api/companies/{companyId}/notifications/email-unsubscribe`
  - Authenticated company member; disables Email notifications for that member in that company.
- Existing Phase 34 template, suppression and delivery dashboard endpoints remain available.

## Important boundaries
- Unsubscribe is authenticated and company-scoped; this is not a public signed one-click unsubscribe URL.
- No scheduled or bulk campaign engine is included. `email-me` remains a self-service, single-recipient flow.
- Placeholder substitution is allow-listed and does not evaluate expressions, scripts, or arbitrary HTML.
- Suppression is checked immediately before SMTP send; a suppressed message is treated as handled and is not sent.
- Delivery status `Sent` means SMTP server acceptance, not inbox placement.
- Build, migration, live SMTP and integration tests were not run in this environment.

## Suggested verification
1. Apply Phase 34 database script if not already applied.
2. Create and enable an `fa` and/or `en` template using the Phase 34 template API.
3. Enable Email preference and call `email-me` with `templateKey`.
4. Verify rendered subject/body in a controlled SMTP test mailbox.
5. Add the recipient to the suppression list and confirm the Outbox handler does not send.
6. Call `email-unsubscribe` and confirm subsequent `email-me` requests return HTTP 409.
