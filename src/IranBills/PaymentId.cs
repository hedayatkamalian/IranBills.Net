using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace IranBills;

/// <summary>
/// A payment ID (شناسه پرداخت): amount in thousands of rials (up to 8 digits) +
/// 1-digit year code + 2-digit period code + check digit 1 + check digit 2.
/// </summary>
/// <remarks>
/// Check digit 2 covers the bill ID too, so it can only be verified together with
/// the bill ID: use <see cref="Bill.Validate"/> or <see cref="Bill.Parse"/>.
/// </remarks>
public sealed record PaymentId
{
    /// <summary>The amount unit: amounts are stored in thousands of rials.</summary>
    public const long AmountUnit = 1_000;

    /// <summary>Smallest allowed amount in rials.</summary>
    public const long MinAmount = AmountUnit;

    /// <summary>Largest allowed amount in rials (99,999,999 thousand rials).</summary>
    public const long MaxAmount = 99_999_999 * AmountUnit;

    private PaymentId(long amount, int yearCode, int periodCode, int checkDigit1, int checkDigit2)
    {
        Amount = amount;
        YearCode = yearCode;
        PeriodCode = periodCode;
        CheckDigit1 = checkDigit1;
        CheckDigit2 = checkDigit2;
    }

    /// <summary>The bill amount in rials (always a multiple of 1,000).</summary>
    public long Amount { get; }

    /// <summary>The amount as written in the payment ID (مبلغ با کسر هزار ریال).</summary>
    public long AmountInThousands => Amount / AmountUnit;

    /// <summary>Last digit of the issue year (کد سال), e.g. 5 for 1405.</summary>
    public int YearCode { get; }

    /// <summary>Billing period within the year (کد دوره), 0..99.</summary>
    public int PeriodCode { get; }

    /// <summary>First check digit (over the payment ID).</summary>
    public int CheckDigit1 { get; }

    /// <summary>Second check digit (over bill ID + payment ID).</summary>
    public int CheckDigit2 { get; }

    /// <summary>Creates a payment ID for the given bill ID and computes both check digits.</summary>
    /// <param name="billId">The bill ID this payment belongs to.</param>
    /// <param name="amount">Amount in rials; a multiple of 1,000 between 1,000 and 99,999,999,000.</param>
    /// <param name="yearCode">Last digit of the issue year, 0..9.</param>
    /// <param name="periodCode">Billing period, 0..99.</param>
    /// <exception cref="ArgumentNullException"><paramref name="billId"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An argument is out of range.</exception>
    /// <exception cref="ArgumentException"><paramref name="amount"/> is not a multiple of 1,000.</exception>
    public static PaymentId Create(BillId billId, long amount, int yearCode, int periodCode)
    {
        ArgumentNullException.ThrowIfNull(billId);
        ArgumentOutOfRangeException.ThrowIfLessThan(amount, MinAmount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, MaxAmount);
        if (amount % AmountUnit != 0)
        {
            throw new ArgumentException("Amount must be a multiple of 1,000 rials.", nameof(amount));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(yearCode);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(yearCode, 9);
        ArgumentOutOfRangeException.ThrowIfNegative(periodCode);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(periodCode, 99);

        var body = string.Create(CultureInfo.InvariantCulture, $"{amount / AmountUnit}{yearCode}{periodCode:D2}");
        var check1 = CheckDigit.Compute(body);
        var check2 = ComputeCheckDigit2(billId, body + check1.ToString(CultureInfo.InvariantCulture));
        return new PaymentId(amount, yearCode, periodCode, check1, check2);
    }

    /// <summary>
    /// Parses a payment ID and verifies its format, length and first check digit.
    /// The second check digit is NOT verified (it needs the bill ID).
    /// </summary>
    /// <exception cref="BillFormatException">The value is not a valid payment ID.</exception>
    public static PaymentId Parse(string value)
    {
        var errors = new List<BillValidationError>();
        return TryParseCore(value, errors) ?? throw new BillFormatException(errors);
    }

    /// <summary>Parses a payment ID without throwing (second check digit not verified).</summary>
    public static bool TryParse([NotNullWhen(true)] string? value, [NotNullWhen(true)] out PaymentId? result)
    {
        result = TryParseCore(value, new List<BillValidationError>());
        return result is not null;
    }

    /// <summary>The payment ID without leading zeros, as printed on bills.</summary>
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{AmountInThousands}{YearCode}{PeriodCode:D2}{CheckDigit1}{CheckDigit2}");

    /// <summary>The payment ID left-padded with zeros to 13 digits (as used in the barcode).</summary>
    public string ToPaddedString() => Digits.PadId(ToString());

    /// <summary>Whether check digit 2 is correct for the given bill ID.</summary>
    internal bool MatchesBillId(BillId billId)
    {
        var withoutCheck2 = ToString()[..^1];
        return ComputeCheckDigit2(billId, withoutCheck2) == CheckDigit2;
    }

    internal static PaymentId? TryParseCore(string? value, List<BillValidationError> errors)
    {
        var digits = Digits.Normalize(value);
        if (digits is null)
        {
            errors.Add(new(BillValidationErrorCode.PaymentIdInvalidFormat, "Payment ID must be a non-empty string of digits."));
            return null;
        }

        var stripped = digits.TrimStart('0');
        if (digits.Length > Digits.MaxIdLength || stripped.Length < Digits.MinIdLength)
        {
            errors.Add(new(
                BillValidationErrorCode.PaymentIdInvalidLength,
                $"Payment ID must have {Digits.MinIdLength} to {Digits.MaxIdLength} digits (excluding leading zeros)."));
            return null;
        }

        var amountInThousands = long.Parse(stripped[..^5], CultureInfo.InvariantCulture);
        var yearCode = stripped[^5] - '0';
        var periodCode = int.Parse(stripped[^4..^2], CultureInfo.InvariantCulture);
        var check1 = stripped[^2] - '0';
        var check2 = stripped[^1] - '0';

        if (CheckDigit.Compute(stripped[..^2]) != check1)
        {
            errors.Add(new(BillValidationErrorCode.PaymentIdInvalidCheckDigit1, "Payment ID first check digit is invalid."));
            return null;
        }

        return new PaymentId(amountInThousands * AmountUnit, yearCode, periodCode, check1, check2);
    }

    // Annex 2: bill ID and payment ID (both without leading zeros) side by side.
    private static int ComputeCheckDigit2(BillId billId, string paymentIdWithoutCheck2) =>
        CheckDigit.Compute(billId.ToString() + paymentIdWithoutCheck2);
}
