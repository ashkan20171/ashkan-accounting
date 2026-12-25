# Phase 06 test checklist

- [ ] Member can list company bank accounts; non-member receives 404.
- [ ] Non-admin cannot create bank account or change cheque status.
- [ ] Duplicate bank account number is rejected per company.
- [ ] Bank account ledger mapping must be active, posting-enabled and Asset type.
- [ ] Treasury date must fall within the active, open fiscal year.
- [ ] Bank operation must reference an active bank account in the same company.
- [ ] Currency must match the selected bank account.
- [ ] Counter-account must be active, posting-enabled and in the same company.
- [ ] Receipt creates a balanced Draft journal: debit bank, credit counter-account.
- [ ] Payment creates a balanced Draft journal: debit counter-account, credit bank.
- [ ] Treasury transaction and journal are persisted atomically.
- [ ] Cheque number is unique per company and direction.
- [ ] Invalid cheque status transitions are rejected.
- [ ] SQL Server migration applies and rolls back cleanly in a disposable test database.
