# Ashkan Accounting

A bilingual (Persian/English), responsive accounting and financial-management platform.

> Phase 3 foundation — company settings, branch and fiscal-year lifecycle APIs, plus Stimulsoft Reports.REACT viewer integration. The dashboard figures and ledger reports are not yet connected to a complete posted double-entry ledger and must not be used for bookkeeping or financial decisions.

Version: **0.3.0 (Phase 3)**

## Technology

- Frontend: React, TypeScript, Vite, Recharts, Lucide, custom responsive design system
- Backend: ASP.NET Core 8 Web API
- Persistence: SQL Server 2022, Entity Framework Core 8
- Reporting: Stimulsoft Reports.REACT 2026.4.5 (ASP.NET Core + React)
- Solution: Visual Studio-compatible `.sln`

## Repository structure

```text
frontend/                         React application
backend/
  AshkanAccounting.sln            Open this in Visual Studio
  src/Ashkan.Accounting.Api/       ASP.NET Core API and EF Core model
  tests/Ashkan.Accounting.Api.Tests/ Domain foundation tests
docs/                             Architecture and roadmap
```

## Prerequisites

- Node.js 20.19+ or 22.12+
- .NET 8 SDK
- SQL Server 2022 (local instance, Developer edition, or Docker)
- Visual Studio 2022 with the ASP.NET and web development workload (for backend development)

## Run the frontend

```bash
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173`. The dashboard is responsive. Use the language control to switch Persian RTL / English LTR and the moon/sun control to switch themes.

## Run SQL Server with Docker

Copy `.env.example` to `.env`, change the password to a strong secret, then run:

```bash
docker compose up -d
```

For local SQL Server, update `ConnectionStrings:Accounting` in `backend/src/Ashkan.Accounting.Api/appsettings.Development.json` to match your instance. Never commit production credentials.

## Run the API

Open `backend/AshkanAccounting.sln` in Visual Studio, set `Ashkan.Accounting.Api` as the startup project, and run with the Development profile.

Or use the CLI:

```bash
cd backend/src/Ashkan.Accounting.Api
dotnet restore
dotnet run
```

- Health: `https://localhost:7001/health` (actual port may vary by launch profile)
- Swagger: `/swagger` in Development
- System info: `/api/system/info`

Identity, company settings, branches, fiscal-year lifecycle, and the first Stimulsoft report viewer path are implemented in source. Trial balance, profit & loss, cash-flow and ledger workflows remain future work until the double-entry posting engine is delivered.

## Create the initial database schema

Install EF tooling once:

```bash
dotnet tool install --global dotnet-ef --version 8.0.11
```

Then from `backend/src/Ashkan.Accounting.Api`:

```bash
dotnet ef migrations add InitialAccountingSchema
dotnet ef database update
```

Use the Package Manager Console in Visual Studio if preferred:

```powershell
Add-Migration InitialAccountingSchema
Update-Database
```

Set the API project as the Default project in Package Manager Console first.

## Tests

```bash
cd backend
dotnet test AshkanAccounting.sln
```

## Phase 1 scope

- React/TypeScript application shell and responsive dashboard UI
- Persian/English language direction switching and light/dark theme
- ASP.NET Core API project, Swagger, health endpoint and CORS policy
- SQL Server / EF Core context and initial accounting entities
- Visual Studio solution and starter domain tests
- Architecture notes and local development instructions

## Important accounting controls for upcoming phases

The next implementation stages must enforce balanced journal entries (total debits = total credits), immutable posted entries with reversal workflows, fiscal-year boundaries, decimal monetary precision, company-level data isolation, authorization checks, audit trails, and server-side validation. UI totals must ultimately be computed from posted ledger data, never from client-provided totals.


## Phase 3
See `docs/PHASE-3-DELIVERY.md` for company, branch, fiscal-year, and Stimulsoft reporting setup.

## Phase 2 — Authentication and companies
See `docs/PHASE-2-DELIVERY.md` for secret configuration, migrations, API routes, and security boundaries. Registration creates the first company and makes the registering user its CompanyAdmin.

## Stimulsoft Reports

The application uses the official `Stimulsoft.Reports.React` NuGet package and `stimulsoft-viewer-react` npm package at matching version 2026.4.5. Configure `STIMULSOFT_LICENSE_KEY` on the API host for licensed use. The initial template is `backend/src/Ashkan.Accounting.Api/Reports/FiscalYearOverview.mrt`. See `docs/PHASE-3-DELIVERY.md`.

