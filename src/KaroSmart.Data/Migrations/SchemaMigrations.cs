using System.Security.Cryptography;
using System.Text;

namespace KaroSmart.Data.Migrations;

/// <summary>
/// Ordered, checksummed SQLite migrations. Versions never execute twice; the
/// migration_history table mirrors the Java schema_migration approach.
/// Append-only: never edit an applied migration; add a new version instead.
/// </summary>
public static class SchemaMigrations
{
    private readonly record struct Migration(int Version, string Name, string Sql);

    private static readonly IReadOnlyList<Migration> All = new List<Migration>
    {
        new(1, "core_schema", M1CoreSchema.Sql),
        new(2, "payroll_extension", M2Payroll.Sql),
        new(3, "budget_fiscal_years", M3Budget.Sql),
        new(4, "fee_ledger_and_structures", M4Fees.Sql),
        new(5, "procurement_suite", M5Procurement.Sql),
        new(6, "vouchers_banking", M6VouchersBanking.Sql),
        new(7, "school_calendar_assets", M7SchoolAssets.Sql),
        new(8, "recycle_bin_and_aux", M8RecycleBin.Sql),
    };

    public static void EnsureSchema(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using (var create = conn.CreateCommand())
        {
            create.CommandText = """
                CREATE TABLE IF NOT EXISTS schema_migrations(
                    version INTEGER PRIMARY KEY,
                    name TEXT NOT NULL,
                    checksum TEXT NOT NULL,
                    applied_at TEXT NOT NULL
                );
                """;
            create.ExecuteNonQuery();
        }

        foreach (var migration in All)
        {
            if (IsApplied(conn, migration.Version)) continue;
            using var cmd = conn.CreateCommand();
            cmd.CommandText = migration.Sql;
            cmd.ExecuteNonQuery();
            Record(conn, migration);
        }
    }

