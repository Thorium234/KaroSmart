namespace HesabuDeskPro.Core.Models;

public sealed class FiscalYear
{
    public int Id { get; set; }
    public string Label { get; set; } = "";
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public bool Closed { get; set; }
}

public sealed class Budget
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string VoteheadCode { get; set; } = "";
    public string Period { get; set; } = "";
    public decimal Allocated { get; set; }
    public decimal Actual { get; set; }
}

public sealed class BudgetLine
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string BudgetId { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
}
