using System.IO;
using System.Text;
using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;

namespace KaroSmart.Services.Import;

public sealed record ImportSummary(int Imported, int Skipped, List<string> Errors);

/// <summary>
/// CSV student importer with flexible header matching (port of service/importer/StudentImportService.java;
/// XLSX import remains a documented deferred module).
/// </summary>
public sealed class StudentImportService
{
    private readonly StudentService _students;

    public StudentImportService(StudentService students) => _students = students;

    public ImportSummary ImportCsvFile(string path)
    {
        RoleGuard.RequireDataEntry();
        if (!File.Exists(path)) throw new FileNotFoundException("Import file not found.", path);
        return ImportCsvText(File.ReadAllText(path, Encoding.UTF8));
    }

    public ImportSummary ImportCsvText(string csv)
    {
        RoleGuard.RequireDataEntry();
        var errors = new List<string>();
        var lines = csv.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) return new ImportSummary(0, 0, new List<string> { "File is empty." });

        var headers = lines[0].Split(',').Select(NormalizeHeader).ToList();
        var idxAdm = Column(headers, "admno", "admissionnumber", "adm");
        var idxName = Column(headers, "fullname", "name", "studentname");
        var idxClass = Column(headers, "formclass", "class", "form");
        var idxStream = Column(headers, "stream");
        var idxBoard = Column(headers, "boarding", "boardingstatus");
        var idxParent = Column(headers, "parentname", "parent", "guardianname");
        var idxPhone = Column(headers, "phone", "mobile", "contacts");

        int imported = 0, skipped = 0;
        for (var i = 1; i < lines.Length; i++)
        {
            var parts = lines[i].Split(',');
            string Get(int idx) => idx >= 0 && idx < parts.Length ? parts[idx].Trim() : "";
            var admNo = Get(idxAdm);
            var name = Get(idxName);
            if (string.IsNullOrWhiteSpace(admNo) || string.IsNullOrWhiteSpace(name))
            {
                skipped++;
                errors.Add($"Row {i + 1}: admission number and name are required.");
                continue;
            }
            try
            {
                _students.Add(new Student
                {
                    AdmissionNumber = admNo,
                    FullName = name,
                    FormClass = Get(idxClass),
                    Stream = Get(idxStream),
                    Boarding = Get(idxBoard).StartsWith("board", StringComparison.OrdinalIgnoreCase) ? BoardingStatus.Boarder : BoardingStatus.Day,
                    ParentName = Get(idxParent),
                    Phone = Get(idxPhone),
                    AcademicYear = DateTime.Now.Year.ToString(),
                    YearOfAdmission = DateTime.Now.Year
                });
                imported++;
            }
            catch (Exception ex)
            {
                skipped++;
                errors.Add($"Row {i + 1} ({admNo}): {ex.Message}");
            }
        }
        return new ImportSummary(imported, skipped, errors);
    }

    private static int Column(List<string> headers, params string[] candidates)
    {
        for (var i = 0; i < headers.Count; i++)
            foreach (var c in candidates)
                if (headers[i].Contains(c, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    private static string NormalizeHeader(string raw) =>
        new string(raw.Trim().Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