    private static bool IsApplied(Microsoft.Data.Sqlite.SqliteConnection conn, int version)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT 1 FROM schema_migrations WHERE version = $v;";
        cmd.Parameters.AddWithValue("$v", version);
        using var reader = cmd.ExecuteReader();
        return reader.Read();
    }

    private static void Record(Microsoft.Data.Sqlite.SqliteConnection conn, Migration migration)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO schema_migrations(version, name, checksum, applied_at)
            VALUES ($v, $n, $c, $t);
            """;
        cmd.Parameters.AddWithValue("$v", migration.Version);
        cmd.Parameters.AddWithValue("$n", migration.Name);
        cmd.Parameters.AddWithValue("$c", Checksum(migration.Sql));
        cmd.Parameters.AddWithValue("$t", DateTimeOffset.UtcNow.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    private static string Checksum(string sql) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql))).ToLowerInvariant();
}

file static class M1CoreSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS user_accounts(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            username TEXT NOT NULL UNIQUE,
            display_name TEXT NOT NULL,
            role TEXT NOT NULL,
            salt BLOB NOT NULL,
            password_hash BLOB NOT NULL,
            iterations INTEGER NOT NULL,
            disabled INTEGER NOT NULL DEFAULT 0,
            failed_attempts INTEGER NOT NULL DEFAULT 0,
            locked_until TEXT,
            last_login_at TEXT
        );

        CREATE TABLE IF NOT EXISTS audit_log(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            at TEXT NOT NULL,
            actor TEXT NOT NULL,
            action TEXT NOT NULL,
            detail TEXT NOT NULL DEFAULT '',
            category TEXT NOT NULL DEFAULT 'AUDIT'
        );

        CREATE TABLE IF NOT EXISTS school_settings(key TEXT PRIMARY KEY, value TEXT NOT NULL);

        CREATE TABLE IF NOT EXISTS voteheads(
            code TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            category TEXT NOT NULL DEFAULT '',
            account_type TEXT NOT NULL DEFAULT 'CashAtBank'
        );

        CREATE TABLE IF NOT EXISTS fee_structures(
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            academic_year TEXT NOT NULL DEFAULT '',
            term TEXT NOT NULL DEFAULT 'Term1'
        );

        CREATE TABLE IF NOT EXISTS fee_structure_items(
            id TEXT PRIMARY KEY,
            structure_id TEXT NOT NULL REFERENCES fee_structures(id) ON DELETE CASCADE,
            votehead_code TEXT NOT NULL,
            votehead_name TEXT NOT NULL,
            amount TEXT NOT NULL DEFAULT '0',
            target_term TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS students(
            id TEXT PRIMARY KEY,
            adm_no TEXT NOT NULL UNIQUE,
            full_name TEXT NOT NULL,
            gender TEXT NOT NULL DEFAULT '',
            form_class TEXT NOT NULL DEFAULT '',
            stream TEXT NOT NULL DEFAULT '',
            boarding TEXT NOT NULL DEFAULT 'Day',
            parent_name TEXT NOT NULL DEFAULT '',
            guardian_key TEXT NOT NULL DEFAULT '',
            phone TEXT NOT NULL DEFAULT '',
            upi TEXT NOT NULL DEFAULT '',
            academic_year TEXT NOT NULL DEFAULT '',
            admission_year INTEGER NOT NULL DEFAULT 0,
            status TEXT NOT NULL DEFAULT 'Active',
            charged TEXT NOT NULL DEFAULT '0',
            paid TEXT NOT NULL DEFAULT '0',
            advance TEXT NOT NULL DEFAULT '0'
        );

        CREATE TABLE IF NOT EXISTS receipts(
            id TEXT PRIMARY KEY,
            receipt_number TEXT NOT NULL UNIQUE,
            student_id TEXT NOT NULL,
            student_name TEXT NOT NULL DEFAULT '',
            date TEXT NOT NULL,
            mode TEXT NOT NULL DEFAULT 'Cash',
            amount TEXT NOT NULL DEFAULT '0',
            reference TEXT NOT NULL DEFAULT '',
            created_by TEXT NOT NULL DEFAULT '',
            integrity_hash TEXT
        );

        CREATE TABLE IF NOT EXISTS receipt_lines(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            receipt_id TEXT NOT NULL REFERENCES receipts(id) ON DELETE CASCADE,
            votehead_code TEXT NOT NULL,
            votehead_name TEXT NOT NULL,
            outstanding_before TEXT NOT NULL DEFAULT '0',
            applied TEXT NOT NULL DEFAULT '0',
            outstanding_after TEXT NOT NULL DEFAULT '0'
        );

        CREATE TABLE IF NOT EXISTS fee_allocations(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            receipt_id TEXT NOT NULL REFERENCES receipts(id) ON DELETE CASCADE,
            code TEXT NOT NULL,
            name TEXT NOT NULL DEFAULT '',
            due TEXT NOT NULL DEFAULT '0',
            applied TEXT NOT NULL DEFAULT '0'
        );

        CREATE TABLE IF NOT EXISTS financial_transactions(
            id TEXT PRIMARY KEY,
            date TEXT NOT NULL,
            type TEXT NOT NULL,
            account_type TEXT NOT NULL,
            votehead_code TEXT NOT NULL DEFAULT '',
            reference TEXT NOT NULL DEFAULT '',
            description TEXT NOT NULL DEFAULT '',
            debit TEXT NOT NULL DEFAULT '0',
            credit TEXT NOT NULL DEFAULT '0',
            student_id TEXT,
            receipt_id TEXT,
            voucher_id TEXT,
            created_by TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS ledger_entries(
            id TEXT PRIMARY KEY,
            date TEXT NOT NULL,
            account_type TEXT NOT NULL,
            votehead_code TEXT NOT NULL DEFAULT '',
            reference TEXT NOT NULL DEFAULT '',
            description TEXT NOT NULL DEFAULT '',
            debit TEXT NOT NULL DEFAULT '0',
            credit TEXT NOT NULL DEFAULT '0',
            transaction_id TEXT NOT NULL DEFAULT '',
            previous_hash TEXT NOT NULL DEFAULT '',
            hash TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS creditors(
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            phone TEXT NOT NULL DEFAULT '',
            description TEXT NOT NULL DEFAULT '',
            email TEXT NOT NULL DEFAULT '',
            address TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS commitments(
            id TEXT PRIMARY KEY,
            creditor_id TEXT NOT NULL,
            votehead_code TEXT NOT NULL,
            amount TEXT NOT NULL DEFAULT '0',
            date TEXT NOT NULL,
            description TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS payment_vouchers(
            id TEXT PRIMARY KEY,
            number TEXT NOT NULL UNIQUE,
            payee TEXT NOT NULL,
            votehead_code TEXT NOT NULL,
            amount TEXT NOT NULL DEFAULT '0',
            status TEXT NOT NULL DEFAULT 'Draft',
            date TEXT NOT NULL,
            description TEXT NOT NULL DEFAULT '',
            approved_by TEXT,
            posted_by TEXT
        );

        CREATE TABLE IF NOT EXISTS receipt_sequence(period TEXT PRIMARY KEY, next_value INTEGER NOT NULL DEFAULT 1);
        """;
}

