# Phase 17 — Cash Flow Forecasting & Liquidity Planning

## Delivered
- Company-scoped opening cash positions by currency and as-of date.
- Manual planned cash inflow/outflow register with expected date, amount, probability, scenario, optional project and cost center.
- Forecast horizon from 7 to 365 days.
- Base, optimistic and pessimistic scenarios.
- Forecast incorporates open issued/partially-paid sales and purchase invoices, net of settlements, using due dates (overdue items are shifted to the next day).
- Daily projected closing cash, total inflows/outflows, net cash flow and minimum projected balance date.
- Negative-balance warning data in API and a bilingual React workspace.
- Three Stimulsoft report starter templates.

## API
Base route: `/api/companies/{companyId}/cash-flow`

| Method | Route | Description |
|---|---|---|
| GET | `/opening-balances` | List opening cash positions |
| POST | `/opening-balances` | Create/update position for currency and as-of date |
| GET | `/items?from=&to=` | List planned cash flows |
| POST | `/items` | Add planned inflow/outflow |
| DELETE | `/items/{itemId}` | Remove a planned item |
| GET | `/forecast?asOf=&horizonDays=90&scenario=1&currencyCode=IRR` | Generate forecast |

Scenario values: `1=Base`, `2=Optimistic`, `3=Pessimistic`. Direction values: `1=Inflow`, `2=Outflow`.

## Forecast methodology and assumptions
- The opening cash amount is the latest saved opening balance for each currency on or before the `asOf` date. It must be entered and reconciled by the finance team; this module does not derive a bank balance from the ledger.
- Planned cash-flow items are probability-weighted. Optimistic scenario assumes planned inflows at 100% and planned outflows at their probability; pessimistic assumes planned inflows at their probability and planned outflows at 100%; base uses stored probabilities.
- Outstanding sales invoices are treated as expected inflows at 85% in base, 100% optimistic and 60% pessimistic. Purchase invoices are expected outflows at 100%.
- Sales returns are outflows; purchase returns are inflows.
- Overdue open invoices are projected for the day after the as-of date.
- Currency totals are never converted or added across currencies.
- Forecast is a planning estimate, not bank reconciliation, statutory cash-flow statement or guarantee of collection/payment. No FX translation, recurring payment engine, bank feed or machine-learning prediction is included.

## Migration (Visual Studio Package Manager Console)
```powershell
Add-Migration AddCashFlowForecasting
Update-Database
```
Use `Ashkan.Accounting.Api` as Default project and Startup project.

## Stimulsoft templates
- `CashFlowForecast.mrt`
- `LiquidityShortfallAlert.mrt`
- `CashFlowScenarioComparison.mrt`

These are starter shells and require data binding, layout and localization in Stimulsoft Designer.

## Verification
Static source/config checks and ZIP integrity are performed. The environment does not provide the .NET SDK, so no .NET build, SQL Server migration, API integration tests or Vite production build were run.
