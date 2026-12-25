# Phase 33 — Email Notification Engine

## Included
- SMTP sender configured through the `Email` configuration section.
- Persian (RTL) and English (LTR) HTML/text email rendering with HTML encoding.
- Email requests are queued through the durable Outbox (`EmailNotificationRequested`).
- Email delivery audit rows record status, attempts, recipient, subject, language and last error.
- Users can request an email to their own verified account address when the Email notification preference is enabled.
- Users can inspect their own recent email delivery history.
- Four Stimulsoft starter reports.

## API
- `POST /api/companies/{companyId}/notifications/email-me`
  Body: `{"title":"...","message":"...","language":"fa"}`
- `GET /api/companies/{companyId}/notifications/email-deliveries`

## SMTP configuration
Set values using environment variables or user-secrets; never commit real credentials:
```powershell
dotnet user-secrets set "Email:Host" "smtp.example.com"
dotnet user-secrets set "Email:Port" "587"
dotnet user-secrets set "Email:UserName" "your-user"
dotnet user-secrets set "Email:Password" "your-secret"
dotnet user-secrets set "Email:FromAddress" "no-reply@example.com"
dotnet user-secrets set "Email:FromName" "Ashkan Accounting"
dotnet user-secrets set "Email:EnableSsl" "true"
```
Use a provider-specific app password/API credential, TLS, and a verified sender domain. Do not use a personal mailbox password.

## SQL Server migration
From `backend/src/Ashkan.Accounting.Api`:
```powershell
dotnet ef migrations add AddEmailNotificationEngine
dotnet ef database update
```
Review migration SQL before production application.

## Limitations
- This phase implements SMTP transport; provider-specific bounce processing, complaint feedback, unsubscribe management and suppression lists are not implemented.
- SMTP does not provide reliable delivery confirmation; `Sent` means the SMTP server accepted the message, not that it reached the inbox.
- Retries are handled by the shared outbox dispatcher. Delivery is at-least-once; duplicate messages remain possible in a crash window between SMTP acceptance and persistence.
- Only a user-requested email to the current user's own account is exposed by this API; no bulk email endpoint is provided.
- Build, migration, and live SMTP tests have not been run in this packaging environment.
- MRT files are starter shells and need data-source binding and design in Stimulsoft Designer.
