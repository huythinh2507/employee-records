using System.Globalization;

namespace EmployeeRecords.Core.Payroll;

public static class NumberText
{
    private static readonly NumberFormatInfo Vietnamese = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = "," };

    public static string Format(string stored)
    {
        if (!decimal.TryParse(stored, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
            return stored;
        // Money is whole dong; hours keep their fraction.
        return Math.Abs(number) >= 1000
            ? Math.Round(number).ToString("N0", Vietnamese)
            : number.ToString("0.##", Vietnamese);
    }

    public static string Parse(string typed)
    {
        var text = typed.Trim();
        return decimal.TryParse(text, NumberStyles.Number, Vietnamese, out var number)
            ? number.ToString(CultureInfo.InvariantCulture)
            : text;
    }
}
