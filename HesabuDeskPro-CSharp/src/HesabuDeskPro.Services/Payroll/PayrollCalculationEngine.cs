using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Core.Money;

namespace HesabuDeskPro.Services.Payroll;

/// <summary>
/// Pure statutory calculations (Kenya defaults): PAYE progressive bands with
/// personal relief, tiered NSSF, SHIF and AHL employee contributions.
/// Ported from service/payroll/PayrollCalculationEngine.java.
/// </summary>
public static class PayrollCalculationEngine
{
    public static decimal NssfEmployee(decimal gross, StatutoryConfig cfg)
    {
        var tierOne = Math.Min(gross, cfg.NssfTierICeiling);
        var tierTwoBase = Math.Max(0m, Math.Min(gross, cfg.NssfTierIICeiling) - cfg.NssfTierICeiling);
        return Currency.Money((tierOne + tierTwoBase) * cfg.NssfRate);
    }

    public static decimal ShifEmployee(decimal gross, StatutoryConfig cfg) =>
        Currency.Money(gross * cfg.ShifRate);

    public static decimal AhlEmployee(decimal gross, StatutoryConfig cfg) =>
        Currency.Money(gross * cfg.AhlEmployeeRate);

    public static (decimal Paye, decimal ReliefApplied) Paye(decimal taxable, StatutoryConfig cfg)
    {
        decimal tax = 0m;
        decimal previousCeiling = 0m;
        var bands = cfg.PayeBands.OrderBy(b => b.Ceiling).ToList();
        foreach (var band in bands)
        {
            var slice = Math.Max(0m, Math.Min(taxable, band.Ceiling) - previousCeiling);
            tax += slice * band.Rate;
            previousCeiling = band.Ceiling;
        }
        if (bands.Count > 0 && taxable > previousCeiling)
            tax += (taxable - previousCeiling) * cfg.PayeTopRate;

        var relief = Math.Min(cfg.PersonalRelief, tax);
        return (Currency.Money(Math.Max(0m, tax - relief)), relief);
    }

    public static PayrollItem Calculate(Employee employee, StatutoryConfig cfg)
    {
        var gross = Currency.Money(employee.BasicSalary);
        var nssf = NssfEmployee(gross, cfg);
        var (paye, _) = Paye(gross - nssf, cfg);
        var shif = ShifEmployee(gross, cfg);
        var ahl = AhlEmployee(gross, cfg);
        var net = Currency.Money(gross - paye - nssf - shif - ahl);

        return new PayrollItem
        {
            EmployeeId = employee.Id,
            EmployeeNumber = employee.Number,
            Name = employee.Name,
            Gross = gross,
            Paye = paye,
            NssfEmployee = nssf,
            Shif = shif,
            AhlEmployee = ahl,
            Net = net
        };
    }
}
