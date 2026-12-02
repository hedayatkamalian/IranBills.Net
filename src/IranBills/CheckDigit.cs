namespace IranBills;

/// <summary>
/// The modulus-11 check digit used by Iranian bill and payment IDs (annexes 1 and 2
/// of the standard).
/// </summary>
public static class CheckDigit
{
    /// <summary>
    /// Computes the check digit of a string of ASCII digits: each digit, from right
    /// to left, is multiplied by a weight cycling 2..7; the sum is taken modulo 11;
    /// a remainder of 0 or 1 gives 0, otherwise the result is 11 - remainder.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="digits"/> is null.</exception>
    /// <exception cref="ArgumentException">The input is empty or contains a non-digit.</exception>
    public static int Compute(string digits)
    {
        ArgumentNullException.ThrowIfNull(digits);
        if (digits.Length == 0)
        {
            throw new ArgumentException("Input must contain at least one digit.", nameof(digits));
        }

        var sum = 0;
        var weight = 2;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var c = digits[i];
            if (c is < '0' or > '9')
            {
                throw new ArgumentException("Input must contain only digits 0-9.", nameof(digits));
            }

            sum += (c - '0') * weight;
            weight = weight == 7 ? 2 : weight + 1;
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
