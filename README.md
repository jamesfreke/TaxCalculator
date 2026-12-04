# TaxCalculator

A UK self-employed tax calculator. Anyone can get a quick estimate on the home page. Signed-in users record invoices,
expenses, other income and pension contributions, then run a full calculation for the tax year. That calculation
covers income tax (rest of UK or Scotland), Class 4 NI, student loans and payments on account.

| Layer    | Tech                                                           |
|----------|----------------------------------------------------------------|
| Frontend | Angular 22, Angular Material, Vitest                           |
| API      | ASP.NET Core (.NET 10), FluentValidation, JWT + refresh cookie |
| Data     | SQL Server, Dapper (inline SQL), DbUp migrations               |

## Getting started

Prerequisites: .NET 10 SDK, Node 22.22+, and a local SQL Server default instance (`localhost`, Windows authentication).
The API's connection string is in `src/api/TaxCalculator.Api/appsettings.Development.json`.

```sh
# 1. Create and migrate the database (localhost by default; pass a connection string to use another server)
dotnet run --project src/api/TaxCalculator.Database

# 2. JWT signing key (one-off, stored in your user profile, not the repo). PowerShell; generates a random 64-character key:
$bytes = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($bytes)) --project src/api/TaxCalculator.Api

# 3. Run the API on http://localhost:5231
dotnet run --project src/api/TaxCalculator.Api --launch-profile http

# 4. Run the UI on http://localhost:4200 (proxies /api to the API)
cd src/web/tax-calculator-ui
npm install
npm start
```

## Tests

```sh
dotnet test                                    # unit tests + integration tests (integration uses LocalDB)
cd src/web/tax-calculator-ui && npm test       # Angular tests (Vitest)
```

Each integration test run creates a throwaway `TaxCalculator_Tests_<guid>` database, migrates it with the real
scripts, and drops it at the end. Set `TAXCALCULATOR_TEST_SERVER` to use a server other than LocalDB.

## Layout

```
src/api/TaxCalculator.Api             Controllers, auth, validation filter, rate limiting
src/api/TaxCalculator.Core            Tax engine (pure), services, validators, repository interfaces
src/api/TaxCalculator.Infrastructure  Dapper repositories, password hashing, JWT
src/api/TaxCalculator.Database        DbUp runner + numbered SQL scripts in Scripts/
src/web/tax-calculator-ui             Angular app
tests/TaxCalculator.Core.Tests        Engine, validator and service unit tests
tests/TaxCalculator.IntegrationTests  Repositories and HTTP endpoints against a real database
```

## How it works

- **Tax rules are data.** Rates, bands and thresholds for each tax year live in `dbo.TaxYears`,
  `dbo.IncomeTaxBands` and `dbo.StudentLoanThresholds`. To support a new tax year, add a new numbered script
  (copy `0004_SeedTaxYear2026.sql`). Never edit a script after it has been deployed.
- **The engine is pure.** `TaxCalculationEngine` takes the figures plus a `TaxYearRules` and does no I/O. The
  anonymous estimate and the full calculation use the same engine.
- **The order income is taxed in:** non-savings income, then property, savings and dividends. Savings and dividends
  always use the UK bands, Scottish taxpayers included. Relief-at-source pension contributions extend the basic
  rate band and everything above it.
- **Cash basis:** income counts in the tax year an invoice was *paid*.
- **Validation happens on the server.** FluentValidation runs on every request, and the services check ownership,
  uniqueness and references to other records. The Angular forms repeat the simple rules and show the API's
  field errors next to the matching fields.
- **Auth:** the access token is kept in memory only. The refresh token is an HttpOnly, SameSite=Strict cookie that
  is rotated on every refresh, and reusing an old one revokes all of that user's sessions.

## Not yet supported

Accruals basis, Gift Aid, VAT-registered businesses, receipt uploads, trading loss relief, the mortgage-interest tax
credit for landlords, Marriage Allowance, the High Income Child Benefit Charge, and the pension annual allowance
charge (it is only flagged as a warning).
