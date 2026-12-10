# KaroSmart — Review of the Reference Java Source (`HesabuDeskPro-main(1).zip`)

**Scope:** static review of the uploaded archive `HesabuDeskPro-main(1).zip` (branch `main`,
commit `455ea5a` lineage), followed by a coverage matrix against the .NET 8 / WPF rewrite in
this repository. No build was executed for this review: the analysis is based on source text,
the Maven POM, the GitHub Actions workflow, and the bundled documentation.

**Review date:** 2026-12-11 · **Reviewer:** port engineering pass · **Target port:** `KaroSmart` (.NET 8, WPF, SQLite)

---

## 1. Inventory at a glance

| Measure | Value |
|---|---|
| Main Java files | 286 |
| Main source lines | 53,408 |
| Test Java files | 65 |
| Test source lines | 12,269 |
| `@Test` methods | 466 |
| Numbered SQLite migrations | 33 (`MigrationV1` … `MigrationV34`, with a V21 numbering gap) |
| Maven dependencies | JavaFX 21.0.6, sqlite-jdbc, HikariCP, POI-ooxml, PDFBox, PostgreSQL, MySQL, MariaDB, Ikonli icons, SLF4J/Log4J bridge |
| Build target | `maven.compiler.release = 25`; JavaFX platform `win` |
| CI | `.github/workflows/installer.yml` — test → jlink runtime → jpackage image → Inno Setup EXE + portable ZIP → SHA-256 checksums → GitHub Release on `main` |
| Documentation | `README.md`, `INSTALLATION.md`, `DEPLOYMENT.md`, `PORTABLE.md`, `RELEASE.md`, `newdev.md`, `payroll.md`, `usecase.md`, `v2.md`, `docs/USER_GUIDE.md`, `docs/DEVELOPER_HANDOVER.md`, `docs/diagram.svg`, `docs/web/` site |

### Largest main-source files (hotspots)

| Lines | File | Concern |
|---:|---|---|
| 3,355 | `repository/PersistenceService.java` | Central save-all persistence god class |
| 1,946 | `ui/reports/ReportsView.java` | UI god-view, logic mixed with controls |
| 1,105 | `ui/settings/SettingsView.java` | Settings screen mixes security, SMS, sync, updater, backups |
| 1,100 | `service/importer/FeesBalanceImportService.java` | Import rules and persistence intertwined |
| 1,079 | `ui/vouchers/VoucherView.java` | Voucher workflow + rendering + validation |
| 992 | `service/export/PdfExportService.java` | PDFBox layout logic inline |
| 989 | `ui/students/StudentView.java` | Student registry screen |
| 892 | `repository/Database.java` | Connection pool, pragmas, migration runner |
| 760 | `service/report/ReportService.java` | Aggregations for every report |
| 701 | `ui/procurement/TenderView.java` | Tender board with bids and evaluation |

### Layer map (Java packages → C# target)

| Java layer | Packages | C# project |
|---|---|---|
| Domain | `model/**`, `enums/**` | `src/KaroSmart.Core` |
| Storage | `repository/**`, `repository/migration/**`, `store/**` | `src/KaroSmart.Data` |
| Business rules | `service/**`, `accounting/**`, `validation/**`, `util/**` | `src/KaroSmart.Services` |
| Presentation | `ui/**`, `style/**` | `src/KaroSmart.Wpf` |
| Tests | `src/test/java/**` | `tests/KaroSmart.Tests` |

---

## 2. Architecture observed

