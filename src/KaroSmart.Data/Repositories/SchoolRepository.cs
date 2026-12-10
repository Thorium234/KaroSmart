using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class SchoolRepository
{
    public void AddTerm(TermPeriod period) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO term_periods(term, start_date, end_date, status)
            VALUES ($term, $start, $end, $status);
            """;
        cmd.Parameters.AddWithValue("$term", period.Term.ToString());
        cmd.Parameters.AddWithValue("$start", period.Start.ToString("O"));
        cmd.Parameters.AddWithValue("$end", period.End.ToString("O"));
        cmd.Parameters.AddWithValue("$status", period.Status.ToString());
        cmd.ExecuteNonQuery();
    });

    public void UpdateTermStatus(long id, TermStatus status) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE term_periods SET status = $s WHERE id = $id;";
        cmd.Parameters.AddWithValue("$s", status.ToString());
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    });

    public List<TermPeriod> ListTerms() => Database.Instance.Read(conn =>
    {
        var list = new List<TermPeriod>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, term, start_date, end_date, status FROM term_periods ORDER BY start_date;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new TermPeriod
            {
                Id = r.GetInt64(0),
                Term = Enum.TryParse<AcademicTerm>(r.GetString(1), out var t) ? t : AcademicTerm.Term1,
                Start = DateOnly.TryParse(r.GetString(2), out var s) ? s : DateOnly.MinValue,
                End = DateOnly.TryParse(r.GetString(3), out var e) ? e : DateOnly.MinValue,
                Status = Enum.TryParse<TermStatus>(r.GetString(4), out var st) ? st : TermStatus.Planned
            });
        return list;
    });

    public void AddEvent(CalendarEventItem item) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO calendar_events(title, event_date, category, description)
            VALUES ($title, $date, $cat, $desc);
            """;
        cmd.Parameters.AddWithValue("$title", item.Title);
        cmd.Parameters.AddWithValue("$date", item.EventDate.ToString("O"));
        cmd.Parameters.AddWithValue("$cat", item.Category.ToString());
        cmd.Parameters.AddWithValue("$desc", item.Description);
        cmd.ExecuteNonQuery();
    });

    public List<CalendarEventItem> ListEvents() => Database.Instance.Read(conn =>
    {
        var list = new List<CalendarEventItem>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, title, event_date, category, description FROM calendar_events ORDER BY event_date;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new CalendarEventItem
            {
                Id = r.GetInt64(0),
                Title = r.GetString(1),
                EventDate = DateOnly.TryParse(r.GetString(2), out var d) ? d : DateOnly.MinValue,
                Category = Enum.TryParse<CalendarCategory>(r.GetString(3), out var c) ? c : CalendarCategory.Event,
                Description = r.GetString(4)
            });
        return list;
    });
}
