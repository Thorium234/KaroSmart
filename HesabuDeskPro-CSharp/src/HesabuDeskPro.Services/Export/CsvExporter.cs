using System.IO;
using System.Text;

namespace HesabuDeskPro.Services.Export;

/// <summary>UTF-8 BOM CSV writer for Excel-friendly exports.</summary>
public static class CsvExporter
{
    public static void Write(string path, IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows)
    {
        var sb = new StringBuilder();
        sb.Append('\uFEFF');
        sb.AppendLine(string.Join(",", headers.Select(Escape)));
        foreach (var row in rows)
            sb.AppendLine(string.Join(",", row.Select(c => Escape(c?.ToString() ?? string.Empty))));
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
