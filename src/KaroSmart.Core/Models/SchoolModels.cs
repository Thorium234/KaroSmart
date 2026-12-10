using KaroSmart.Core.Enums;

namespace KaroSmart.Core.Models;

public sealed class SchoolFormClass
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Stream { get; set; } = "";
    public int Capacity { get; set; }
}

public sealed class SchoolStream
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
}

public sealed class TermPeriod
{
    public long Id { get; set; }
    public AcademicTerm Term { get; set; }
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public TermStatus Status { get; set; } = TermStatus.Planned;
}

public sealed class CalendarEventItem
{
    public long Id { get; set; }
    public string Title { get; set; } = "";
    public DateOnly EventDate { get; set; }
    public CalendarCategory Category { get; set; } = CalendarCategory.Event;
    public string Description { get; set; } = "";
}
