# Porting Notes — JavaFX/Java 25 → C# .NET 8 WPF

## Decisions

1. **UI: WPF, not WinUI 3.** WPF (`net8.0-windows`, `UseWPF=true`) builds with the
   .NET SDK alone and keeps view-model testing straightforward. WinUI 3 requires
   the Windows App SDK, packaged MSIX/self-contained deployment, and has weaker
   headless CI support; the XAML layout can be migrated later with minimal
   view-model changes because UI logic lives in the `ViewModels` project folder.
2. **Data: `Microsoft.Data.Sqlite` 8.x.** Same SQLite engine and SQL dialect as
   `sqlite-jdbc`; `VACUUM INTO`, `PRAGMA integrity_check`, WAL and busy timeouts
   map directly.
3. **Money: `decimal` with scale 2, `MidpointRounding.AwayFromZero`** (the Java
   code used `BigDecimal` + `HALF_UP`; AwayFromZero on positive currency amounts
   matches the same cent behavior).
4. **Architecture kept layered:** Core (no dependencies) → Data → Services →
   WPF. The Java `store/**` in-memory singletons were replaced by repository
   calls; services operate on the database inside explicit transactions, which
   removes the Java snapshot-`saveAll()` god-class issue flagged in the review.
5. **Tests: xUnit** instead of JUnit 5; core services are constructible without
   the UI, mirroring `AuthenticatedTestSession` / temp-DB isolation.

## Java → C# mapping

| Java (original) | C# (this port) |
|---|---|
| `com.karosmart.repository.Database` | `Data.Database` |
| `repository/migration/MigrationV*.java` | `Data.Migrations.SchemaMigrations` (ordered list with checksums) |
| `repository/PersistenceService` (snapshot façade) | per-entity repositories (`UserAccountRepository`, `StudentRepository`, …) |
| `service/auth/PasswordHasher` | `Core.Security.PasswordHasher` (`Rfc2898DeriveBytes`) |
| `util/IntegrityKey` | `Core.Security.IntegrityKey` (`HMACSHA256`) |
| `util/CredentialCrypto` | `Core.Security.CredentialCrypto` (`AesGcm`) |
| `util/RoleGuard` | `Services.RoleGuard` (static, reads `CurrentSession`) |
| `accounting/DoubleEntryEngine` | `Services.Accounting.DoubleEntryEngine` |
| `accounting/ReceiptAllocationEngine` | `Services.Accounting.ReceiptAllocationEngine` |
| `service/payroll/PayrollCalculationEngine` | `Services.Payroll.PayrollCalculationEngine` |
| `service/finance/BackupService` | `Services.BackupService` |
| `ui/**` JavaFX views + `store/**` FX collections | `Wpf.Views` (XAML) + `Wpf.ViewModels` + observable collections |
| `service/sync/SyncEngine` | `Services.Features.SyncEngineStub` (deferred) |
| `service/sms/SmsGatewayClient` | `Services.Features.SmsGatewayStub` (deferred) |
| `update/*` GitHub updater | `Services.Features.UpdateServiceStub`; fixes from review: parse the
  published `checksums.txt` asset and compare per filename before download |
| `service/procurement/*` | `Services.Features.ProcurementStub` (deferred) |

## Schema map (legacy Java table → this port)

`users` → `user_accounts`; `students` → `students`; `fee_structures(+_items)` →
`fee_structures(+_items)`; `voteheads` → `voteheads`; `receipts(+_lines)` →
`receipts(+_lines)`; `transactions` → `financial_transactions`; `ledger_entries` →
`ledger_entries`; `payment_vouchers`, `lpos`, `invoices`, `imprests`,
`commitments`, `creditors` → same names; `employees`, `payroll_runs`,
`payroll_items`, `statutory_config` → same names; `audit_log` → `audit_log`;
`school_settings` → `school_settings`.

## Feature coverage status

| Module | Status |
|---|---|
| Auth, roles, lockout, audit security events | Ported with tests |
| Double-entry engine, balanced journals, hash chain | Ported with tests |
| Receipt allocation engine | Ported with tests |
| Student registry, fee structures, balances | Ported (basic CRUD; advanced import review dialogs deferred) |
| Receipt capture and numbering | Ported; CSV/PDF receipt printing deferred |
| Payroll statutory engine, runs, reversal | Calculation ported with tests; full payroll UI deferred |
| Trial balance / cashbook / ageing, CSV export | Ported |
| Backup / restore with integrity check | Ported with tests |
| Procurement, tenders, contracts | Stub |
| Bank reconciliation / statement import | Stub |
| SMS gateway | Stub (no persisted credentials) |
| Remote sync (Postgres/MySQL/MariaDB) | Stub |
| Auto-updater | Stub (checksum-file design noted) |
| Academic calendar rollover, recycle bin, clean-data review | Stub/deferred |
| PDF reports and receipts | Deferred (use CSV; PdfSharp/Q#Portable.Pdf later) |

## Build notes for CI

- `dotnet test` runs on Linux runners too for Core/Data/Services/Tests; the WPF
  project only builds on Windows (`net8.0-windows`). Split the CI matrix:
  unit tests on ubuntu, packaging on windows-latest.
- No committed backup trees, no binary secrets; `.gitignore` should exclude
  `bin/`, `obj/`, `*.db`, `*.db-wal`, `*.db-shm`, `backups/`.
