# KaroSmart — C# / .NET 8 (WPF + SQLite)

A .NET 8 rewrite of the school financial management system. The reference implementation
(Java 25 / JavaFX, 286 main files, 65 test files) was reviewed in
[`docs/JAVA_SOURCE_REVIEW.md`](docs/JAVA_SOURCE_REVIEW.md) and ported to a layered WPF
application backed by SQLite (`Microsoft.Data.Sqlite`). Accounting invariants were kept:
PBKDF2 password storage, balanced double-entry posting, keyed HMAC ledger chain, `decimal`
money handling (scale 2), role guards, transactional receipts, checksum-gated migrations,
and integrity-checked backups.

## Requirements — what to download

| Requirement | Where to get it | Notes |
|---|---|---|
| Windows 10/11 x64 | — | WPF target `net8.0-windows`; the solution cannot build on Linux/macOS |
| .NET SDK **8.0.x LTS** | https://dotnet.microsoft.com/download/dotnet/8.0 | Install the SDK (not just the Runtime). Verify with `dotnet --version` (prints `8.0.1xx`) |
| .NET Desktop Runtime 8.0.x | same page, "Desktop Runtime" | Not required for the self-contained Windows executable from GitHub Releases |
| SQLite engine | none — `Microsoft.Data.Sqlite` 8.0.10 | Restored automatically by `dotnet restore`; no separate database server, no Java, no SQL Server |

NuGet packages restored automatically: `Microsoft.Data.Sqlite`, `xunit` 2.9.2,
`Microsoft.NET.Test.Sdk` 17.12.0, `xunit.runner.visualstudio` 2.8.2.
See [`docs/RUNNING.md`](docs/RUNNING.md) for setup, data folders, optional integrations and
troubleshooting.

## Build, test, run

From the repository root (folder containing `KaroSmart.sln`):

```powershell
dotnet restore
dotnet build KaroSmart.sln -c Release
dotnet test tests\KaroSmart.Tests\Tests.csproj
dotnet run --project src\KaroSmart.Wpf\Wpf.csproj
```

Or use the helper scripts:

```powershell
.\build.ps1   # restore → build Release → tests → launch
.\run.ps1     # build (if needed) → launch the WPF app
```

To publish a Windows executable, push a semantic version tag such as `v1.0.0`:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

GitHub Actions runs the tests, publishes a self-contained `win-x64` executable, and attaches
`KaroSmart-win-x64.exe` to the GitHub Release for that tag. Download and run that executable
on Windows 10/11 x64; the .NET Desktop Runtime is not required.

First launch opens the **Create administrator** screen: choose a username and a password of
**at least 12 characters**. No default password exists. The database is created under
`%APPDATA%\KaroSmart\database\karosmart.db`; override the folder with `KAROSMART_DATA_DIR`
and strengthen credential encryption with `KAROSMART_MASTER_KEY` (tests use a temp directory
automatically).

## Solution layout

| Project | Replaces (Java) | Responsibility |
|---|---|---|
| `src/KaroSmart.Core` | `model/`, `enums/`, value types | Enums, domain models, money, crypto primitives (no UI, no DB) |
| `src/KaroSmart.Data` | `repository/Database.java`, migrations, repositories | SQLite connection (WAL), checksummed M1–M8 migrations, parameterized repositories |
| `src/KaroSmart.Services` | `service/**`, `accounting/**`, `util/RoleGuard` | Auth, accounting, fees, vouchers, procurement, banking, payroll, calendar, import, SMS, sync, updates, audit |
| `src/KaroSmart.Wpf` | `ui/**` (JavaFX) | WPF shell: login, word-processor-style menu bar + grouped ribbon across the top, status bar, screens and view models; composition root `AppServices` |
| `tests/KaroSmart.Tests` | `src/test/java/**` (65 test files) | xUnit coverage of crypto, accounting, allocation, fees, vouchers, procurement, banking, calendar, recycle bin, payroll, backup |

## Ported domain modules

- **Security & auth** — PBKDF2-HMAC-SHA256 (600,000 iterations, 16-byte salt, constant-time
  compare), lockout after 5 failures / 15 minutes, roles Admin / Principal / Bursar / Clerk /
  Viewer, last-admin protection, audit events; role guards at every service write boundary.
- **Accounting core** — balanced journal enforcement, receipt allocation (advance → arrears →
  current-term split → advance overflow), keyed HMAC-SHA256 ledger hash chain with legacy
  `v2:` verification fallback.
- **Students & fees** — student registry, fee structures and voteheads, per-student fee ledger,
  term balances, arrears/dues service, CSV student importer with validation report.
- **Receipts & payments** — payment capture, allocation lines, receipt numbering, one
  transaction posting to receipts, ledger and audit log; reversal supported.
- **Payroll & employees** — employee master data, PAYE bands, SHIF 2.75%, AHL 1.5%, tiered
  NSSF 6%, gross/net calculation, journal posting with reversal support.
- **Vouchers & creditors** — payment voucher workflow Draft → PendingApproval → Approved →
  Posted, invoices/LPOs/imprests, creditors and commitments, over-budget block before posting.
- **Procurement** — suppliers, requests (Draft → Submitted → Approved/Rejected), tenders,
  bids, evaluation scores, awards; contract records carried for the later contract screen.
- **Banking** — bank statement CSV import, line matching to receipts, variance lock/block
  reconciliation periods.
- **Budgets & fiscal years** — budget lines per votehead, committed amount tracking, period
  actuals.
- **Academic calendar** — terms/events, rollover that closes past terms and promotes
  Form N → Form N+1 by name pattern.
- **Recycle bin** — soft-delete with JSON snapshot, restore, admin-only purge.
- **Integrations** — LAN SMS gateway with AES-GCM stored credentials, local snapshot sync
  (VACUUM INTO + integrity check), GitHub release metadata checker (no automatic download).
- **Reports & backup** — trial balance / cashbook / fee balance / ageing summaries; integrity
  checked backups and admin database reset.

- **Shell UI** — menu bar (File, Master Data, Finance, Operations, Administration) plus a
  grouped ribbon across the top (Home, People, Fees & Receipts, Money, Buying, School,
  Insights, Maintenance), dashboard KPI cards, and a status bar; each section opens in the
  content area below the ribbon.

## Deferred modules (see `docs/PORTING_NOTES.md`)

PDF/XLSX report rendering (QuestPDF / ClosedXML), scanned-statement OCR, receipt print
templates, payroll run UI editor, multi-year fee matrix visual editor, remote multi-DB sync
transport, checksum-verified auto-updater downloader, asset register screen, clean-data
review and mid-term enrollment screens. Interfaces and test seams are in place; recommended
NuGet candidates and sequencing are listed in the porting document.

## Documentation index

- [`docs/RUNNING.md`](docs/RUNNING.md) — downloads, build/test/run, data folders, troubleshooting
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — layering, invariants, security design, layout
- [`docs/MODULE_MAPPING.md`](docs/MODULE_MAPPING.md) — Java class → C# file coverage (I/P/D)
- [`docs/PORTING_NOTES.md`](docs/PORTING_NOTES.md) — decisions, review-finding remediations, deferred library choices
- [`docs/JAVA_SOURCE_REVIEW.md`](docs/JAVA_SOURCE_REVIEW.md) — severity-ranked review of the Java reference source

## Data migration note

The original Java database uses the Java schema and migration history; this port creates its
own SQLite schema. A one-off importer can read the legacy `.db` file through the same SQLite
provider and map rows into this schema (table map in `docs/PORTING_NOTES.md`).
