using System.Globalization;

namespace HesabuDeskPro.Core.Money;

/// <summary>
/// Central money policy: scale 2, away-from-zero rounding, KES presentation.
/// Ported from the Java CurrencyConfig (BigDecimal scale 2, HALF_UP).
/// Positive currency amounts round identically under AwayFromZero.
/// </summary>
public static class Currency
{
    public const string Code = "KES";
    public const int Scale = 2;
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-KE");

    public static decimal Zero => 0m;

    public static decimal Money(decimal value) =>
        Math.Round(value, Scale, MidpointRounding.AwayFromZero);

    public static decimal Money(string value) =>
        string.IsNullOrWhiteSpace(value) ? Zero : Money(decimal.Parse(value, NumberStyles.Number, Culture));

    public static string Format(decimal? value) =>
        (value ?? Zero).ToString("N2", Culture);
}