## Phase 4 — Double-entry accounting

See `docs/PHASE-4-DELIVERY.md` for chart-of-accounts and journal-entry API contracts, accounting invariants, migration guidance, and current limitations. Stimulsoft remains the designated reporting engine; the phase includes a starter `TrialBalance.mrt` definition, while production report data adapters are delivered with the reporting phase after ledger aggregation is implemented.

## Phase 05 — General Ledger & Financial Statements

New company-scoped endpoints (JWT required):

- `GET /api/companies/{companyId}/financial/trial-balance?fiscalYearId={id}`
- `GET /api/companies/{companyId}/financial/ledger/{accountId}?fiscalYearId={id}&from=YYYY-MM-DD&to=YYYY-MM-DD`
- `GET /api/companies/{companyId}/financial/journal?fiscalYearId={id}&from=YYYY-MM-DD&to=YYYY-MM-DD`
- `GET /api/companies/{companyId}/financial/income-statement?fiscalYearId={id}`
- `GET /api/companies/{companyId}/financial/balance-sheet?fiscalYearId={id}`

Statements include only `Posted` journal entries. A reversal is represented by a posted reversal entry while the original entry is marked `Reversed`; therefore the original is excluded and the reversal is included exactly once. Ledger running balances are calculated in ascending posting date and voucher number order. All queries are scoped to the requested company and fiscal year and require company membership.

Stimulsoft report template files are in `backend/src/Ashkan.Accounting.Api/Reports/`: `TrialBalance.mrt`, `GeneralLedger.mrt`, `JournalBook.mrt`, `IncomeStatement.mrt`, and `BalanceSheet.mrt`. These are report shells; production layouts, localization, data adapters and viewer binding still require completion and a valid Stimulsoft license.

### Important accounting note
The balance sheet endpoint currently reports posted balances for asset, liability and equity account types within the selected fiscal year. It does not yet calculate opening balances carried from prior fiscal years or automatically close current-year profit into equity. Those are planned for the year-end closing phase. Cash-flow reporting is also not included yet.

### Verification
Run `dotnet test backend/AshkanAccounting.sln` and apply EF Core migrations in a SQL Server development environment. This delivery was source-reviewed and packaged, but could not be compiled or integration-tested in this environment.

## Phase 06 — Treasury

Treasury API endpoints, bank account registry, cheque lifecycle, draft journal integration and initial Stimulsoft templates are documented in `docs/PHASE-6-DELIVERY.md`.

## Phase 7 — Sales, Purchase & Invoicing

This phase adds company-scoped business partners and invoices:

- `GET/POST /api/companies/{companyId}/commerce/partners`
- `GET/POST /api/companies/{companyId}/commerce/invoices`
- `POST /api/companies/{companyId}/commerce/invoices/{invoiceId}/issue`

Invoice kinds: Sales, Purchase, SalesReturn, PurchaseReturn and Proforma. Invoice creation validates the active fiscal year, partner kind, branch ownership, posting accounts, quantities, discounts and tax rates. Monetary values use SQL Server `decimal(19,4)`.

Issuing an invoice creates a **draft** journal entry; it does not post it automatically. The caller must supply the receivable/payable control account and, when tax is charged, the tax account. The generated journal must balance before the invoice can be issued. Inventory movements, payment allocation, partial settlements, tax authority integrations and final Stimulsoft dataset bindings are intentionally deferred to later phases.

New migration (run from Visual Studio Package Manager Console with API project selected):

```powershell
Add-Migration AddSalesPurchaseAndInvoiceManagement
Update-Database
```

New Stimulsoft report template shells: `Reports/SalesRegister.mrt` and `Reports/PurchaseRegister.mrt`. They require dataset binding and layout work before production use.

### Phase 7 verification status

Source-level changes and archive structure were prepared. A .NET SDK/SQL Server runtime was not available in the authoring environment, so compilation, EF migration execution, integration tests and Stimulsoft rendering remain unverified. Run `dotnet test` and apply the migration in a development database before using this phase with financial data.

## Phase 09 — Inventory Accounting Integration

