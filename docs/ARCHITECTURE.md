# KaroSmart Architecture

## 1. Layering rule

```
KaroSmart.Core (net8.0)        models, enums, money scale, crypto primitives
        ↑ references
KaroSmart.Data (net8.0)        SQLite connection, WAL pragmas, migrations, repositories
        ↑ references
KaroSmart.Services (net8.0)    business rules, role guards, accounting engines, external clients
        ↑ references
KaroSmart.Wpf (net8.0-windows) view models, views, composition root (AppServices)
        ↑ references
KaroSmart.Tests (net8.0)       xUnit business-rule tests; no WPF dependency
```

- Dependencies point **inward only**: Core has no data or UI references; Data has no service or
  WPF references; Services never instantiate WPF controls; Tests exercise Services/Data/Core.
- Repositories are stateless classes resolved from `AppServices`; the Java static `Services`
  locator and 19 `Store` singletons are replaced by this explicit composition root.
- Every privileged operation enters through a service method that calls `RoleGuard` before
  touching a repository.

## 2. Data layer

- `Database` singleton owns one shared connection with a write lock; pragmas:
  `foreign_keys=ON`, `journal_mode=WAL`, `busy_timeout=5000`, `synchronous=NORMAL`.
- `SchemaMigrations` applies versions 1–8 in order; each SQL statement is SHA-256 recorded in
  `schema_migrations` and never re-runs. New changes append a new migration file/version.
- All access uses bound parameters; identifiers come from internal whitelists.
- Money columns store `TEXT` decimals and are parsed/formatted through `Currency.Money`
  (scale 2, AwayFromZero) to avoid binary floating-point drift.

## 3. Accounting invariants

1. `DoubleEntryEngine.Post` rejects unbalanced journals before writing.
2. Every ledger row extends a keyed HMAC-SHA256 hash chain (`v3:` prefix); legacy unkeyed
   `v2:` verification remains supported for reading old data.
3. Receipt allocation (`ReceiptAllocationEngine`) applies existing advance first, then oldest
   votehead dues, and any unapplied cash remains advance.
4. Payroll runs pass through Draft → Approved → Posted → Reversed with journal posting and
   statutory totals (PAYE bands, NSSF tiered, SHIF 2.75%, AHL 1.5%).
5. Vouchers follow Draft → PendingApproval → Approved → Posted, with finance-admin approval
   and an over-budget check before posting.

## 4. Security design

| Concern | Implementation |
|---|---|
| Password storage | PBKDF2-HMAC-SHA256, 600,000 iterations, 16-byte salt, 32-byte hash, fixed-time compare |
| Lockout | 5 failures → 15-minute lock; last active admin cannot be disabled/deleted |
| Authorization | `RoleGuard` gates Admin / Principal+Bursar (finance) / Clerk+ (data entry) / Viewer (read-only) |
| Ledger & receipt integrity | keyed HMAC-SHA256 chain; `VerifyChain` exposed on Settings screen |
| Integration secrets | AES-GCM (`CredentialCrypto`), PBKDF2-derived key from env/master-key/key file |
| Audit trail | `audit_log` rows for auth, data writes, approvals, backups, reconciliation, resets |
| Backups | `VACUUM INTO` snapshot; restore requires SQLite header + `PRAGMA integrity_check = ok` |

Known limitation: the SQLite file and its backups are plaintext at rest; see
`docs/PORTING_NOTES.md` (P1: encrypted file/SQLCipher option).

## 5. WPF shell

- `App.OnStartup` configures the database, seeds canonical voteheads/statutory defaults, shows
  `LoginWindow`, then `MainWindow`.
- The shell uses a word-processor-style top plane: a brand bar, a menu bar (File, Master Data,
  Finance, Operations, Administration) and a grouped ribbon (Home, People, Fees & Receipts,
  Money, Buying, School, Insights, Maintenance); the status bar sits below the content. Ribbon
  buttons and menu items carry a `Tag` key handled by `MainWindow.OnNavigate`, which calls
  `MainViewModel.Navigate(key)`; each key resolves to a `UserControl` whose code-behind
  constructs its view-model.
- View-models extend `ViewModelBase` (`INotifyPropertyChanged`) and use `RelayCommand`;
  validation and persistence live in services, not code-behind.
- Dispatcher unhandled-exception handler surfaces errors without crashing to desktop.

## 6. Project layout

```
├─ KaroSmart.sln
├─ Directory.Build.props          common compiler properties
├─ build.ps1 / run.ps1            restore/build/test/run helpers
├─ .github/workflows/build.yml    Windows CI: restore, build, test
├─ src/KaroSmart.Core/
│  ├─ Enums/  Models/  Money/  Security/
├─ src/KaroSmart.Data/
│  ├─ Database.cs  Migrations/SchemaMigrations.cs  Repositories/
├─ src/KaroSmart.Services/
│  ├─ Accounting/  Fees/  Budget/  Banking/  Procurement/  Vouchers/
│  ├─ Payroll/  School/  Import/  Sms/  Sync/  Updates/  Features/
├─ src/KaroSmart.Wpf/
│  ├─ AppServices.cs  App.xaml(.cs)  Styles/  ViewModels/  Views/
└─ tests/KaroSmart.Tests/         xUnit business-rule suite (temp DB per class)
```

## 7. Testing strategy

- Each test class creates a temp `KAROSMART_DATA_DIR` via `TestDb.Initialize`, signs in with
  the required role, exercises the service, and cleans up in `Dispose`.
- Covered cores: password hashing, money scaling, double-entry balances, receipt allocation,
  payroll statutory math, backup integrity, role guards, fee charging, voucher workflow,
  procurement state machine, reconciliation locking, recycle-bin restore, calendar rollover,
  employee master data.
- UI-flow and file-import scenarios that depended on the JavaFX runtime remain mapped in
  `docs/MODULE_MAPPING.md` for the Windows CI expansion.
