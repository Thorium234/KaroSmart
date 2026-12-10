# Module mapping: Java reference → KaroSmart (.NET 8 / WPF)

Status legend: **I** implemented in this port; **P** core logic implemented, presentation or edge
case queued; **D** deferred stub — interface reserved, full implementation queued (see
`PORTING_NOTES.md`). Files follow `src/KaroSmart.*/...` relative to the repository root.

## 1. Enums and Core models

| Java source | C# target | Status |
|---|---|---|
| `enums/UserRole` | `Core/Enums/UserRole.cs` | I |
| `enums/TransactionType`, `AccountType`, `NormalBalance`, `PaymentMode` | `Core/Enums/AccountingEnums.cs` | I |
| `enums/StudentStatus`, `AcademicTerm`, `TermStatus`, `BoardingStatus` | `Core/Enums/EnrollmentEnums.cs` | I |
| `enums/VoucherStatus`, `ApprovalAction` | `Core/Enums/VoucherEnums.cs` | I |
| `enums/ProcurementCategory`, `ProcurementRequestStatus`, `TenderType`, `TenderStatus`, `BidStatus`, `ContractStatus` | `Core/Enums/ProcurementEnums.cs` | I |
| `enums/StatementCategory`, `StatementDirection`, `MatchStatus`, `ReconciliationStatus` | `Core/Enums/BankingEnums.cs` (+ ProcurementEnums) | I |
| `enums/DurationUnit` | `Core/Enums/PayrollEnums.cs` | I |
| `enums/TenderStatus` etc. (above) | — | I |
| `model/student/Student`, `StudentFeeLedger`, `StudentTermBalance`, `DeletedStudent` | `Core/Models/StudentModels.cs`, `FeeModels.cs`, `TrashModels.cs` | I |
| `model/fee/*` (Structure, Item, Template, Allocation, Category) | `Core/Models/FeeModels.cs` | I |
| `model/receipt/Receipt`, `ReceiptLine` | `Core/Models/ReceiptModels.cs` | I |
| `model/finance/*` (Account, LedgerEntry, JournalEntry, Votehead, Budget, BudgetLine, FiscalYear, BankStatementEntry, BankReconciliation, Asset, AssetCategory) | `Core/Models/LedgerModels.cs`, `BankingModels.cs`, `AssetModels.cs` | I |
| `model/payroll/*` (Employee, PayrollRun, PayrollItem, SalaryStructure, StatutoryConfig) | `Core/Models/PayrollModels.cs` | I |
| `model/procurement/*` (Supplier, Request, Tender, Bid, Evaluation, Award, Contract, Milestone) | `Core/Models/ProcurementModels.cs` | I |
| `model/voucher/*` (Creditor, Invoice, Lpo, Imprest, PaymentVoucher, Commitment) | `Core/Models/VoucherModels.cs` | I |
| `model/school/TermPeriod`, `SchoolFormClass`, `SchoolStream` | `Core/Models/SchoolModels.cs` | I |
| `model/report/*` row records | `Core/Models/ReportModels.cs` | P (rows used by engine; visual export deferred) |
| `model/audit/AuditLog` | `Core/Models/AuditModels.cs` | I |

## 2. Data layer (repository/migration)

| Java source | C# target | Status |
|---|---|---|
| `repository/Database.java` | `Data/Database.cs` (WAL, busy timeout, parameterized helper) | I |
| `repository/migration/MigrationV1…V34` | `Data/Migrations/SchemaMigrations.cs` (M1–M8 consolidated, checksummed, append-only) | I (schema coverage); M34-era security tables mapped into M8 |
| `store/StudentStore` | `Data/Repositories/StudentRepository.cs` | I |
| `store/ReceiptStore` + `service/receipt/ReceiptNumberService` | `Data/Repositories/ReceiptRepository.cs`, `Services/Receipt/ReceiptNumberService.cs` | I |
| `store/LedgerStore` | `Data/Repositories/LedgerRepository.cs` | I |
| `store/AccountStore` | `Data/Repositories/VoteheadRepository.cs` | I |
| `store/AuditStore` | `Data/Repositories/AuditRepository.cs` | I |
| `store/PayrollStore` | `Data/Repositories/PayrollRepository.cs` | I |
| `store/FeeStructureStore` | `Data/Repositories/FeeStructureRepository.cs`, `StudentLedgerRepository.cs` | I |
| `store/ProcurementStore` | `Data/Repositories/{Supplier,Procurement,Tender,Contract}Repository.cs` | I |
| `store/VoucherStore` | `Data/Repositories/VoucherRepository.cs` | I |
| `store/BankStatementStore`, `BankReconciliationStore` | `Data/Repositories/{BankStatement,Reconciliation}Repository.cs` | I |
| `store/AcademicCalendarStore` | `Data/Repositories/SchoolRepository.cs` | I |
| `store/RecycleBinStore` | `Data/Repositories/RecycleBinRepository.cs` | I |
| `store/EmployeeStore` | PayrollRepository employee table | I |
| `store/MidTermEnrollmentStore`, `CleanDataStore`, `SchoolCustomStore`, `StudentTermBalanceStore`, `StatutoryConfigStore` | folded into existing repos | P (tables present; dedicated UIs deferred) |

