using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using Microsoft.Data.Sqlite;

namespace HesabuDeskPro.Data.Repositories;

public sealed class StudentRepository
{
    public void Upsert(Student s) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO students(id, adm_no, full_name, gender, form_class, stream, boarding,
                parent_name, guardian_key, phone, upi, academic_year, admission_year, status, charged, paid, advance)
            VALUES ($id, $adm, $name, $gender, $class, $stream, $boarding, $parent, $guardian, $phone, $upi,
                $year, $admYear, $status, $charged, $paid, $advance)
            ON CONFLICT(id) DO UPDATE SET
                adm_no = excluded.adm_no, full_name = excluded.full_name, gender = excluded.gender,
                form_class = excluded.form_class, stream = excluded.stream, boarding = excluded.boarding,
                parent_name = excluded.parent_name, guardian_key = excluded.guardian_key,
                phone = excluded.phone, upi = excluded.upi, academic_year = excluded.academic_year,
                admission_year = excluded.admission_year, status = excluded.status,
                charged = excluded.charged, paid = excluded.paid, advance = excluded.advance;
            """;
        Bind(cmd, s);
        cmd.ExecuteNonQuery();
    });

    public bool Delete(string id) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM students WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    });

    public Student? FindById(string id) => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = SelectAll + " WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    });

    public Student? FindByAdmNo(string admNo) => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = SelectAll + " WHERE LOWER(adm_no) = LOWER($adm);";
        cmd.Parameters.AddWithValue("$adm", admNo);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    });

    public List<Student> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<Student>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = SelectAll + " ORDER BY adm_no;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(Map(reader));
        return list;
    });

    public void UpdateBalance(string id, decimal charged, decimal paid, decimal advance) =>
        Database.Instance.Write(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE students SET charged = $c, paid = $p, advance = $a WHERE id = $id;";
            cmd.Parameters.AddWithValue("$c", Database.Decimal(charged));
            cmd.Parameters.AddWithValue("$p", Database.Decimal(paid));
            cmd.Parameters.AddWithValue("$a", Database.Decimal(advance));
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        });

    private const string SelectAll =
        "SELECT id, adm_no, full_name, gender, form_class, stream, boarding, parent_name, guardian_key, " +
        "phone, upi, academic_year, admission_year, status, charged, paid, advance FROM students";

    private static void Bind(SqliteCommand cmd, Student s)
    {
        cmd.Parameters.AddWithValue("$id", s.Id);
        cmd.Parameters.AddWithValue("$adm", s.AdmissionNumber);
        cmd.Parameters.AddWithValue("$name", s.FullName);
        cmd.Parameters.AddWithValue("$gender", s.Gender);
        cmd.Parameters.AddWithValue("$class", s.FormClass);
        cmd.Parameters.AddWithValue("$stream", s.Stream);
        cmd.Parameters.AddWithValue("$boarding", s.Boarding.ToString());
        cmd.Parameters.AddWithValue("$parent", s.ParentName);
        cmd.Parameters.AddWithValue("$guardian", s.GuardianKey);
        cmd.Parameters.AddWithValue("$phone", s.Phone);
        cmd.Parameters.AddWithValue("$upi", s.Upi);
        cmd.Parameters.AddWithValue("$year", s.AcademicYear);
        cmd.Parameters.AddWithValue("$admYear", s.YearOfAdmission);
        cmd.Parameters.AddWithValue("$status", s.Status.ToString());
        cmd.Parameters.AddWithValue("$charged", Database.Decimal(s.Charged));
        cmd.Parameters.AddWithValue("$paid", Database.Decimal(s.Paid));
        cmd.Parameters.AddWithValue("$advance", Database.Decimal(s.Advance));
    }

    private static Student Map(SqliteDataReader r) => new()
    {
        Id = r.GetString(0),
        AdmissionNumber = r.GetString(1),
        FullName = r.GetString(2),
        Gender = r.GetString(3),
        FormClass = r.GetString(4),
        Stream = r.GetString(5),
        Boarding = Enum.Parse<BoardingStatus>(r.GetString(6)),
        ParentName = r.GetString(7),
        GuardianKey = r.GetString(8),
        Phone = r.GetString(9),
        Upi = r.GetString(10),
        AcademicYear = r.GetString(11),
        YearOfAdmission = r.GetInt32(12),
        Status = Enum.Parse<StudentStatus>(r.GetString(13)),
        Charged = Database.ParseDecimal(r[14]),
        Paid = Database.ParseDecimal(r[15]),
        Advance = Database.ParseDecimal(r[16])
    };
}
