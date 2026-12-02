using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace IranBills;

/// <summary>
/// A bill ID (شناسه قبض): subscription/file code (up to 8 digits, no leading
/// zeros) + 3-digit company code + 1-digit service type + 1 check digit.
/// </summary>
public sealed record BillId
{
    /// <summary>Smallest allowed subscription code.</summary>
    public const int MinSubscriptionId = 1;

    /// <summary>Largest allowed subscription code (8 digits).</summary>
    public const int MaxSubscriptionId = 99_999_999;

    /// <summary>Largest allowed company code (3 digits).</summary>
    public const int MaxCompanyCode = 999;

    private BillId(int subscriptionId, int companyCode, int serviceCode, int checkDigit)
    {
        SubscriptionId = subscriptionId;
        CompanyCode = companyCode;
        ServiceCode = serviceCode;
        CheckDigit = checkDigit;
    }

    /// <summary>Subscription / file code of the customer (کد پرونده), 1..99,999,999.</summary>
    public int SubscriptionId { get; }

    /// <summary>Subsidiary company code (کد شرکت تابعه), 0..999.</summary>
    public int CompanyCode { get; }

    /// <summary>The raw service type digit (کد نوع خدمت), 0..9.</summary>
    public int ServiceCode { get; }

    /// <summary>
    /// The service type. May be an undefined enum value when the digit has no known
    /// meaning; check with <see cref="ServiceTypeExtensions.IsKnown"/>.
    /// </summary>
    public ServiceType ServiceType => (ServiceType)ServiceCode;

    /// <summary>Persian name of the service type («نامشخص» when unknown).</summary>
    public string ServiceTypeName => ServiceType.GetPersianName();

    /// <summary>The check digit (رقم کنترلی).</summary>
    public int CheckDigit { get; }

    /// <summary>Creates a bill ID and computes its check digit.</summary>
    /// <param name="subscriptionId">Subscription / file code, 1..99,999,999.</param>
    /// <param name="companyCode">Subsidiary company code, 0..999.</param>
    /// <param name="serviceType">Service type; any digit 0..9 is accepted.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is out of range.</exception>
    public static BillId Create(int subscriptionId, int companyCode, ServiceType serviceType)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(subscriptionId, MinSubscriptionId);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(subscriptionId, MaxSubscriptionId);
        ArgumentOutOfRangeException.ThrowIfNegative(companyCode);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(companyCode, MaxCompanyCode);
        var serviceCode = (int)serviceType;
        if (serviceCode is < 0 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(serviceType), serviceType, "Service type must be a single digit (0-9).");
        }

        var body = Body(subscriptionId, companyCode, serviceCode);
        return new BillId(subscriptionId, companyCode, serviceCode, global::IranBills.CheckDigit.Compute(body));
    }

    /// <summary>
    /// Parses and validates a bill ID. Leading zeros, surrounding whitespace and
    /// Persian/Arabic digits are accepted.
    /// </summary>
    /// <exception cref="BillFormatException">The value is not a valid bill ID.</exception>
    public static BillId Parse(string value)
    {
        var errors = new List<BillValidationError>();
        return TryParseCore(value, errors) ?? throw new BillFormatException(errors);
    }

    /// <summary>Parses a bill ID without throwing.</summary>
    public static bool TryParse([NotNullWhen(true)] string? value, [NotNullWhen(true)] out BillId? result)
    {
        result = TryParseCore(value, new List<BillValidationError>());
        return result is not null;
    }

    /// <summary>Whether the value is a valid bill ID (format, length and check digit).</summary>
    public static bool IsValid([NotNullWhen(true)] string? value) => TryParse(value, out _);

    /// <summary>The bill ID without leading zeros, as printed on bills.</summary>
    public override string ToString() =>
        Body(SubscriptionId, CompanyCode, ServiceCode) + CheckDigit.ToString(CultureInfo.InvariantCulture);

    /// <summary>The bill ID left-padded with zeros to 13 digits (as used in the barcode).</summary>
    public string ToPaddedString() => Digits.PadId(ToString());

    internal static BillId? TryParseCore(string? value, List<BillValidationError> errors)
    {
        var digits = Digits.Normalize(value);
        if (digits is null)
        {
            errors.Add(new(BillValidationErrorCode.BillIdInvalidFormat, "Bill ID must be a non-empty string of digits."));
            return null;
        }

        var stripped = digits.TrimStart('0');
        if (digits.Length > Digits.MaxIdLength || stripped.Length < Digits.MinIdLength)
        {
            errors.Add(new(
                BillValidationErrorCode.BillIdInvalidLength,
                $"Bill ID must have {Digits.MinIdLength} to {Digits.MaxIdLength} digits (excluding leading zeros)."));
            return null;
        }

        var subscriptionId = int.Parse(stripped[..^5], CultureInfo.InvariantCulture);
        var companyCode = int.Parse(stripped[^5..^2], CultureInfo.InvariantCulture);
        var serviceCode = stripped[^2] - '0';
        var checkDigit = stripped[^1] - '0';

        if (global::IranBills.CheckDigit.Compute(stripped[..^1]) != checkDigit)
        {
            errors.Add(new(BillValidationErrorCode.BillIdInvalidCheckDigit, "Bill ID check digit is invalid."));
            return null;
        }

        return new BillId(subscriptionId, companyCode, serviceCode, checkDigit);
    }

    private static string Body(int subscriptionId, int companyCode, int serviceCode) =>
        string.Create(CultureInfo.InvariantCulture, $"{subscriptionId}{companyCode:D3}{serviceCode}");
}
