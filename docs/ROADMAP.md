# Product roadmap

1. **Foundation (current):** solution structure, API/EF foundation, responsive bilingual dashboard shell.
2. **Identity & company setup:** secure authentication, roles/permissions, company profile, fiscal years, localization and preference persistence.
3. **Accounting core:** chart of accounts, journal entry workflow, balanced posting, general/subsidiary ledgers and trial balance.
4. **Treasury:** cash/bank accounts, receipts, payments, transfers and cheque lifecycle.
5. **Business documents:** contacts, sales/purchase invoices, returns and document numbering.
6. **Inventory:** warehouses, stock movements, costing policy and stock valuation.
7. **Reports:** balance sheet, income statement, cash flow, audit reports, Excel/PDF export and print layouts.
8. **Hardening:** integration/e2e tests, security review, performance, backups, observability and deployment.

Every phase should finish with runnable code, migration instructions, tests and a versioned ZIP handoff. No financial operation should be labelled production-ready until it is backed by server-side rules and database transactions.


## Phase 2 completed in source
Identity foundation, JWT/refresh token flow, company memberships, company endpoints, and bilingual React authentication UI. See `PHASE-2-DELIVERY.md`.

## Phase 3 — Company, branches, fiscal years & reporting
Delivered: company settings, branch endpoints, fiscal-year lifecycle, Stimulsoft React viewer foundation.

## Phase 4 — Chart of accounts and accounting core


## Delivered: Phase 15 — Project & Cost Accounting\nProject and cost-center registries, journal-line dimensions, profitability/activity APIs, and Stimulsoft starter report shells.\n

## Delivered: Phase 16 — Operational Project & Cost-Center Integration
Dimensions now propagate through invoice, treasury and inventory journal generation; payroll runs and fixed assets retain dimension metadata.\n

## Delivered: Phase 17 — Cash Flow Forecasting
Opening cash positions, probability-weighted planned flows, invoice-driven forecasts, scenarios and liquidity shortfall indicators.
\n- [x] Phase 21 — Workflow SLA, due-soon warnings, escalation and performance reporting.\n- [ ] Phase 22 — Payment execution lifecycle, bank reconciliation and external notification providers.

- [x] Phase 22 — Payment lifecycle, execution controls and bank reconciliation.\n- [ ] Phase 23 — Bank statement file import (CSV/XLSX), reconciliation tolerances, split matching and bank-feed adapters.

- [x] Phase 23 — CSV/XLSX bank import, heuristic match suggestions and grouped reconciliation.\n- [ ] Phase 24 — Bank feeds, import batch audit, split allocation and advanced reconciliation controls.

\n## Phase 24\nAdvanced bank reconciliation: import batch history foundation, partial allocation entity/API, reconciliation period balance controls, and Stimulsoft starter templates. See `docs/PHASE-24-DELIVERY.md`.

## Phase 25 completed — Treasury automatic-accounting foundation
- Bank fee, FX gain/loss and reconciliation-adjustment event register.
- Idempotent source references and balanced draft journal creation.
- Existing workflow approval remains mandatory before ledger posting.
- Next: rule-based account mapping, reviewed FX valuation engine, statement-line fee detection and suspense-account automation.