- **Boot:** `Launcher` → `MainApp` / `MainApplication`; `AppBootstrap` runs migrations and seeds data; `AppConfig` holds the mutable "current user" and school profile as globals.
- **Persistence:** SQLite (`sqlite-jdbc`) behind HikariCP; 33 versioned migrations plus `PersistenceService` save-all over 19 `Store` singletons; WAL plus an explicit checkpoint before file backups.
- **Accounting:** `accounting/DoubleEntryEngine` enforces balanced journals; `ReceiptAllocationEngine` walks advance → arrears → current term; ledger rows carry a hash chain; receipts carry their own integrity hash.
- **Security:** PBKDF2 password hashing; role guard (`util/RoleGuard`) used by many, but not all, write paths; AES credential crypto for remote connection strings; an HMAC/SHA integrity key file.
- **Modules present:** students & imports, fee structures & allocations, receipts & payments, payroll (statutory bands), vouchers & creditors/commitments, tenders/procurement/contracts, bank reconciliation V2, budgets & fiscal years, fixed assets, academic calendar & term rollover, recycle bin, SMS gateway (LAN Android app), local/remote sync, GitHub updater with checksum verification, PDF/CSV/XLSX exports, OCR helper for bank slips.

---

## 3. Findings, severity-ranked

### High

**H1 — Updater checksum pipeline must stay verified end to end.**
`update/UpdateService.java`, `GitHubApiClient.java`, `DownloadManager.java`, `VersionComparator.java` implement redirect-following download plus size/SHA-256 comparison against the release digest before launch; `RELEASE.md` and `DEPLOYMENT.md` repeat "never launch an unverified installer". Risk: GitHub's release asset JSON does not itself carry a digest; if a future refactor compares against the uploaded file only, a tampered/missing-asset release could be offered. **Port treatment:** the C# `UpdateCheckerService` only reads the latest-release metadata and reports a newer version; it never downloads or executes an installer. Automatic installation remains a documented deferred module (`docs/PORTING_NOTES.md`).

**H2 — Role coverage gaps on finance write paths.**
`RoleGuard` protects authentication and several services, but payroll posting, voucher approval/posting, procurement approval, and bank reconciliation locking rely on caller discipline in several UI-driven flows. **Port treatment:** every privileged service method in the C# port calls `RoleGuard.RequireFinanceAdmin()`, `RequireAdministrator()`, or `RequireDataEntry()` before mutation, including voucher approval, payroll post/reverse, procurement submit/approve, reconciliation lock, and backup restore.

**H3 — `PersistenceService` (3,355 lines) is a save-all bottleneck.**
A single central class flushes every store on each edit; transactions span unrelated aggregates and failure modes are mixed. **Port treatment:** repositories execute one `Database.Write` transaction per aggregate operation; cross-aggregate business flows (receipt capture, payroll post, voucher post) post through `DoubleEntryEngine` within a single engine call.

**H4 — Secrets and data at rest are plaintext.**
The SQLite database and `.db` backups are unencrypted; SMS gateway credentials and (where configured) remote DB credentials are stored in `Preferences`/connection strings. `CredentialCrypto` (AES-GCM) exists for connection strings but not the database file. **Port treatment:** AES-GCM `CredentialCrypto` protects integration secrets; PBKDF2-derived install key file; the DB file remains plaintext (P1 item: optional SQLCipher/encrypted-file passphrase integration). Operators are directed to back up to an encrypted folder and set `KAROSMART_MASTER_KEY`.

**H5 — Runtime artifacts committed to the source tree.**
The archive contains `.logout-backup-20261208-173327/` (4 files) and `scripts/backup/*.sh` one-off patch scripts; `*.db`/`backups/`/`exports/` are ignored but runtime snapshots were evidently captured in the working copy. **Port treatment:** the C# `.gitignore` excludes `bin/`, `obj/`, `*.db`, `-wal`, `-shm`, `backups/`, `exports/`, and user-data folders; backups are produced only at runtime under `%APPDATA%\KaroSmart\backups`.

### Medium

**M1 — Large UI god-views.**
Reports (1,946), Settings (1,105), Vouchers (1,079), Tenders (701), Employee (666) and import-review dialogs mix layout, validation, persistence calls, and export logic. **Port treatment:** WPF code-behind is thin; view-models call services; services own validation and audit.

**M2 — Unused multi-database drivers.**
POM declares PostgreSQL, MySQL and MariaDB connectors although the app ships SQLite-only; they enlarge the shaded image and increase CVE surface. **Port treatment:** the C# solution references only `Microsoft.Data.Sqlite` 8.0.10; remote server sync remains a documented seam, not a bundled driver.