See `docs/PHASE-9-DELIVERY.md` for inventory control-account mapping, idempotent draft journal creation from eligible stock movements, valuation endpoint, posting rules, limitations, and SQL Server migration instructions. New Stimulsoft template shell: `Reports/InventoryAccountingPosting.mrt`.


## Phase 10 — Receivables & Payables
See `docs/PHASE-10-RECEIVABLES-PAYABLES.md` for endpoints, migration, and limitations.


## Phase 11
See `docs/PHASE-11-DELIVERY.md` for tax summary and reporting endpoints. No database migration is required.


## Phase 12 — HR & Payroll
See `docs/PHASE-12-DELIVERY.md` for endpoints, migration steps and limitations.


## Phase 13 — Fixed Assets
See `docs/PHASE-13-DELIVERY.md` for API endpoints, migration steps and limitations.


## Phase 14 — Budgeting & Cost Control
See `docs/PHASE-14-DELIVERY.md` for API endpoints, migration steps and limitations.


## Phase 15 — Project & Cost Accounting\nSee `docs/PHASE-15-DELIVERY.md` for project/cost-center dimensions, API routes, migration steps and reporting templates.\n

## Phase 16 — Operational Project & Cost-Center Integration
See `docs/PHASE-16-DELIVERY.md` for the supported propagation paths, request fields, migration and known boundaries.\n

## Phase 17 — Cash Flow Forecasting & Liquidity Planning
See `docs/PHASE-17-DELIVERY.md` for forecast assumptions, endpoints, scenarios and migration instructions.


## Phase 18 — Workflow & Approvals
See `docs/PHASE-18-DELIVERY.md`. Includes sequential company-role approvals, inbox/history API and Stimulsoft starter reports.


## Phase 19 — Document-specific Approval Integration
See `docs/PHASE-19-DELIVERY.md` for document validation, state synchronization and approval gates.


## Phase 20 — Workflow Notifications, Policies & Audit
See `docs/PHASE-20-DELIVERY.md` for in-app notifications, company approval policies and audit APIs.


## Phase 21 — Workflow SLA & Escalation\nPer-step deadlines, due-soon warnings, overdue escalation to CompanyAdmin/Owner, SLA overview/performance APIs and Stimulsoft starter reports. See `docs/PHASE-21-DELIVERY.md`.

\n## Phase 22 — Payment Lifecycle & Bank Reconciliation\nPayment lifecycle controls, bank execution references, statement imports, exact-match reconciliation and Stimulsoft starter reports. See `docs/PHASE-22-DELIVERY.md`.

\n## Phase 23 — Smart Bank Reconciliation & Import\nCSV/XLSX statement import, duplicate handling, heuristic match suggestions and grouped reconciliation. See `docs/PHASE-23-DELIVERY.md`.

\n## Phase 24\nAdvanced bank reconciliation: import batch history foundation, partial allocation entity/API, reconciliation period balance controls, and Stimulsoft starter templates. See `docs/PHASE-24-DELIVERY.md`.

## Phase 25 — Treasury automatic-accounting foundation

Adds a company-scoped bank accounting posting register and an idempotent API for creating balanced draft journal entries for bank fees, FX gains/losses and reconciliation adjustments. Drafts remain subject to the existing approval and posting workflow. See `docs/PHASE-25-DELIVERY.md` for API payloads, migration and limitations.


## Phase 26 — Rule-Based Accounting Automation
Company-scoped configurable rules, deterministic preview, account validation, priority/effective dates, and Stimulsoft starter reports. Rule evaluation proposes accounts only; human approval remains mandatory.


## Phase 27 — Automated Accounting Orchestration
Idempotent job queue, deterministic rule evaluation, draft journal generation, workflow submission, failure tracking, admin retry, dashboard and Stimulsoft starter reports.


## Phase 28 — Background Processing & Enterprise Reliability
Hosted worker, atomic lease claims, transactional enqueue outbox, lease recovery, exponential retries, dead-letter status, dashboard metrics and Stimulsoft starter reports.


## Phase 29 — Enterprise Observability & Audit
This release adds durable automation attempt history, worker heartbeat monitoring, queue metrics, attempt-history API, and audited CompanyAdmin dead-letter recovery. See `docs/PHASE-29-OPERATIONS.md` for API routes, migration commands, operational semantics and limitations.

