namespace HesabuDeskPro.Core.Models;

public sealed class Employee
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Number { get; set; } = "";
    public string Name { get; set; } = "";
    public string Designation { get; set; } = "";
    public decimal BasicSalary { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class PayrollItem
{
    public string EmployeeId { get; set; } = "";
    public string EmployeeNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Gross { get; set; }
    public decimal Paye { get; set; }
    public decimal NssfEmployee { get; set; }
    public decimal Shif { get; set; }
    public decimal AhlEmployee { get; set; }
    public decimal Net { get; set; }
}

public sealed class PayrollRun
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int Month { get; set; }
    public int Year { get; set; }
    public string Status { get; set; } = "Draft"; // Draft, Approved, Posted, Reversed
    public decimal Gross { get; set; }
    public decimal TotalPaye { get; set; }
    public decimal TotalNssf { get; set; }
    public decimal TotalShif { get; set; }
    public decimal TotalAhl { get; set; }
    public decimal Net { get; set; }
    public string? PostedBy { get; set; }
    public DateTimeOffset? PostedAt { get; set; }
    public List<PayrollItem> Items { get; } = new();
}

public sealed class PayeBand
{
    public decimal Ceiling { get; set; }
    public decimal Rate { get; set; }
}

public sealed class StatutoryConfig
{
    public string Label { get; set; } = "Default Kenya Statutory Rates";
    public List<PayeBand> PayeBands { get; set; } = new();
    public decimal PayeTopRate { get; set; } = 0.35m;
    public decimal PersonalRelief { get; set; } = 2400m;
    public decimal ShifRate { get; set; } = 0.0275m;
    public decimal AhlEmployeeRate { get; set; } = 0.015m;
    public decimal AhlEmployerRate { get; set; } = 0.015m;
    public decimal NssfRate { get; set; } = 0.06m;
    public decimal NssfTierICeiling { get; set; } = 7000m;
    public decimal NssfTierIICeiling { get; set; } = 36000m;

    public static StatutoryConfig Default()
    {
        var c = new StatutoryConfig();
        c.PayeBands.Add(new PayeBand { Ceiling = 24_000m, Rate = 0.10m });
        c.PayeBands.Add(new PayeBand { Ceiling = 8_333m, Rate = 0.25m });
        c.PayeBands.Add(new PayeBand { Ceiling = 467_667m, Rate = 0.30m });
        c.PayeBands.Add(new PayeBand { Ceiling = 300_000m, Rate = 0.325m });
        return c;
    }
}
