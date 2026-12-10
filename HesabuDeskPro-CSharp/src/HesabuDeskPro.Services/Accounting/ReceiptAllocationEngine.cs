using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Core.Money;

namespace HesabuDeskPro.Services.Accounting;

public sealed record FeeDue(string Code, string Name, decimal Due);

public sealed record AllocationResult(List<FeeAllocation> Allocations, decimal AppliedToDues, decimal RemainingAdvance);

/// <summary>
/// Allocates a student payment: existing advance first, then outstanding dues
/// oldest/lowest-code order, with any cash remainder becoming advance.
/// Ported from accounting/ReceiptAllocationEngine.java.
/// </summary>
public static class ReceiptAllocationEngine
{
    public static AllocationResult Allocate(IReadOnlyList<FeeDue> dues, decimal existingAdvance, decimal payment)
    {
        var dueMap = dues.ToDictionary(d => d.Code, d => (d.Name, Due: Currency.Money(d.Due)));
        var applied = new Dictionary<string, decimal>();
        decimal advance = Currency.Money(existingAdvance);
        decimal cash = Currency.Money(payment);

        foreach (var due in dues.OrderBy(d => d.Code, StringComparer.Ordinal))
        {
            if (advance <= 0m) break;
            var available = Math.Min(advance, dueMap[due.Code].Due);
            if (available <= 0m) continue;
            applied[due.Code] = applied.GetValueOrDefault(due.Code) + available;
            advance -= available;
        }

        foreach (var due in dues.OrderBy(d => d.Code, StringComparer.Ordinal))
        {
            if (cash <= 0m) break;
            var outstanding = Currency.Money(dueMap[due.Code].Due - applied.GetValueOrDefault(due.Code));
            if (outstanding <= 0m) continue;
            var available = Math.Min(cash, outstanding);
            applied[due.Code] = applied.GetValueOrDefault(due.Code) + available;
            cash -= available;
        }

        advance += cash; // unapplied cash becomes advance
        var allocations = dueMap
            .Where(kv => applied.GetValueOrDefault(kv.Key) > 0m)
            .Select(kv => new FeeAllocation(kv.Key, kv.Value.Name, kv.Value.Due, applied[kv.Key]))
            .ToList();

        return new AllocationResult(allocations, allocations.Sum(a => a.Applied), Currency.Money(advance));
    }
}