file static class M2Payroll
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS employees(
            id TEXT PRIMARY KEY,
            number TEXT NOT NULL,
            name TEXT NOT NULL,
            designation TEXT NOT NULL DEFAULT '',
            basic_salary TEXT NOT NULL DEFAULT '0',
            active INTEGER NOT NULL DEFAULT 1
        );

        CREATE TABLE IF NOT EXISTS payroll_runs(
            id TEXT PRIMARY KEY,
            month INTEGER NOT NULL,
            year INTEGER NOT NULL,
            status TEXT NOT NULL DEFAULT 'Draft',
            gross TEXT NOT NULL DEFAULT '0',
            total_paye TEXT NOT NULL DEFAULT '0',
            total_nssf TEXT NOT NULL DEFAULT '0',
            total_shif TEXT NOT NULL DEFAULT '0',
            total_ahl TEXT NOT NULL DEFAULT '0',
            net TEXT NOT NULL DEFAULT '0',
            posted_by TEXT,
            posted_at TEXT
        );

        CREATE TABLE IF NOT EXISTS payroll_items(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            run_id TEXT NOT NULL REFERENCES payroll_runs(id) ON DELETE CASCADE,
            employee_id TEXT NOT NULL,
            employee_number TEXT NOT NULL DEFAULT '',
            name TEXT NOT NULL,
            gross TEXT NOT NULL DEFAULT '0',
            paye TEXT NOT NULL DEFAULT '0',
            nssf_employee TEXT NOT NULL DEFAULT '0',
            shif TEXT NOT NULL DEFAULT '0',
            ahl_employee TEXT NOT NULL DEFAULT '0',
            net TEXT NOT NULL DEFAULT '0'
        );

        CREATE TABLE IF NOT EXISTS statutory_config(id INTEGER PRIMARY KEY CHECK (id = 1), label TEXT NOT NULL, config_json TEXT NOT NULL);
        """;
}

file static class M3Budget
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS fiscal_years(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            label TEXT NOT NULL,
            start_date TEXT NOT NULL,
            end_date TEXT NOT NULL,
            closed INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS budgets(
            id TEXT PRIMARY KEY,
            votehead_code TEXT NOT NULL,
            period TEXT NOT NULL,
            allocated TEXT NOT NULL DEFAULT '0',
            actual TEXT NOT NULL DEFAULT '0'
        );
        """;
}

