using System.Globalization;

namespace GuardianAngel.Core.Services.Baby
{
    //The text of a weight or height on the profile form. Formatting and parsing live together, so what the form fills in always
    //parses back to the same value. A point, a comma and the culture's own separator all mean the decimal separator, and there is
    //no thousands separator, so 7.5 and 7,5 are never read as 75. 0 means not measured, and is an empty field
    public static class MeasurementInput
    {
        public static string Format(double value) => value == 0 ? string.Empty : value.ToString("0.##", CultureInfo.CurrentCulture);

        //Empty, or zero or more with at most one decimal separator. No sign, no exponent, and a finite result only
        public static bool TryParse(string? text, out double value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
                return true;

            string normalized = text.Trim()
                .Replace(CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator, ".")
                .Replace(',', '.');

            return double.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
                && double.IsFinite(value);
        }
    }
}