## 3. Services (business logic)

| Java source | C# target | Status |
|---|---|---|
| `accounting/DoubleEntryEngine`, `AccountingEngine` | `Services/Accounting/DoubleEntryEngine.cs`, `AccountingService.cs` | I |
| `accounting/ReceiptAllocationEngine` | `Services/Receipt/ReceiptAllocationEngine.cs` | I |
| `service/auth/PasswordHasher`, `AuthenticationService` | `Services/Auth/PasswordHasher.cs`, `AuthenticationService.cs` | I |
| `util/RoleGuard` | `Services/RoleGuard.cs` | I |
| `service/receipt/ReceiptService` | `Services/Receipt/ReceiptService.cs` | I |
| `service/fee/FeeCalculationService`, `FeeAllocationService`, `ArrearsService`, `FeeStructureTemplateService` | `Services/Fees/FeeService.cs` | P (charges, dues, allocations; template editor data pending) |
| `service/finance/BudgetService`, `FiscalYearService`, `FinancialConstraintService` | `Services/Budget/BudgetService.cs` | I (enforce hook called from VoucherService) |
| `service/finance/BankReconciliationService`, `BankStatementImportService`, `BankStatementMatcher` | `Services/Banking/BankReconciliationService.cs` | I (CSV; PDF/OCR parser deferred) |
| `service/finance/BankStatementPdfParser`, `service/finance/TesseractOcr` | `Services/Features/DeferredFeatures.cs` stubs | D |
| `service/finance/BackupService`, `util/DatabaseBackupUtil`, `DisasterRecoveryEngine` | `Services/Backup/BackupService.cs` | I |
| `service/importer/StudentImportService` | `Services/Import/StudentImportService.cs` | I (CSV validation + import) |
| `service/importer/FeesBalanceImportService`, `FeeStructureImportService`, `MultiYearFeeImportService`, `EmployeeImportService` | `Services/Import/` (queued) | D |
| `service/payroll/PayrollService`, `PayrollCalculationEngine`, `PayrollAccountingIntegration` | `Services/Payroll/PayrollService.cs`, `PayrollCalculationEngine.cs` | I |
| `service/payroll/EmployeeService` | `Services/Payroll/EmployeeService.cs` | I |
| `service/procurement/SupplierService`, `ProcurementService`, `TenderService`, `ContractService`, `ProcurementAccountingIntegration` | `Services/Procurement/*` | I (contract journals queued) |
| `service/voucher/PaymentVoucherService` | `Services/Vouchers/VoucherService.cs` | I |
| `service/school/AcademicCalendarService` | `Services/School/AcademicCalendarService.cs` | I |
| `service/school/SchoolCustomService` | queued | D |
| `service/student/StudentService`, `StudentTransitionService`, `CohortReplayService`, `MidTermEnrollmentService`, `PayPreviewService` | `Services/Student/StudentService.cs`; transition/rollover pieces in `AcademicCalendarService` | P |
| `service/sms/SmsGatewayClient`, `SmsParser` | `Services/Sms/SmsGatewayService.cs` | I (HTTP JSON; inbound parser queued) |
| `service/sync/SyncEngine`, `SyncReportService` | `Services/Sync/SnapshotSyncService.cs` | P (local snapshot copy; remote transport deferred) |
| `service/setup/SystemResetService`, `DemoDataSeeder` | `Services/SystemResetService.cs`, `Data/SeedService.cs` | I (reset admin-only; demo seeder minimal) |
| `service/report/ReportService` | `Services/Reports/ReportService.cs` | P (summary figures; export file writers deferred) |
| `service/export/PdfExportService`, `SpreadsheetExportService`, `ReportPackExportService`, stamp/watermark overlays | `Services/Features/DeferredFeatures.cs` | D (QuestPDF / ClosedXML candidates in PORTING_NOTES) |
| `util/CredentialCrypto`, `util/IntegrityKey`, `util/NumberGenerator`, `util/CurrencyUtil` | `Core/Security/*`, `Core/Money/*` | I |
| `update/*` (`UpdateService`, `GitHubApiClient`, `VersionComparator`, scheduler, installer launcher) | `Services/Updates/UpdateCheckerService.cs` | P (metadata check only; download/launch deferred) |
| `service/audit/AuditService` | `Services/Audit/AuditService.cs` | I |