file static class M4Fees
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS fee_structure_templates(
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            academic_year TEXT NOT NULL DEFAULT '',
            term TEXT NOT NULL DEFAULT 'Term1'
        );

        CREATE TABLE IF NOT EXISTS student_fee_ledger(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            student_id TEXT NOT NULL,
            votehead_code TEXT NOT NULL,
            votehead_name TEXT NOT NULL DEFAULT '',
            academic_year TEXT NOT NULL DEFAULT '',
            term TEXT NOT NULL DEFAULT '',
            charged TEXT NOT NULL DEFAULT '0',
            paid TEXT NOT NULL DEFAULT '0',
            UNIQUE(student_id, votehead_code, academic_year, term)
        );

        CREATE TABLE IF NOT EXISTS student_term_balances(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            student_id TEXT NOT NULL,
            academic_year TEXT NOT NULL DEFAULT '',
            term TEXT NOT NULL DEFAULT '',
            charged TEXT NOT NULL DEFAULT '0',
            paid TEXT NOT NULL DEFAULT '0',
            advance TEXT NOT NULL DEFAULT '0',
            UNIQUE(student_id, academic_year, term)
        );
        """;
}

file static class M5Procurement
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS suppliers(
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            contact_person TEXT NOT NULL DEFAULT '',
            phone TEXT NOT NULL DEFAULT '',
            email TEXT NOT NULL DEFAULT '',
            address TEXT NOT NULL DEFAULT '',
            active INTEGER NOT NULL DEFAULT 1
        );

        CREATE TABLE IF NOT EXISTS procurement_requests(
            id TEXT PRIMARY KEY,
            request_number TEXT NOT NULL UNIQUE,
            item_description TEXT NOT NULL,
            category TEXT NOT NULL DEFAULT 'Supplies',
            estimated_cost TEXT NOT NULL DEFAULT '0',
            requested_by TEXT NOT NULL DEFAULT '',
            request_date TEXT NOT NULL,
            status TEXT NOT NULL DEFAULT 'Draft',
            justification TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS procurement_approvals(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            entity_type TEXT NOT NULL,
            entity_id TEXT NOT NULL,
            action TEXT NOT NULL,
            actor TEXT NOT NULL DEFAULT '',
            role TEXT NOT NULL DEFAULT '',
            decided_at TEXT NOT NULL,
            note TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS tenders(
            id TEXT PRIMARY KEY,
            tender_number TEXT NOT NULL UNIQUE,
            title TEXT NOT NULL,
            category TEXT NOT NULL DEFAULT 'Services',
            tender_type TEXT NOT NULL DEFAULT 'Open',
            status TEXT NOT NULL DEFAULT 'Draft',
            published_on TEXT,
            closing_on TEXT,
            description TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS tender_bids(
            id TEXT PRIMARY KEY,
            tender_id TEXT NOT NULL,
            supplier_id TEXT NOT NULL,
            supplier_name TEXT NOT NULL DEFAULT '',
            amount TEXT NOT NULL DEFAULT '0',
            submitted_on TEXT NOT NULL,
            technical_score TEXT NOT NULL DEFAULT '0',
            financial_score TEXT NOT NULL DEFAULT '0',
            status TEXT NOT NULL DEFAULT 'Pending',
            notes TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS tender_awards(
            id TEXT PRIMARY KEY,
            tender_id TEXT NOT NULL,
            bid_id TEXT NOT NULL,
            supplier_id TEXT NOT NULL,
            awarded_amount TEXT NOT NULL DEFAULT '0',
            awarded_on TEXT NOT NULL,
            note TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS contracts(
            id TEXT PRIMARY KEY,
            contract_number TEXT NOT NULL UNIQUE,
            supplier_id TEXT NOT NULL,
            supplier_name TEXT NOT NULL DEFAULT '',
            tender_id TEXT NOT NULL DEFAULT '',
            title TEXT NOT NULL,
            start_date TEXT,
            end_date TEXT,
            amount TEXT NOT NULL DEFAULT '0',
            status TEXT NOT NULL DEFAULT 'Draft',
            signed_by TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS contract_milestones(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            contract_id TEXT NOT NULL,
            title TEXT NOT NULL,
            due_date TEXT,
            amount TEXT NOT NULL DEFAULT '0',
            done INTEGER NOT NULL DEFAULT 0
        );
        """;
}

