using System.Diagnostics.CodeAnalysis;

namespace IranBills;

/// <summary>
/// A utility bill: a <see cref="IranBills.BillId"/> and its matching
/// <see cref="IranBills.PaymentId"/>. Use <see cref="Create(int, int, ServiceType, long, int, int)"/>
/// to generate one, and <see cref="Parse"/> / <see cref="Validate"/> to read one.
/// </summary>
public sealed record Bill
{
    /// <summary>Length of the barcode (13-digit bill ID + 13-digit payment ID).</summary>
    public const int BarcodeLength = 26;

    private Bill(BillId billId, PaymentId paymentId)
    {
        BillId = billId;
        PaymentId = paymentId;
    }

    /// <summary>The bill ID and its parts.</summary>
    public BillId BillId { get; }

    /// <summary>The payment ID and its parts.</summary>
    public PaymentId PaymentId { get; }

    /// <summary>
    /// The 26-digit barcode content: bill ID then payment ID, each left-padded with
    /// zeros to 13 digits (printed as Code 128).
    /// </summary>
    public string Barcode => BillId.ToPaddedString() + PaymentId.ToPaddedString();

    /// <summary>Generates a bill (bill ID + payment ID) from its parts.</summary>
    /// <param name="subscriptionId">Subscription / file code, 1..99,999,999.</param>
    /// <param name="companyCode">Subsidiary company code, 0..999.</param>
    /// <param name="serviceType">Service type; any digit 0..9 is accepted.</param>
    /// <param name="amount">Amount in rials; a multiple of 1,000 between 1,000 and 99,999,999,000.</param>
    /// <param name="yearCode">Last digit of the issue year, 0..9.</param>
    /// <param name="periodCode">Billing period, 0..99.</param>
    /// <exception cref="ArgumentException">An argument is invalid or out of range.</exception>
    public static Bill Create(int subscriptionId, int companyCode, ServiceType serviceType, long amount, int yearCode, int periodCode) =>
        Create(BillId.Create(subscriptionId, companyCode, serviceType), amount, yearCode, periodCode);

    /// <summary>Generates a bill for an existing bill ID.</summary>
    /// <exception cref="ArgumentException">An argument is invalid or out of range.</exception>
    public static Bill Create(BillId billId, long amount, int yearCode, int periodCode) =>
        new(billId, PaymentId.Create(billId, amount, yearCode, periodCode));

    /// <summary>
    /// Validates a bill ID / payment ID pair and reports every problem found. On
    /// success <see cref="BillValidationResult.Bill"/> holds the parsed bill.
    /// </summary>
    public static BillValidationResult Validate(string? billId, string? paymentId)
    {
        var errors = new List<BillValidationError>();
        var parsedBillId = BillId.TryParseCore(billId, errors);
        var parsedPaymentId = PaymentId.TryParseCore(paymentId, errors);

        if (parsedBillId is not null && parsedPaymentId is not null && !parsedPaymentId.MatchesBillId(parsedBillId))
        {
            errors.Add(new(
                BillValidationErrorCode.PaymentIdInvalidCheckDigit2,
                "Payment ID second check digit is invalid (it does not match the bill ID)."));
        }

        return errors.Count == 0
            ? new BillValidationResult(new Bill(parsedBillId!, parsedPaymentId!), errors)
            : new BillValidationResult(null, errors);
    }

    /// <summary>Whether the bill ID / payment ID pair is valid.</summary>
    public static bool IsValid(string? billId, string? paymentId) => Validate(billId, paymentId).IsValid;

    /// <summary>Parses and fully validates a bill ID / payment ID pair.</summary>
    /// <exception cref="BillFormatException">The pair is not valid.</exception>
    public static Bill Parse(string billId, string paymentId)
    {
        var result = Validate(billId, paymentId);
        return result.Bill ?? throw new BillFormatException(result.Errors);
    }

    /// <summary>Parses a bill ID / payment ID pair without throwing.</summary>
    public static bool TryParse(string? billId, string? paymentId, [NotNullWhen(true)] out Bill? bill)
    {
        bill = Validate(billId, paymentId).Bill;
        return bill is not null;
    }

    /// <summary>Validates a 26-digit barcode and reports every problem found.</summary>
    public static BillValidationResult ValidateBarcode(string? barcode)
    {
        var digits = Digits.Normalize(barcode);
        if (digits is null || digits.Length != BarcodeLength)
        {
            return new BillValidationResult(null, new[]
            {
                new BillValidationError(BillValidationErrorCode.BarcodeInvalidFormat, $"Barcode must be exactly {BarcodeLength} digits."),
            });
        }

        return Validate(digits[..Digits.MaxIdLength], digits[Digits.MaxIdLength..]);
    }

    /// <summary>Parses and fully validates a 26-digit barcode.</summary>
    /// <exception cref="BillFormatException">The barcode is not valid.</exception>
    public static Bill ParseBarcode(string barcode)
    {
        var result = ValidateBarcode(barcode);
        return result.Bill ?? throw new BillFormatException(result.Errors);
    }

    /// <summary>Parses a 26-digit barcode without throwing.</summary>
    public static bool TryParseBarcode(string? barcode, [NotNullWhen(true)] out Bill? bill)
    {
        bill = ValidateBarcode(barcode).Bill;
        return bill is not null;
    }

    /// <summary>
    /// Returns a new bill with the same bill ID, year and period but a different
    /// amount (check digits recomputed).
    /// </summary>
    /// <exception cref="ArgumentException">The amount is invalid or out of range.</exception>
    public Bill WithAmount(long amount) => Create(BillId, amount, PaymentId.YearCode, PaymentId.PeriodCode);
}
