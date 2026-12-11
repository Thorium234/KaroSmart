# Running KaroSmart — what to download and install

This page lists every dependency required to build and run the .NET 8 / WPF / SQLite port.
There is **no Java, no SQL Server, and no separate database server** to install: SQLite ships
inside the `Microsoft.Data.Sqlite` NuGet package and the database is a single file under
`%APPDATA%\KaroSmart\database\karosmart.db`.

## 1. Required downloads (development machine, Windows 10/11 x64)

| Item | Version | Download | Purpose |
|---|---|---|---|
| .NET SDK | 8.0.x (LTS) | https://dotnet.microsoft.com/download/dotnet/8.0 | Compiles the solution, restores NuGet packages, runs tests, launches the app |
| (Optional) .NET Desktop Runtime | 8.0.x | same page, "Desktop Runtime" | Only needed if you run a published `.exe` without the SDK |
| Windows SDK targeting pack | bundled with the SDK on Windows | — | WPF (`net8.0-windows`) builds automatically when the SDK is installed on Windows |

Verify the SDK after install (new terminal):

```powershell
dotnet --version          # must print 8.0.1xx
dotnet workload list       # no extra workload is required for WPF
```

### NuGet packages restored automatically (no manual download)

`dotnet restore` fetches these from nuget.org during the first build:

| Package | Version | Used by |
|---|---|---|
| `Microsoft.Data.Sqlite` | 8.0.10 | Data layer (SQLite engine) |
| `Microsoft.NET.Test.Sdk` | 17.12.0 | Test runner host |
| `xunit` | 2.9.2 | Test framework |
| `xunit.runner.visualstudio` | 2.8.2 | Test discovery in Test Explorer |

No third-party native runtime (Java, Access, SQL Server Express) is required.

## 2. Optional integrations (download only if you use the feature)

- **SMS gateway:** an Android phone on the same Wi-Fi running the free open-source
  *SMS Gateway for Android* app in Local Server mode. Configure its IP/port and credentials
  in **Integrations → SMS gateway**. Passwords are encrypted with AES-GCM before storage.
- **GitHub update check:** outbound HTTPS to `api.github.com`; the checker reads release
  metadata only and never downloads or runs an installer.
- **Bank statement import:** CSV exported from your bank (columns: date, description,
  reference, direction CREDIT/DEBIT, amount). PDF/OCR statement parsing is a queued module.

## 3. Build, test and run

From the repository root (folder containing `KaroSmart.sln`):

```powershell
dotnet restore
dotnet build KaroSmart.sln -c Release
dotnet test tests\KaroSmart.Tests\Tests.csproj
dotnet run --project src\KaroSmart.Wpf\Wpf.csproj
```

Or use the supplied scripts:

```powershell
.\build.ps1      # restore → build Release → tests → run
.\run.ps1        # build if needed and start the WPF app
```

### First launch

1. The app opens on the **Create administrator** screen.
2. Choose a username and a password of **at least 12 characters** (no default password exists).
3. Sign in, then open **Users** to create staff accounts and assign roles:
   Admin, Principal, Bursar, Clerk, Viewer.
4. **Settings → Verify chain** should report the ledger hash chain verified.
5. Use **Integrations → Export snapshot** after the first day of entry; backups are SQLite files
   produced with `VACUUM INTO` and validated with `PRAGMA integrity_check`.

## 4. Where data lives

| Path | Contents |
|---|---|
| `%APPDATA%\KaroSmart\database\karosmart.db` | SQLite database (override with `KAROSMART_DATA_DIR`) |
| `%APPDATA%\KaroSmart\database\integrity.key` | HMAC key for receipt/ledger sealing |
| `%APPDATA%\KaroSmart\database\credential.key` | local key used for AES-GCM integration secrets |
| `Documents\KaroSmart_Backups\` | default snapshot backup folder (configurable in Integrations) |

Set environment variables before launch to relocate data:

```powershell
$env:KAROSMART_DATA_DIR = "D:\KaroSmartData"
$env:KAROSMART_MASTER_KEY = "a-long-random-secret-passphrase"   # optional, strengthens credential encryption
```

## 5. Troubleshooting

- **`dotnet build` fails with "WPF cannot be referenced on this platform"** — you are building on
  Linux/macOS. WPF projects target `net8.0-windows`; build on Windows or use the GitHub
  Actions Windows runner (`.github/workflows/build.yml`).
- **Restore errors / NU1300** — check internet access to nuget.org; behind a proxy configure
  `dotnet nuget locals` / `NUGET_PACKAGES` as your organization requires.
- **Database locked errors** — close other KaroSmart instances; the port uses WAL mode and a
  busy timeout, but two writers on the same file are still serialized.
- **SMS test fails** — confirm the phone and PC share the network, the gateway app is running,
  and the credentials match the app settings.
- **Update check shows "unavailable"** — the machine cannot reach GitHub; the app continues to
  work offline; the check is non-blocking.

## 6. Downloading or publishing a self-contained Windows executable

For a ready-to-run Windows 10/11 x64 executable, download `KaroSmart-win-x64.exe` from the
latest GitHub Release. It is self-contained and does not require the .NET SDK or Desktop
Runtime. The app creates its database under `%APPDATA%\KaroSmart\database\` on first launch.

To create a release, push a semantic version tag from the repository root, for example:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

The GitHub Actions workflow runs the solution tests first, then publishes the self-contained
executable and attaches it to the release. Use tags such as `v1.0.0`; prereleases can use
semantic version suffixes such as `v1.1.0-beta.1`.

To publish locally instead:

```powershell
dotnet publish src\KaroSmart.Wpf\Wpf.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true
```

The output under `src\KaroSmart.Wpf\bin\Release\net8.0-windows\win-x64\publish\` runs on a
Windows machine without the SDK or Desktop Runtime.
