# Phase 40 — Provider-Aware Email Transport

## Delivered
- Provider-neutral `IEmailSender` contract with `EmailSendResult`.
- SMTP remains the default transport.
- SendGrid v3 Mail Send transport implemented using the built-in `HttpClient`; no third-party SDK dependency.
- Provider selection through `Email:Provider` (`Smtp` or `SendGrid`).
- SendGrid `202 Accepted` response is recorded as provider acceptance, not proof of inbox delivery.
- Provider name and provider message ID are persisted on `EmailDeliveries`.
- HTTP timeout is 30 seconds; API key is sent only in the Authorization header.
- HTTPS-only validation for the configurable SendGrid API base URL.
- Existing global SQL-backed send throttle continues to apply to both transports.
- Stimulsoft starter report: `EmailProviderTransportAudit.mrt`.
- Corrected malformed literal `\\n` source sequences found in the prior delivery in the outbox handler and project file.

## Configuration

SMTP remains the default:
```powershell
dotnet user-secrets set "Email:Provider" "Smtp"
dotnet user-secrets set "Email:Host" "smtp.example.com"
dotnet user-secrets set "Email:Port" "587"
dotnet user-secrets set "Email:UserName" "your-user"
dotnet user-secrets set "Email:Password" "your-secret"
dotnet user-secrets set "Email:FromAddress" "no-reply@example.com"
dotnet user-secrets set "Email:FromName" "Ashkan Accounting"
dotnet user-secrets set "Email:EnableSsl" "true"
```

SendGrid:
```powershell
dotnet user-secrets set "Email:Provider" "SendGrid"
dotnet user-secrets set "Email:SendGridApiKey" "SG.REPLACE_WITH_SECRET"
dotnet user-secrets set "Email:FromAddress" "verified-sender@example.com"
dotnet user-secrets set "Email:FromName" "Ashkan Accounting"
dotnet user-secrets set "Email:SendGridApiBaseUrl" "https://api.sendgrid.com"
```
Use a SendGrid sender identity/domain that has been verified in the provider account. Never commit API keys.

## Database
Apply `backend/database/phase40.sql` after `phase39.sql`.

## Important boundaries
- This phase implements outbound SendGrid transport only. It does not implement native SendGrid Event Webhook signature verification or payload mapping.
- The Phase 39 HMAC callback remains a normalized adapter contract; a trusted relay/adapter must verify the vendor's native signature and map its event IDs before calling it.
- SMTP and SendGrid acceptance are not equivalent to recipient inbox delivery. Delivery/bounce/complaint states still depend on provider feedback.
- Provider message IDs are stored when the provider returns one; SMTP does not expose a standardized message ID through `SmtpClient`.
- At-least-once outbox delivery can still duplicate a message if the provider accepts it and the process crashes before the database commit. Provider idempotency is not guaranteed by this implementation.
- Build, migration execution, integration tests and live SendGrid/SMTP tests were not run in this environment.

## Suggested verification
1. Apply `phase40.sql` after Phase 39.
2. Configure `Email:Provider=SendGrid` and a test API key in user-secrets.
3. Send a test notification and verify `EmailDeliveries.Provider` and `ProviderMessageId`.
4. Confirm a rejected API key records a failed delivery and retry behavior is observable.
5. Switch back to SMTP and verify existing SMTP configuration remains supported.
6. Bind the report data source in Stimulsoft Designer.
