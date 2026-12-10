# Porting Notes — JavaFX/Java 25 → C# .NET 8 WPF

## Decisions

1. **UI: WPF, not WinUI 3.** WPF (`net8.0-windows`, `UseWPF=true`) builds with the
   .NET SDK alone and keeps view-model testing straightforward. WinUI 3 requires
   the Windows App SDK, packaged MSIX/self-contained deployment, and has weaker
   headless CI support; the XAML layout can be migrated later with minimal
   view-model changes because UI logic lives in `ViewModels/`.
2. **Data: `Microsoft.Data.Sqlite` 8.0.10.** Same SQLite engine and SQL dialect as
   `sqlite-jdbc`; `VACUUM INTO`, `PRAGMA integrity_check`, WAL and busy timeouts map directly.
3. **Money: `decimal` with scale 2, `MidpointRounding.AwayFromZero`** (the Java code used
   `BigDecimal` + `HALF_UP`; AwayFromZero on positive currency amounts matches the cent behavior).
4. **Layered architecture:** Core (no dependencies) → Data → Services → WPF. The Java `store/**`
   in-memory singletons and the `PersistenceService` god façade were replaced by per-entity
   repositories invoked from an explicit composition root (`AppServices`); every privileged
   operation enters through a service that calls `RoleGuard` before touching a repository.
5. **Tests: xUnit 2.9.2** instead of JUnit 5; services are constructible without the UI, with a
   temp data directory per test class (`TestDb.Initialize` / `Dispose` cleanup).
6. **Schema migrations:** M1–M8 checksummed and append-only in `SchemaMigrations.cs`; new changes
   add a higher migration instead of editing existing SQL (addresses Java review M3).

## Java review findings and what this port changed

| Finding (see `JAVA_SOURCE_REVIEW.md`) | Mitigation in this port |
|---|---|
| H1 updater skipped checksum verification | `UpdateCheckerService` reads only release metadata; future download stage must verify a published checksum file before launch (queued) |
| H2 RoleGuard gaps on payroll/vouchers/procurement/banking | Each service method calls the matching `Require…` guard before writes; tests assert denial for Viewer |
| H3 `PersistenceService` 3,355-line god class | Split into 17+ repositories and focused services |
| H4 plaintext secrets and database-at-rest | Credentials encrypted AES-GCM; password hashing PBKDF2 600k iterations; DB-file-at-rest encryption queued (SQLCipher/`sqlite3_key`) |
| H5 committed runtime artifacts | Repository ignores `bin/obj/*.db/backups`; no backup folders committed |
| M2 unused DB drivers (Postgres/MySQL/MariaDB) | Removed; SQLite-only (remote sync deferred behind an interface) |
| M9 JDK 25 toolchain | .NET 8 LTS SDK; deterministic `dotnet build` on Windows CI |

## Java → C# mapping (expanded)

| Java source | C# target |
|---|---|
| `repository/Database.java` | `Data/Database.cs` |
| `repository/migration/MigrationV*.java` (33 files) | `Data/Migrations/SchemaMigrations.cs` (M1–M8 consolidated) |
| `repository/PersistenceService.java` | per-entity repositories under `Data/Repositories/` |
| `service/auth/PasswordHasher.java`, `AuthenticationService.java` | `Services/Auth/PasswordHasher.cs`, `AuthenticationService.cs` |
| `util/RoleGuard.java` | `Services/RoleGuard.cs` |
| `accounting/DoubleEntryEngine.java`, `ReceiptAllocationEngine.java` | `Services/Accounting/DoubleEntryEngine.cs`, `Services/Receipt/ReceiptAllocationEngine.cs` |
| `service/fee/*` (calculation, allocation, arrears, templates) | `Services/Fees/FeeService.cs` |
| `service/finance/BankReconciliationService.java`, `BankStatementImportService.java`, `BankStatementMatcher.java` | `Services/Banking/BankReconciliationService.cs` |
| `service/finance/BudgetService.java`, `FiscalYearService.java`, `FinancialConstraintService.java` | `Services/Budget/BudgetService.cs` |
| `service/procurement/*` (Supplier, Request, Tender, Bid, Award, Contract) | `Services/Procurement/*` |
| `service/voucher/PaymentVoucherService.java` | `Services/Vouchers/VoucherService.cs` |
| `service/payroll/PayrollService.java`, `PayrollCalculationEngine.java`, `EmployeeService.java` | `Services/Payroll/*` |
| `service/school/AcademicCalendarService.java` | `Services/School/AcademicCalendarService.cs` |
| `service/importer/StudentImportService.java` | `Services/Import/StudentImportService.cs` |
| `service/sms/SmsGatewayClient.java` | `Services/Sms/SmsGatewayService.cs` |
| `service/sync/SyncEngine.java` | `Services/Sync/SnapshotSyncService.cs` |
| `service/setup/SystemResetService.java` | `Services/SystemResetService.cs` |
| `update/*` | `Services/Updates/UpdateCheckerService.cs` (metadata only) |
| `util/CredentialCrypto.java`, `IntegrityKey.java`, `NumberGenerator.java`, `CurrencyUtil.java` | `Core/Security/*`, `Core/Money/*` |
| `ui/**` JavaFX views + `store/**` FX collections | `Wpf/Views` (XAML) + `Wpf/ViewModels` + observable collections |