### Database update
From `backend/src/Ashkan.Accounting.Api`:
```powershell
dotnet ef migrations add AddBankAutomationEnterpriseObservability
dotnet ef database update
```


## Phase 30 — Advanced Workflow & Automation
Adds company-scoped workflow automation rule definitions, interval-based scheduled automation, an outbox dispatcher with delivery attempt audit, and three Stimulsoft starter reports. See `docs/PHASE-30-WORKFLOW-AUTOMATION.md`.

Database update:
```powershell
dotnet ef migrations add AddAdvancedWorkflowAutomation
dotnet ef database update
```


## Phase 31 — Workflow Action Execution & Integration Hub
Adds allow-listed notification action execution from outbox events, lease-based outbox processing, retry/dead-letter handling, delivery attempt history and admin requeue APIs. See `docs/PHASE-31-ACTION-EXECUTION-INTEGRATION.md`.

Database update:
```powershell
dotnet ef migrations add AddWorkflowActionExecutionAndOutboxLeases
dotnet ef database update
```


## Phase 32 — Enterprise Notification Center & External Integrations
Adds notification inbox and preferences, HTTPS webhook subscriptions with HMAC signatures, delivery audit, and four Stimulsoft starter reports. See `docs/PHASE-32-NOTIFICATION-CENTER-INTEGRATIONS.md`.

Database update:
```powershell
dotnet ef migrations add AddEnterpriseNotificationCenterAndWebhooks
dotnet ef database update
```


## Phase 33 — Email Notification Engine
Adds SMTP email delivery through the Outbox, bilingual Persian/English templates, email delivery audit and user self-email API. Configure SMTP through user-secrets/environment variables. See `docs/PHASE-33-EMAIL-NOTIFICATION-ENGINE.md`.

Database update:
```powershell
dotnet ef migrations add AddEmailNotificationEngine
dotnet ef database update
```


## Phase 34 — Email Management & Delivery Intelligence

Adds managed bilingual email templates, safe placeholder preview, company-scoped suppression management, suppression enforcement on the Phase 33 self-service enqueue endpoint, and paginated delivery analytics for company administrators. See `docs/PHASE-34-EMAIL-MANAGEMENT.md` and apply `backend/database/phase34.sql` before running.


## Phase 35 — Managed Template Delivery & Email Preference Controls

Connects company-managed bilingual templates to Outbox email delivery, adds allow-listed placeholder substitution, enforces suppression at the final send handler, and provides authenticated company-scoped email unsubscribe. See `docs/PHASE-35-TEMPLATE-DELIVERY-AND-UNSUBSCRIBE.md`.


## Phase 36 — Scheduled Internal Email Campaigns

Adds company-admin scheduled email campaigns for opted-in active internal members, audience preview, a 500-recipient safety cap, cancellation before queueing, and a hosted Outbox scheduler. See `docs/PHASE-36-EMAIL-CAMPAIGNS.md` and apply `backend/database/phase36.sql` after the Phase 34 database script.


## Phase 37 — Campaign Dispatch Reliability & Recipient Intelligence

Adds atomic multi-instance campaign claims with leases, a per-recipient delivery ledger, and paginated campaign recipient/summary APIs. Apply `backend/database/phase37.sql`; see `docs/PHASE-37-CAMPAIGN-RELIABILITY.md`.


## Phase 38 — Shared SMTP Throttling & Delivery Intelligence

Adds a SQL-coordinated global SMTP rate limiter, retry deferral when the shared send window is full, and CompanyAdmin delivery metrics. Apply `backend/database/phase38.sql`; see `docs/PHASE-38-EMAIL-THROTTLING-AND-METRICS.md`.


## Phase 39 — Provider Event Integration & Reputation Controls

Adds a provider-neutral HMAC-signed email event endpoint, idempotent event audit, delivered/bounce/complaint status updates, and automatic company-scoped suppression. Apply `backend/database/phase39.sql`; see `docs/PHASE-39-EMAIL-PROVIDER-EVENTS.md`.


## Phase 40 — Provider-aware email transport

- Select `Email:Provider` as `Smtp` (default) or `SendGrid`.
- SendGrid uses `Email:SendGridApiKey`; configure a verified sender in the provider dashboard.
- Provider name and message ID are recorded on email delivery rows. Apply `backend/database/phase40.sql` after Phase 39.
- See `docs/PHASE-40-PROVIDER-AWARE-EMAIL-TRANSPORT.md` for setup and operational boundaries.


