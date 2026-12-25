# Ashkan Accounting — Phase 13: Fixed Assets

## Included
- Company-scoped asset categories and fixed asset register.
- Asset metadata: acquisition/start dates, acquisition cost, residual value, useful life, location, custodian and currency.
- Straight-line and declining-balance depreciation calculation.
- Period-level depreciation rows with unique asset/period guard and accumulated/book values.
- Transfer, disposal and sale event recording.
- Asset card endpoint with events and depreciation history.
- React workspace entry in Persian and English.
- Stimulsoft starter templates: FixedAssetRegister, AssetCard, DepreciationSchedule, AssetDisposalRegister.

## API
Base route: `/api/companies/{companyId}/fixed-assets`
- `GET/POST categories`
- `GET/POST` (asset register)
- `POST depreciation/calculate`
- `GET depreciation?periodCode=...`
- `POST {assetId}/events`
- `GET {assetId}/card`

Depreciation methods: `1=StraightLine`, `2=DecliningBalance`.
Asset event kinds: `2=Transfer`, `4=Disposal`, `5=Sale`.
Depreciation calculation is a configurable operational estimate, not a jurisdiction-specific tax calculation.

## Database migration
Package Manager Console:
```powershell
Add-Migration AddFixedAssetManagement
Update-Database
```
CLI:
```bash
dotnet ef migrations add AddFixedAssetManagement --project src/Ashkan.Accounting.Api
dotnet ef database update --project src/Ashkan.Accounting.Api
```

## Important limitations
- The depreciation calculation uses period months and configured useful life/rate. It does not yet prorate by exact daily convention, process impairment/revaluation, or generate accounting journal entries.
- Sale/disposal events update asset status and record event details; gain/loss and proceeds accounting are not yet posted to the ledger.
- Stimulsoft `.mrt` files are starter placeholders; finish layout and bind them to API datasets in Stimulsoft Designer before production use.
- No .NET build, SQL Server migration, API integration test or frontend dependency build was run. ZIP integrity and source-level checks only.
