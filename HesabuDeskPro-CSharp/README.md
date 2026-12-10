# HesabuDeskPro — C# / .NET Port (WPF + SQLite)

A .NET 8 rewrite of the HesabuDeskPro school financial management system, replacing the
original Java 25 / JavaFX implementation with a layered WPF application backed by
SQLite (`Microsoft.Data.Sqlite`). It keeps the original accounting invariants:
PBKDF2 password storage, balanced double-entry posting, keyed HMAC ledger chain,
BigDecimal-equivalent `decimal` money handling, role guards, transactional receipts,
checksum-gated design, and integrity-checked backups.

## Requirements

- Windows 10/11 x64 (WPF target; `net8.0-windows`)
- .NET SDK 8.0.x (`dotnet --version`)
- No Java and no SQL Server required; the database is a local SQLite file.

## Build, test, run

```powershell
cd HesabuDeskPro-CSharp
dotnet restore
dotnet build HesabuDeskPro.sln -c Release
dotnet test tests\HesabuDeskPro.Tests\Tests.csproj
dotnet run --project src\HesabuDeskPro.Wpf\Wpf.csproj
```

First launch creates the administrator account (username + password of at least
12 characters). No default password exists. The database is created under
`%APPDATA%\HesabuDeskPro\database\schaccs.db`; override with the
`SCHACCS_DATA_DIR` environment variable (tests use a temp directory automatically).

## Solution layout

| Project | Replaces (Java) | Responsibility |
|---|---|---|
| `src/HesabuDeskPro.Core` | `model/`, `enums/`, accounting value types | Enums, domain models, money, crypto primitives (no UI, no DB) |
| `src/HesabuDeskPro.Data` | `repository/Database.java`, migrations, `repository/auth/UserAccountRepository` | SQLite connection, WAL pragmas, versioned migration runner, parameterized repositories |
| `src/HesabuDeskPro.Services` | `service/**`, `accounting/**`, `util/RoleGuard`, backup/disaster recovery | Auth, double-entry engine, receipt allocation, students/fees, payroll, reports, backup, audit, CSV export |
| `src/HesabuDeskPro.Wpf` | `ui/**` (JavaFX) | WPF shell: login, navigation, core screens, view models |
| `tests/HesabuDeskPro.Tests` | `src/test/java/**` | xUnit coverage of crypto, accounting, allocation, payroll, money, roles, backup |

## Ported domain modules

- **Security & auth** — PBKDF2-HMAC-SHA256 (600,000 iterations, 16-byte salt,
  constant-time compare), lockout after 5 failures / 15 minutes, per-user role
  (ADMIN, PRINCIPAL, BURSAR, CLERK, VIEWER), last-admin protection, audit events.
- **Accounting core** — balanced journal enforcement, restricted bank account
  resolution, receipt allocation (advance → arrears → equal current-term split →
  advance overflow), HMAC-SHA256 ledger hash chain with legacy SHA-256 fallback.
- **Students & fees** — student registry, fee structures/voteheads, dynamic
  balances (charges − payments), CSV import/export primitives.
- **Receipts & payments** — payment capture, allocation lines, receipt numbering,
  one-transaction posting to receipts, ledger and audit log.
- **Payroll** — configurable statutory config (PAYE bands, SHIF 2.75%, AHL 1.5%,
  tiered NSSF 6%), gross/net, journal posting with reversal support.
- **Reports** — trial balance, cashbook/journal, fee balances, ageing; CSV export.
- **Backup & recovery** — `VACUUM INTO` snapshots, `PRAGMA integrity_check` before
  restore, stale WAL/SHM removal, role-guarded backup/restore.
- **Remote credential encryption** — AES-GCM helper (`CredentialCrypto`) for
  stored connection strings; env/master-key override supported.

## Deferred / scaffolded modules (see `docs/PORTING_NOTES.md`)

Procurement (tenders/contracts), bank reconciliation matching, SMS gateway,
remote DB sync engine, auto-updater downloader, PDF rendering, academic calendar
rollover, and recycle-bin lifecycle are present as clearly marked feature stubs
with interfaces and test seams. The original Java code remains the reference for
porting these screens; prioritization notes are in the porting document.

## Security posture (carried over from the review of the Java source)

- Roles are enforced **at the service boundary** (`RoleGuard`) for write methods,
  including payroll posting and voucher operations (a gap in the Java source).
- All SQL uses parameters; identifiers come from internal whitelists only.
- Known limitation: the SQLite file and backups are plaintext at rest; optional
  master-key database encryption is a documented P1 item. SMS gateway credentials
  are not stored in this port (the stub does not persist them).

## Data migration note

The original Java database (`schaccs.db`) uses the Java schema and migration
history; this port creates its own SQLite schema. A one-off importer can read the
legacy `.db` file through the same SQLite provider and map rows into this schema
(table map in `docs/PORTING_NOTES.md`).
