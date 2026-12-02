namespace IranBills;

internal static class Digits
{
    /// <summary>Maximum length of a bill ID or payment ID, including leading zeros.</summary>
    public const int MaxIdLength = 13;

    /// <summary>Minimum length of a bill ID or payment ID without leading zeros.</summary>
    public const int MinIdLength = 6;

    /// <summary>
    /// Trims surrounding whitespace and converts Persian (۰-۹) and Arabic-Indic (٠-٩)
    /// digits to ASCII. Returns null when the result is empty or has a non-digit.
    /// </summary>
    public static string? Normalize(string? input)
    {
        if (input is null)
        {
            return null;
        }

        var trimmed = input.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        var chars = new char[trimmed.Length];
        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];
            if (c is >= '0' and <= '9')
            {
                chars[i] = c;
            }
            else if (c is >= '۰' and <= '۹')
            {
                chars[i] = (char)('0' + (c - '۰'));
            }
            else if (c is >= '٠' and <= '٩')
            {
                chars[i] = (char)('0' + (c - '٠'));
            }
            else
            {
                return null;
            }
        }

        return new string(chars);
    }

    public static string PadId(string id) => id.PadLeft(MaxIdLength, '0');
}