**M3 — Migration hygiene.**
33 numbered migrations with a V21 gap; backfill migrations (`V18`, `V22`, `V28`, `V31`) rewrite historical data; no down-migrations; checksums are not enforced on existing records. **Port treatment:** `SchemaMigrations` records SHA-256 of each applied SQL and never reruns a version; future changes append new migrations only.

**M4 — Heavy document-generation surface.**
PDFBox PDF rendering (992 lines), POI XLSX export, and Tesseract OCR for bank slips couple the app to native/narrow libraries; the OCR path requires a native binary on Windows. **Port treatment:** CSV/UTF-8-BOM export implemented now; PDF rendering, XLSX writer, and OCR parser are listed in `docs/PORTING_NOTES.md` with the replacement library candidates (QuestPDF, ClosedXML, OpticalCharacterRecognition).

**M5 — Financial constraint enforcement (budget blocks) is policy-heavy and undertested at the UI boundary.**
`FinancialConstraintServiceTest` has 36 cases, but the UI still allows drafts past budget; blocking happens on post. **Port treatment:** `BudgetService` exposes allocated vs actual variance; voucher posting checks available budget and surfaces the over-budget amount as an error.

**M6 — Bank reconciliation anomalies (unpresented cheques, direct debits/credits, M-Pesa clearing lag) rely on manually raised journal entries.**
`BankReconciliationService` V2 records them but helper automation is limited. **Port treatment:** C# implements CSV statement import, amount/date matching, clearing flags, period lock with variance check; the three anomaly journal generators are queued.

**M7 — Tests share static application state.**
Several tests depend on `AppConfig` current user and file paths; isolation tests (`TestDatabaseIsolationTest`, `SqliteMemoryIsolationTest`, `DatabaseConnectionLifecycleTest`) guard the seam. **Port treatment:** xUnit classes get a temp `KAROSMART_DATA_DIR` per test class via `TestDb`, and roles are signed in/out explicitly.

**M8 — No LICENSE file in the archive.**
Only third-party library terms and proprietary release notes exist; reuse rights are unclear. **Port treatment:** this repository carries an MIT `LICENSE` file.

**M9 — Compile target JDK 25 while end-user installers bundle a private runtime.**
`jpackage` images bundle the runtime, but developer instructions require JDK 25/`jlink`; contributors on LTS builds hit toolchain friction. **Port treatment:** the C# solution targets `net8.0` (LTS SDK) for both libraries and the WPF executable.

### Low

**L1 — `store/**` layer (19 classes) duplicates repository responsibilities** (caching, observable lists) and is hard to test headlessly → replaced by stateless repositories.

**L2 — Kenyan statutory bands and English labels are hard-coded**; no localization or multi-currency config despite `CurrencyUtil` and `CurrencyConfig`. → `Currency` value type centralizes KES scale 2; per-school rates remain configurable.

**L3 — Duplicated icon assets** (`icon.ico` in three resource folders, `icon.png`, `splashScreen.png`). → single-assets policy in `docs/ARCHITECTURE.md`.

**L4 — Naming drift:** Maven package `com.schaccs`, product name `HesabuDeskPro`, data folder `.hesabudeskpro`, legacy DB name `schaccs.db`. → single canonical name `KaroSmart`, folder `.karosmart`, database `karosmart.db`.

**L5 — Concurrency:** `SqliteConcurrentWriteTest` exists; writes are serialized in the port by the `Database` lock plus `busy_timeout=5000` and WAL.

**L6 — `MailMergeEngine`, `DisasterRecoveryEngine`, clean-data codec and recycle bin work well but lack standalone design notes** → summarized in `docs/MODULE_MAPPING.md`.

---

## 4. Module coverage matrix (Java → C# port)

Legend: **I** implemented · **P** partial / simplified · **D** documented stub / queued.

