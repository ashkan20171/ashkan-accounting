# Architecture — Ashkan Accounting

## Phase 1 boundaries

The solution is split into a React client and an ASP.NET Core API. The client owns presentation, navigation, localization and form interaction. The API owns validation, authorization, accounting rules and persistence. SQL Server is the system of record.

## Backend domain foundation

- `Company`: tenant/company boundary and base currency.
- `FiscalYear`: company-owned accounting period.
- `Account`: hierarchical chart of accounts with type and level.
- `JournalEntry`: company/fiscal-year journal header and lifecycle status.
- `JournalEntryLine`: debit/credit line with fixed decimal precision.

The model is a foundation, not a finished accounting engine. Cross-entity tenant validation, journal balancing, period locking, posting transactions, concurrency tokens and audit events are mandatory before production posting is enabled.

## API conventions

- REST-style `/api/{resource}` routes.
- Swagger enabled in Development only.
- CORS origins configured through `Cors:AllowedOrigins`.
- Health endpoint at `/health`.
- Keep secrets out of source control; use user secrets or environment variables.

## Frontend conventions

- Feature-first components as modules grow.
- Strongly typed props and domain contracts.
- All labels must be translated through localization resources before adding new screens.
- Persisted user preferences (language/theme) and API state management will be introduced with the authentication/session phase.

## Planned modular boundaries

1. Identity & access
2. Company & fiscal periods
3. General ledger & chart of accounts
4. Cash, bank & treasury
5. Contacts, sales & purchasing
6. Inventory
7. Tax and payroll integrations
8. Financial statements and analytics
9. Audit, settings and administration
