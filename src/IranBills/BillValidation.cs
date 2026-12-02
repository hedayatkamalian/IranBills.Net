namespace IranBills;

/// <summary>Why a bill ID, payment ID or barcode was rejected.</summary>
public enum BillValidationErrorCode
{
    /// <summary>The bill ID is empty or contains characters other than digits.</summary>
    BillIdInvalidFormat,

    /// <summary>The bill ID is too short or too long.</summary>
    BillIdInvalidLength,

    /// <summary>The bill ID check digit does not match.</summary>
    BillIdInvalidCheckDigit,

    /// <summary>The payment ID is empty or contains characters other than digits.</summary>
    PaymentIdInvalidFormat,

    /// <summary>The payment ID is too short or too long.</summary>
    PaymentIdInvalidLength,

    /// <summary>The first payment ID check digit (over the payment ID itself) does not match.</summary>
    PaymentIdInvalidCheckDigit1,

    /// <summary>The second payment ID check digit (over bill ID + payment ID) does not match.</summary>
    PaymentIdInvalidCheckDigit2,

    /// <summary>The barcode is not exactly 26 digits.</summary>
    BarcodeInvalidFormat,
}

/// <summary>A single validation problem.</summary>
/// <param name="Code">Machine-readable reason.</param>
/// <param name="Message">Human-readable description (English).</param>
public sealed record BillValidationError(BillValidationErrorCode Code, string Message);

/// <summary>The outcome of validating a bill ID / payment ID pair.</summary>
public sealed class BillValidationResult
{
    internal BillValidationResult(Bill? bill, IReadOnlyList<BillValidationError> errors)
    {
        Bill = bill;
        Errors = Array.AsReadOnly(errors.ToArray());
    }

    /// <summary>True when there are no errors; <see cref="Bill"/> is then set.</summary>
    public bool IsValid => Bill is not null;

    /// <summary>The parsed bill when valid; otherwise null.</summary>
    public Bill? Bill { get; }

    /// <summary>Every problem found (empty when valid).</summary>
    public IReadOnlyList<BillValidationError> Errors { get; }
}

/// <summary>Thrown by the <c>Parse</c> methods when the input is not valid.</summary>
public sealed class BillFormatException : FormatException
{
    /// <summary>Creates the exception from the validation errors found.</summary>
    public BillFormatException(IReadOnlyList<BillValidationError> errors)
        : base(string.Join(" ", errors.Select(e => e.Message)))
    {
        Errors = Array.AsReadOnly(errors.ToArray());
    }

    /// <summary>Every problem found.</summary>
    public IReadOnlyList<BillValidationError> Errors { get; }
}