| Java module | Key classes | C# location | Status |
|---|---|---|---|
| Authentication / users | `AuthenticationService`, `PasswordHasher`, `UserAccountRepository` | `Services/AuthService`, `Data/Repositories/UserAccountRepository`, `Wpf/UsersView` | **I** |
| Students registry | `StudentService`, `StudentStore`, `StudentView`, validators | `Services/StudentService`, `StudentRepository`, `StudentsView` | **I** |
| Student CSV/XLSX import | `StudentImportService`, review dialogs | `Services/Import/StudentImportService` (CSV) | **P** (XLSX queued) |
| Fee structures | `FeeStructureStore`, `FeeStructureView`, templates | `Fees/FeeService`, `FeeStructureRepository`, `FeesView` | **I** (template clone P) |
| Fee calculation / charges | `FeeCalculationService`, arrears | `Fees/FeeService.ChargeAnnualFees`, `StudentLedgerRepository` | **P** (sibling discount factor queued) |
| Receipting & allocation | `ReceiptService`, `ReceiptAllocationEngine`, numbering | `ReceiptService`, `ReceiptAllocationEngine` | **I** |
| Double-entry ledger | `DoubleEntryEngine`, `LedgerStore`, hash chain | `Accounting/DoubleEntryEngine`, `LedgerRepository` | **I** |
| Reports (TB, cashbook, balances, ageing) | `ReportService`, `ReportsView`, exporters | `ReportService`, `ReportsView`, CSV export | **P** (PDF/XLSX queued) |
| Payroll calculations | `PayrollCalculationEngine`, statutory config | `Payroll/PayrollCalculationEngine`, `PayrollService` | **I** |
| Payroll runs & posting | `PayrollService`, accounting integration | `PayrollService.Generate/Approve/Post/Reverse` | **I** |
| Employees | `EmployeeService`, `EmployeeView` | `Payroll/EmployeeService`, `EmployeesView` | **I** |
| Vouchers / creditors / commitments | `PaymentVoucherService`, `VoucherStore` | `Vouchers/VoucherService`, `VoucherRepository`, `VouchersView` | **I** (LPO/imprest records P) |
| Procurement requests & approvals | `ProcurementService`, store | `Procurement/ProcurementService`, `ProcurementRepository`, `ProcurementView` | **I** |
| Suppliers | `SupplierService` | `Procurement/SupplierService` | **I** |
| Tenders, bids, evaluation, award | `TenderService`, `TenderView` | `Procurement/TenderService`, `TenderRepository` | **P** (scoring worksheets queued) |
| Contracts & milestones | `ContractService` | `Procurement/ContractService`, `ContractRepository` | **P** (payment schedule queued) |
| Bank statements & reconciliation | `BankReconciliationService`, matcher, CSV/PDF parser | `Banking/BankReconciliationService`, `BankingView` | **P** (PDF parser, anomaly journals queued) |
| Budgets & fiscal years | `BudgetService`, `FiscalYearService`, constraints | `Budget/BudgetService`, `Budget/FiscalYearService` | **P** (hard block policy queued) |
| Fixed assets & depreciation | `FixedAssetView`, depreciation schedule | `Data/Repositories/AssetRepository` + tables | **P** (register screen queued) |
| Academic calendar & rollover | `AcademicCalendarService`, `CalendarView` | `School/AcademicCalendarService`, `CalendarView` | **P** (class-promotion regex parity kept) |
| Recycle bin | `RecycleBinStore`, `RecycleBinView` | `RecycleBinService`, `RecycleBinView` | **I** |
| SMS gateway | `SmsGatewayClient`, `SmsParser`, `SmsView` | `Sms/SmsGatewayService` (HTTP JSON, encrypted settings) | **P** (parse-inbound queued) |
| Local/remote sync | `SyncEngine`, `SyncReportService`, `SyncStatusView` | `Sync/SnapshotSyncService` (local snapshot export/import) | **P** (remote provider D) |
| Auto updater | `UpdateService`, `DownloadManager`, checksum | `Updates/UpdateCheckerService` (metadata check only) | **D** (auto-install D per H1) |
| PDF / print receipts | `PdfExportService`, `ReceiptPrinter`, stamp overlay | export seam in `DeferredFeatures` | **D** |
| Disaster recovery / system reset | `DisasterRecoveryEngine`, `SystemResetService` | `SystemResetService`, `BackupService.Restore` | **P** |
| Audit trail | `AuditService`, `AuditLogView` | `AuditService`, `AuditRepository`, `AuditView` | **I** |
| Backup & integrity check | `DatabaseBackupUtil`, `DatabaseExportUtil` | `BackupService` (`VACUUM INTO`, integrity_check) | **I** |
| Clean-data / mid-term enrollments / cohort replay | several student services | model tables + documented seams | **D** |