file static class M6VouchersBanking
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS invoices(
            id TEXT PRIMARY KEY,
            number TEXT NOT NULL,
            creditor_id TEXT NOT NULL,
            description TEXT NOT NULL DEFAULT '',
            amount TEXT NOT NULL DEFAULT '0',
            issue_date TEXT,
            due_date TEXT,
            status TEXT NOT NULL DEFAULT 'Unpaid'
        );

        CREATE TABLE IF NOT EXISTS lpos(
            id TEXT PRIMARY KEY,
            number TEXT NOT NULL,
            supplier_id TEXT NOT NULL,
            description TEXT NOT NULL DEFAULT '',
            amount TEXT NOT NULL DEFAULT '0',
            issue_date TEXT,
            status TEXT NOT NULL DEFAULT 'Draft'
        );

        CREATE TABLE IF NOT EXISTS imprests(
            id TEXT PRIMARY KEY,
            staff_name TEXT NOT NULL,
            purpose TEXT NOT NULL DEFAULT '',
            amount TEXT NOT NULL DEFAULT '0',
            advanced_on TEXT NOT NULL,
            surrendered TEXT NOT NULL DEFAULT '0',
            status TEXT NOT NULL DEFAULT 'Outstanding'
        );

        CREATE TABLE IF NOT EXISTS bank_statement_entries(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            entry_date TEXT NOT NULL,
            description TEXT NOT NULL DEFAULT '',
            reference TEXT NOT NULL DEFAULT '',
            direction TEXT NOT NULL,
            amount TEXT NOT NULL DEFAULT '0',
            status TEXT NOT NULL DEFAULT 'Unmatched',
            match_ref TEXT NOT NULL DEFAULT '',
            imported_at TEXT NOT NULL,
            imported_by TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS bank_reconciliations(
            id TEXT PRIMARY KEY,
            period_label TEXT NOT NULL,
            statement_balance TEXT NOT NULL DEFAULT '0',
            book_balance TEXT NOT NULL DEFAULT '0',
            status TEXT NOT NULL DEFAULT 'Draft',
            locked_by TEXT,
            locked_at TEXT,
            notes TEXT NOT NULL DEFAULT ''
        );
        """;
}

file static class M7SchoolAssets
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS form_classes(
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            stream TEXT NOT NULL DEFAULT '',
            capacity INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS school_streams(
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            description TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS term_periods(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            term TEXT NOT NULL,
            start_date TEXT NOT NULL,
            end_date TEXT NOT NULL,
            status TEXT NOT NULL DEFAULT 'Planned'
        );

        CREATE TABLE IF NOT EXISTS calendar_events(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title TEXT NOT NULL,
            event_date TEXT NOT NULL,
            category TEXT NOT NULL DEFAULT 'Event',
            description TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS fixed_assets(
            id TEXT PRIMARY KEY,
            asset_tag TEXT NOT NULL,
            name TEXT NOT NULL,
            category TEXT NOT NULL DEFAULT '',
            acquisition_date TEXT,
            cost TEXT NOT NULL DEFAULT '0',
            useful_life_years INTEGER NOT NULL DEFAULT 5,
            salvage_value TEXT NOT NULL DEFAULT '0',
            location TEXT NOT NULL DEFAULT '',
            status TEXT NOT NULL DEFAULT 'InService'
        );
        """;
}

file static class M8RecycleBin
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS deleted_students(
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            student_id TEXT NOT NULL,
            adm_no TEXT NOT NULL DEFAULT '',
            full_name TEXT NOT NULL DEFAULT '',
            snapshot_json TEXT NOT NULL,
            deleted_at TEXT NOT NULL,
            deleted_by TEXT NOT NULL DEFAULT '',
            restore_count INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS import_batches(
            id TEXT PRIMARY KEY,
            imported_at TEXT NOT NULL,
            imported_by TEXT NOT NULL DEFAULT '',
            file_name TEXT NOT NULL DEFAULT '',
            rows_imported INTEGER NOT NULL DEFAULT 0,
            rows_skipped INTEGER NOT NULL DEFAULT 0,
            notes TEXT NOT NULL DEFAULT ''
        );
        """;
}