## Phase 41 — Native SendGrid event webhook
- Callback: `POST /api/integrations/sendgrid/events`; configure the SendGrid signed webhook public PEM key in `Email:SendGridEventWebhookPublicKey`.
- Outbound messages include `custom_args.outboxMessageId` for event correlation. See `docs/PHASE-41-NATIVE-SENDGRID-EVENT-WEBHOOK.md`.


## Phase 42 — Email analytics & deliverability
- CompanyAdmin analytics endpoints: `/email-management/analytics/overview` and `/email-management/analytics/events`.
- Includes daily/provider/campaign breakdowns, delivery rates and paginated event audit. Apply `backend/database/phase42.sql` after Phase 41.
- See `docs/PHASE-42-EMAIL-ANALYTICS-DELIVERABILITY.md` for metric definitions and limitations.


## Phase 43 — Professional email analytics dashboard
- New React dashboard at `تحلیل ایمیل` / `Email Analytics`, connected to Phase 42 analytics endpoints.
- Includes KPI cards, date-range filters, daily trend, provider comparison, campaign table and event audit.
- See `docs/PHASE-43-PROFESSIONAL-EMAIL-ANALYTICS-DASHBOARD.md`.


## Phase 44 — Email reputation & suppression management
- Adds company-scoped reputation overview, alerts, suppression controls and allowlist management.
- New UI: `اعتبار ایمیل` / `Email Reputation`. Apply `backend/database/phase44.sql` after previous email migrations.
- See `docs/PHASE-44-EMAIL-REPUTATION-SUPPRESSION-MANAGEMENT.md`.


## Phase 45 — Email consent & compliance
- Adds company-scoped consent ledger/audit, withdrawal handling and explicit marketing-consent gate for campaigns.
- New UI: `رضایت ایمیل` / `Email Consent`. Apply `backend/database/phase45.sql` after Phase 44.
- See `docs/PHASE-45-EMAIL-CONSENT-COMPLIANCE.md`.


## Phase 46 — Privacy operations
- Adds company-scoped access/erasure/rectification request workflow and CompanyAdmin review queue.
- Adds `EmailPrivacyRequestRegister.mrt`; apply `backend/database/phase46.sql` after Phase 45.
- See `docs/PHASE-46-GDPR-PRIVACY-OPERATIONS.md`.


## Phase 47 — Data retention & anonymization
- Adds company-specific email-delivery retention policy, preview, explicit admin anonymization and execution audit.
- Adds Stimulsoft starter report `DataRetentionExecutionAudit.mrt`; apply `backend/database/phase47.sql` after Phase 46.
- See `docs/PHASE-47-DATA-RETENTION-ANONYMIZATION.md`.


## Phase 48 — Privacy Center dashboard
- Adds company-admin privacy governance overview, request queue and consent/retention metrics.
- Adds Stimulsoft starter report `PrivacyGovernanceOverview.mrt`; `phase48.sql` validates Phase 45–47 prerequisites.
- See `docs/PHASE-48-PRIVACY-CENTER-DASHBOARD.md`.

## Phase 49 — Privacy Security & Dual-Control

Phase 49 introduces three-person segregation of duties for email-delivery anonymization. A CompanyAdmin requests the operation, a different CompanyAdmin approves or rejects it, and a third CompanyAdmin executes it. Requests expire after seven days and execution revalidates the retention policy and exact eligible-record count. The previous direct execution endpoint is disabled with HTTP 409. See `docs/PHASE-49-PRIVACY-SECURITY-DUAL-CONTROL.md` and run `backend/database/phase49.sql` after prior database scripts. The audit history is application-level append-only; production tamper resistance requires restrictive SQL permissions and protected audit storage.

## Phase 50 — Security Monitoring & Risk Intelligence

Phase 50 adds CompanyAdmin-only monitoring of sensitive privacy operations, deterministic risk-threshold alerts, a paginated security audit register, a bilingual dashboard, and Stimulsoft starter reports. Apply `backend/database/phase50.sql` after Phase 49. The dashboard currently covers only the Phase 49 privacy-security event stream; it is not full SIEM, login/network monitoring, or a machine-learning risk engine. See `docs/PHASE-50-SECURITY-MONITORING-RISK-INTELLIGENCE.md`.