## Schema map (legacy Java table → this port)

`users` → `user_accounts`; `students`, `receipts(+_lines)`, `voteheads` unchanged;
`fee_structures(+_items)` unchanged; `transactions` → `financial_transactions`;
`ledger_entries` unchanged; `payment_vouchers`, `lpos`, `invoices`, `imprests`,
`commitments`, `creditors` unchanged; `employees`, `payroll_runs`, `payroll_items`,
`statutory_config` unchanged; `audit_log` unchanged; new port tables: `fee_student_ledger`,
`suppliers`, `procurement_requests`, `tenders`, `tender_bids`, `contracts`,
`bank_statement_entries`, `reconciliation_periods`, `budget_lines`, `fiscal_years`,
`school_terms`, `school_events`, `assets`, `recycle_bin`, `import_batches`.

## Feature coverage status

| Module | Status |
|---|---|
| Auth, roles, lockout, audit security events | Ported with tests |
| Double-entry engine, balanced journals, keyed hash chain | Ported with tests |
| Receipt allocation, reversal, numbering | Ported with tests |
| Student registry, fee charging, dues/ledger | Ported with tests |
| Fee structure list and charge rules | Core ported; visual multi-year matrix editor queued |
| Receipt capture and numbering | Ported; print template deferred |
| Payroll calculation, statutory bands, runs, reversal | Calculation ported with tests; full payroll run UI queued |
| Employee master data | Ported with tests |
| Procurement: requests, suppliers, tenders, bids, awards | Ported with tests; separate contract screen + accounting journals queued |
| Vouchers: draft → approval → posting, creditors, commitments | Ported with tests |
| Budget lines and period totals, voucher over-budget block | Ported; actuals import from bank queued |
| Bank statements CSV import, matching, variance lock/block | Ported with tests; PDF/OCR parser queued |
| Academic calendar, term rollover, form promotion | Ported with tests |
| Recycle bin soft-delete / JSON snapshot restore / admin purge | Ported with tests |
| Student CSV importer with validation report | Core ported; review grid UI queued |
| LAN SMS gateway (AES-GCM credentials, JSON HTTP) | Core ported; inbound reply parser queued |
| Local snapshot sync with integrity check | Ported; remote transport queued |
| Release metadata check (no auto download) | Ported; checksum-verified downloader queued |
| Trial balance / cashbook / ageing summaries | Core ported; file export queued |
| Backup / restore with integrity check | Ported with tests |
| Reports to PDF/XLSX, receipt print templates, OCR statements | Deferred (candidates below) |
| Asset register UI, tender scoring worksheet, clean-data review | Deferred (tables/core ready where listed) |

## Deferred implementation candidates (library choices)

| Need | Recommended package | Notes |
|---|---|---|
| PDF reports, voucher/receipt printing | `QuestPDF` 2024.x | Layout-only engine; permissive community license; replaces `PdfExportService` + `PDFBox` |
| Excel/CSV workbook exports | `ClosedXML` | Replaces Apache POI `poi-ooxml`; `SpreadsheetExportService` rows already modeled |
| Scanned statement OCR | `PdfPig` (text extraction) + `TesseractOCR` .NET wrapper for images | Keep Java review M4: parse locally, never upload statements |
| Database-at-rest encryption | `SQLitePCLRaw` bundle with `sqlite3_key` (SQLCipher) | Guard behind a setting; keep plaintext fallback for portable mode |
| Auto-installer verification | `Octokit` for release assets; verify SHA-256 asset list before launch; never run installers without signature check | Mirrors Java review H1 remediation |
| Packaging | `dotnet publish` single-file self-contained + Inno Setup (`iscc`) | Matches Java `jpackage` + Inno flow; Windows CI job |

## Build notes for CI

- `.github/workflows/build.yml` runs on `windows-latest`: `dotnet restore` → `dotnet build -c Release`
  → `dotnet test`. WPF projects cannot build on Linux runners (`net8.0-windows`); keep CI on Windows.
- `.gitignore` excludes `bin/`, `obj/`, `*.db`, `*.db-wal`, `*.db-shm`, backups, and local key files.
- No secrets are committed; the GitHub PAT used from a developer machine must never be stored in
  `.git/config` — use an external credential helper or one-shot push URL.
