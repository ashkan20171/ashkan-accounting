# Ashkan Accounting — Phase 06

## Treasury & Cash Management

### Delivered API
- `GET/POST /api/companies/{companyId}/treasury/bank-accounts`
- `GET/POST /api/companies/{companyId}/treasury/transactions`
- `GET/POST /api/companies/{companyId}/treasury/cheques`
- `PATCH /api/companies/{companyId}/treasury/cheques/{chequeId}/status`

All endpoints require JWT authentication and company membership. Bank-account creation and cheque status transitions require company administrator privileges.

### Accounting integration
Creating a treasury receipt/payment validates the active fiscal year, company, branch, bank account, currency and posting accounts. It creates a **draft** balanced journal entry in the same database transaction as the treasury transaction. The journal must be reviewed and posted through the existing journal workflow; cash operations are not silently posted to the ledger.

### Cheque lifecycle
Supported transitions are intentionally constrained:
- Registered → Deposited / Cancelled / Returned
- Deposited → Cleared / Bounced / Returned
- Bounced → Deposited / Cancelled

### Database
New entities: `BankAccount`, `TreasuryTransaction`, `Cheque`.

Run from Package Manager Console with the API project selected:

```powershell
Add-Migration AddTreasuryAndChequeManagement
Update-Database
```

### Stimulsoft
Initial report templates added:
- `Reports/TreasuryTransactions.mrt`
- `Reports/ChequeRegister.mrt`

These are template shells. Final data-band binding, localization, export and viewer validation remain to be completed against a licensed Stimulsoft runtime.

### Important limitations
- Bank reconciliation and statement import are not included yet.
- Transfer between two bank accounts requires a dedicated two-sided transfer workflow and is not represented by the single-account receipt/payment endpoint.
- No payment gateway or external bank integration is configured.
- Build, migration and integration tests must be run in the target Visual Studio/.NET environment before production use.