## Phase 51 — Identity & Access Security

See `docs/PHASE-51-IDENTITY-ACCESS-SECURITY.md`. Apply `backend/database/phase51.sql` after the previous database scripts. This phase adds authenticator-app MFA and refresh-session management.
\n\n## Phase 52 — Login Intelligence\n\nRun `backend/database/phase52.sql` after phase51.sql. See `docs/PHASE-52-LOGIN-INTELLIGENCE-ADAPTIVE-AUTHENTICATION.md` for API routes, risk heuristic and limitations.\n\n\n## Phase 53 — Zero Trust Access Governance\n\nApply `backend/database/phase53.sql` after phase52.sql. See `docs/PHASE-53-ZERO-TRUST-ACCESS-GOVERNANCE.md` for API routes and enforcement limitations.\n

## Phase 54 — Enterprise Zero Trust Enforcement
- Enforces company IP allowlists on authenticated company API routes.
- Makes Step-up grant consumption atomic and single-use under concurrent requests.
- See `docs/PHASE-54-ZERO-TRUST-ENFORCEMENT.md` for boundaries and Visual Studio verification steps.
\n\n## Phase 55 — Security Operations Center\n- Security event storage and incident management APIs.\n- IP-policy denials are captured for company-level review.\n- See `docs/PHASE-55-SECURITY-OPERATIONS-CENTER.md`.\n

## Phase 56 — Advanced Threat Detection
- Configurable failed-login burst rules, manual evaluation and incident generation.
- Detection run audit and Stimulsoft starter reports.
- See `docs/PHASE-56-ADVANCED-THREAT-DETECTION.md`.


## Phase 57 — Automated Security Operations
- Scheduled threat-rule evaluation every two minutes, incident creation and CompanyAdmin in-app alerts.
- SOC dashboard aggregation API and Stimulsoft starter reports.
- See `docs/PHASE-57-AUTOMATED-SOC-OPERATIONS.md`.


## Phase 58 — Advanced SOC Dashboard & Response
- Bilingual SOC React dashboard, incident workflow controls and SQL application lock for scheduled detection.
- CompanyAdmin-controlled company-scoped refresh-session revocation with audit event.
- See `docs/PHASE-58-ADVANCED-SOC-RESPONSE-DASHBOARD.md`.


## Phase 59 — Security Intelligence & Internal Compliance Assessment

Adds CompanyAdmin-only security compliance evaluations, eight deterministic controls, persisted evidence snapshots, evaluation history/detail APIs, a SQL Server script, and three Stimulsoft starter reports. See `docs/PHASE-59-SECURITY-INTELLIGENCE-COMPLIANCE.md`. This is an internal readiness assessment, not formal certification or legal compliance advice.


## Phase 60 — Security Intelligence Dashboard

Adds a bilingual React dashboard for Phase 59 security assessments, including scores, control status, evaluation history and evidence/recommendations. See `docs/PHASE-60-SECURITY-INTELLIGENCE-DASHBOARD.md`.


## Phase 61 — Enterprise Risk Management & Incident Response

Adds configurable company risk thresholds, deterministic risk assessment, audited incident response actions and action history APIs, plus SQL Server and Stimulsoft starter assets. See `docs/PHASE-61-ENTERPRISE-RISK-RESPONSE.md`.


## Phase 62 — Security Incident Management Center

Adds a bilingual incident-management UI, assignment and SLA metadata, first-response tracking, and an auditable text activity/evidence timeline. Includes SQL Server migration and Stimulsoft starter reports. See `docs/PHASE-62-SECURITY-INCIDENT-MANAGEMENT.md`.


## Phase 63 — Automated Incident SLA & Escalation Engine

Adds a hosted incident SLA monitor, configurable warning/escalation policy, in-app admin notifications, optional severity escalation, dashboard policy controls, SQL Server migration and Stimulsoft starter reports. See `docs/PHASE-63-AUTOMATED-INCIDENT-SLA-ENGINE.md`.


## Phase 64 — Distributed SLA Worker Reliability

Coordinates incident SLA monitoring across API replicas using SQL Server application locks, adds database-level alert deduplication, and fixes the malformed escaped-newline imports in the React entry point. See `docs/PHASE-64-DISTRIBUTED-SLA-RELIABILITY.md`.
"# ashkan-accounting" 