## 4. WPF presentation (JavaFX `ui/…` → WPF `Views/…`)

| Java view | C# target | Status |
|---|---|---|
| `ui/auth/AuthenticationView` | `Wpf/Views/LoginWindow.xaml` | I |
| `ui/layout/MainLayout`, `Sidebar`, `TopBar`, `StatusBar` | `Wpf/MainWindow.xaml`, `MainViewModel.cs` navigation | I |
| `ui/dashboard/DashboardView` (+ FeeReminderView) | `Wpf/Views/DashboardView.xaml` | P |
| `ui/students/StudentView`, `StudentTransitionView` | `Wpf/Views/StudentsView.xaml`, `StudentsViewModel.cs` | I |
| `ui/fees/FeeStructureView`, dialogs, `VoteheadDialog` | `Wpf/Views/FeesView.xaml`, `FeesViewModel.cs` | P (list/charge actions; full structure editor queued) |
| `ui/receipts/ReceiptView` (+ printer templates) | `Wpf/Views/ReceiptsView.xaml` | P (data entry; print template deferred) |
| `ui/payroll/PayrollView`, `ui/payroll/EmployeeView` | `Wpf/Views/{Payroll,Employees}View.xaml` | I for employees; payroll run UI P |
| `ui/procurement/{Supplier,ProcurementRequest,Tender,Contract}View` | `Wpf/Views/ProcurementView.xaml` | P (unified screen; separate contract screen queued) |
| `ui/vouchers/VoucherView` | `Wpf/Views/VouchersView.xaml` | I |
| `ui/banking/BankReconciliationView`, statement dialog | `Wpf/Views/BankingView.xaml` | I |
| `ui/calendar/CalendarView` | `Wpf/Views/CalendarView.xaml` | I |
| `ui/reports/ReportsView` | `Wpf/Views/ReportsView.xaml` (summary cards) | P |
| `ui/audit/AuditLogView` | `Wpf/Views/AuditView.xaml` | I |
| `ui/recyclebin/RecycleBinView` | `Wpf/Views/RecycleBinView.xaml` | I |
| `ui/sms/SmsView`, `ui/sync/SyncStatusView`, `update/UpdateSettingsView` | `Wpf/Views/IntegrationsView.xaml` | P |
| `ui/users/UserManagementView` | `Wpf/Views/UsersView.xaml` | I |
| `ui/settings/SettingsView` | `Wpf/Views/SettingsView.xaml` | P (hash verify, backup, database tools; printer/theme sections queued) |
| `ui/enrollments/MidTermEnrollmentView`, `ui/school/SchoolCustomView`, `ui/students/CleanDataDialog`, import-review dialogs | queued views | D |
| `ui/receipts/template/*` printer templates | queued | D |
| `ui/help/HelpView`, `ui/components/*` | navigation/inline dialogs | P |

## 5. Test coverage

| Java test area (65 files, 466 `@Test` methods) | C# coverage |
|---|---|
| password hashing / lockout / role guard | `AuthTests.cs` |
| ledger double-entry, hash chain, audit invariants | `LedgerIntegrityTests.cs`, `AuditTests.cs` |
| receipt allocation, reversal, numbering | `ReceiptAllocationTests.cs`, `ReceiptServiceTests.cs` |
| payroll calculations and statutory totals | `PayrollCalculationTests.cs`, `PayrollServiceTests.cs` |
| backup snapshot / restore validation | `BackupServiceTests.cs` |
| fee charges, dues, allocations | `FeeServiceTests.cs` |
| voucher approval and posting workflow | `VoucherServiceTests.cs` |
| procurement request/tender/bid/award flow | `ProcurementFlowTests.cs` |
| bank CSV import, variance lock/block | `BankReconciliationTests.cs` |
| recycle-bin soft delete and restore | `RecycleBinTests.cs` |
| calendar rollover and form promotion | `CalendarServiceTests.cs` |
| employee master data | `EmployeeServiceTests.cs` |
| UI controller tests, print-layout tests, importer row tests | queued alongside the deferred UI/import modules |