---

## 5. What a user must download to run each side

### Java reference (from `README.md`, `INSTALLATION.md`, `DEPLOYMENT.md`)

- End user: the Windows installer EXE from the GitHub Releases page (bundles the JRE); nothing else required.
- Developer/build machine: JDK 25 LTS with `jlink`/`jpackage`, Maven 3.9+, Inno Setup 6 (only for the local installer build), Windows 10/11 x64.
- Optional native pieces: Tesseract OCR language data (bank-slip OCR); network access to GitHub for updates and to the SMS phone for LAN gateway.

### KaroSmart (.NET port) — see `docs/RUNNING.md`

- End developer build: .NET SDK 8.0.x (Windows), no Java, no database server; SQLite ships inside the `Microsoft.Data.Sqlite` NuGet package restored by `dotnet restore`.
- Runtime on a build-only machine: .NET Desktop Runtime 8.0 (only if running the published EXE without the SDK).
- NuGet packages restored automatically: `Microsoft.Data.Sqlite` 8.0.10; test stack `Microsoft.NET.Test.Sdk` 17.12.0, `xunit` 2.9.2, `xunit.runner.visualstudio` 2.8.2.
- Optional integrations: an Android device running an SMS Gateway app on the same LAN; outbound HTTPS for the update metadata check.

---

## 6. Remediation plan carried into the port

- **P0 (done in port):** service-boundary role guards; balanced-journal enforcement; parameterized SQL everywhere; backup integrity check; lockout policy; ledger hash chain verification; no committed database/backup files.
- **P1 (queued in `docs/PORTING_NOTES.md`):** optional encrypted database file passphrase; PDF report engine; XLSX exporter; budget hard-block policy; bank anomaly journals; tender scoring worksheet; asset register screen.
- **P2 (nice to have):** localization, multi-currency, remote sync provider, auto-installing updater with verified checksum, OCR statement parser, CI-native MSIX/portable packaging.

## 7. Test port summary

| Java test cluster | C# test file |
|---|---|
| `accounting/DoubleEntryEngineTest`, `LedgerChainVerificationTest` | `DoubleEntryEngineTests` |
| `service/auth/AuthenticationServiceTest`, `util/RoleGuardAuthenticationTest` | `AuthServiceTests`, `RoleGuardTests` |
| `service/PayrollCoreSpecTest`, payroll calculation specs | `PayrollCalculationEngineTests` |
| receipt allocation / integrity round-trips | `ReceiptAllocationEngineTests`, `ReceiptIntegrity` coverage in service tests |
| backup / persistence core | `BackupServiceTests` |
| password hasher | `PasswordHasherTests`, `MoneyTests` |
| new port coverage | `FeeServiceTests`, `VoucherServiceTests`, `ProcurementFlowTests`, `BankReconciliationTests`, `RecycleBinTests`, `CalendarServiceTests`, `EmployeeServiceTests` |

The 466 Java `@Test` methods cover many UI-flow and import-file scenarios that cannot run headlessly in this Linux authoring environment; the C# suite targets the business-rule cores, and the remaining scenarios are listed in `docs/MODULE_MAPPING.md` for the Windows CI matrix.
