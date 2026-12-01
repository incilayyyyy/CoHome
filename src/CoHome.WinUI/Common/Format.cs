using System.Globalization;

namespace CoHome.WinUI.Common;

/// <summary>Para, tarih ve sayıların Türkçe gösterimi.</summary>
public static class Format
{
    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Money(decimal value) => $"{value.ToString("N2", Turkish)} TL";

    /// <summary>Bakiye: artıysa "+", eksiyse "−" işaretiyle.</summary>
    public static string Balance(decimal value) => value > 0 ? "+" + Money(value) : Money(value);

    public static string Date(DateTime value) => value.ToString("dd.MM.yyyy", Turkish);

    public static string DateTime(DateTime value) => value.ToString("dd.MM.yyyy HH:mm", Turkish);

    public static string DayName(DateTime value) => value.ToString("dddd", Turkish);

    public static string Number(decimal value) => value.ToString("0.##", Turkish);

    public static Color BalanceColor(decimal value) =>
        value > 0 ? Theme.Positive : value < 0 ? Theme.Negative : Color.Black;
}
