namespace IranBills.Tests;

public class BillTests
{
    // Standard example (docs/bill.pdf) with the bill ID check digit corrected
    // (the PDF prints 772263913142 / 25100068 / 07722639131420000025100068).
    private const string SampleBillId = "772263913143";
    private const string SamplePaymentId = "25100065";
    private const string SampleBarcode = "07722639131430000025100065";

    [Fact]
    public void Create_MatchesStandardExample()
    {
        var bill = Bill.Create(7722639, 131, ServiceType.Landline, 251_000, yearCode: 0, periodCode: 0);

        Assert.Equal(SampleBillId, bill.BillId.ToString());
        Assert.Equal(SamplePaymentId, bill.PaymentId.ToString());
        Assert.Equal(SampleBarcode, bill.Barcode);
        Assert.Equal(Bill.BarcodeLength, bill.Barcode.Length);
    }

    [Fact]
    public void Validate_PdfPairAsPrinted_FailsOnlyOnBillIdCheckDigit()
    {
        // The PDF's payment ID is consistent with Annex 2, but its bill ID check digit is not.
        var result = Bill.Validate("772263913142", "25100068");
        Assert.Equal(BillValidationErrorCode.BillIdInvalidCheckDigit, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void Create_FromBillId_EqualsCreateFromParts()
    {
        var billId = BillId.Create(1234567, 41, ServiceType.Electricity);
        Assert.Equal(
            Bill.Create(1234567, 41, ServiceType.Electricity, 1_250_000, 5, 3),
            Bill.Create(billId, 1_250_000, 5, 3));
    }

    [Fact]
    public void Create_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Bill.Create(0, 1, ServiceType.Gas, 1_000, 1, 1));
        Assert.Throws<ArgumentException>(() => Bill.Create(1, 1, ServiceType.Gas, 1_500, 1, 1));
        Assert.Throws<ArgumentNullException>(() => Bill.Create(null!, 1_000, 1, 1));
    }

    [Theory]
    [InlineData(1, 0, ServiceType.Water, 1_000L, 0, 0)]
    [InlineData(99_999_999, 999, ServiceType.TrafficFines, 99_999_999_000L, 9, 99)]
    [InlineData(4_501_234, 41, ServiceType.Electricity, 3_456_000L, 4, 6)]
    [InlineData(80_000, 7, ServiceType.Tax, 120_000_000L, 3, 12)]
    public void Create_ThenParse_RoundTrips(int subscriptionId, int companyCode, ServiceType type, long amount, int year, int period)
    {
        var bill = Bill.Create(subscriptionId, companyCode, type, amount, year, period);

        var parsed = Bill.Parse(bill.BillId.ToString(), bill.PaymentId.ToString());
        Assert.Equal(bill, parsed);
        Assert.Equal(bill, Bill.ParseBarcode(bill.Barcode));
        Assert.Equal(bill, Bill.Parse(bill.BillId.ToPaddedString(), bill.PaymentId.ToPaddedString()));

        Assert.Equal(subscriptionId, parsed.BillId.SubscriptionId);
        Assert.Equal(companyCode, parsed.BillId.CompanyCode);
        Assert.Equal(type, parsed.BillId.ServiceType);
        Assert.Equal(amount, parsed.PaymentId.Amount);
        Assert.Equal(year, parsed.PaymentId.YearCode);
        Assert.Equal(period, parsed.PaymentId.PeriodCode);
    }

    [Fact]
    public void Validate_Valid_ReturnsBill()
    {
        var result = Bill.Validate(SampleBillId, SamplePaymentId);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.NotNull(result.Bill);
        Assert.Equal(251_000, result.Bill.PaymentId.Amount);
        Assert.Equal(ServiceType.Landline, result.Bill.BillId.ServiceType);
        Assert.True(Bill.IsValid(SampleBillId, SamplePaymentId));
    }

    [Fact]
    public void Validate_WrongSecondCheckDigit_IsReported()
    {
        var result = Bill.Validate(SampleBillId, "25100067");

        Assert.False(result.IsValid);
        Assert.Null(result.Bill);
        Assert.Equal(BillValidationErrorCode.PaymentIdInvalidCheckDigit2, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void Validate_PaymentIdOfAnotherBill_IsReported()
    {
        var other = Bill.Create(1111, 222, ServiceType.Gas, 251_000, 0, 0);
        var result = Bill.Validate(SampleBillId, other.PaymentId.ToString());

        Assert.Equal(BillValidationErrorCode.PaymentIdInvalidCheckDigit2, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void Validate_ReportsErrorsOfBothIds()
    {
        var result = Bill.Validate("772263913142", "abc");

        Assert.False(result.IsValid);
        Assert.Collection(
            result.Errors,
            e => Assert.Equal(BillValidationErrorCode.BillIdInvalidCheckDigit, e.Code),
            e => Assert.Equal(BillValidationErrorCode.PaymentIdInvalidFormat, e.Code));
        Assert.All(result.Errors, e => Assert.False(string.IsNullOrWhiteSpace(e.Message)));
    }

    [Fact]
    public void Errors_AreReadOnly()
    {
        var result = Bill.Validate(null, null);
        Assert.False(result.Errors is List<BillValidationError>);
        Assert.Throws<NotSupportedException>(() => ((IList<BillValidationError>)result.Errors).Clear());

        var ex = Assert.Throws<BillFormatException>(() => Bill.Parse("1", "1"));
        Assert.Throws<NotSupportedException>(() => ((IList<BillValidationError>)ex.Errors).Clear());
    }

    [Fact]
    public void Validate_Nulls_AreReportedNotThrown()
    {
        var result = Bill.Validate(null, null);
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void Parse_Invalid_ThrowsWithAllErrors()
    {
        var ex = Assert.Throws<BillFormatException>(() => Bill.Parse("12", "25100067"));
        Assert.Collection(
            ex.Errors,
            e => Assert.Equal(BillValidationErrorCode.BillIdInvalidLength, e.Code));
        Assert.Contains("Bill ID", ex.Message);
    }

    [Fact]
    public void TryParse_ReturnsResult()
    {
        Assert.True(Bill.TryParse(SampleBillId, SamplePaymentId, out var bill));
        Assert.Equal(SampleBarcode, bill.Barcode);

        Assert.False(Bill.TryParse(SampleBillId, "25100067", out var invalid));
        Assert.Null(invalid);
    }

    [Fact]
    public void ParseBarcode_InterpretsStandardExample()
    {
        var bill = Bill.ParseBarcode(SampleBarcode);

        Assert.Equal(SampleBillId, bill.BillId.ToString());
        Assert.Equal(SamplePaymentId, bill.PaymentId.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0772263913142000002510006")] // 25 digits
    [InlineData("077226391314200000251000680")] // 27 digits
    [InlineData("0772263913142000002510006x")]
    public void ValidateBarcode_BadFormat_IsReported(string? barcode)
    {
        var result = Bill.ValidateBarcode(barcode);
        Assert.Equal(BillValidationErrorCode.BarcodeInvalidFormat, Assert.Single(result.Errors).Code);
        Assert.False(Bill.TryParseBarcode(barcode, out _));
        Assert.Throws<BillFormatException>(() => Bill.ParseBarcode(barcode!));
    }

    [Fact]
    public void ValidateBarcode_BadCheckDigit_IsReported()
    {
        var result = Bill.ValidateBarcode("07722639131430000025100067");
        Assert.Equal(BillValidationErrorCode.PaymentIdInvalidCheckDigit2, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void WithAmount_KeepsBillIdYearAndPeriod()
    {
        var bill = Bill.Parse(SampleBillId, SamplePaymentId);
        var changed = bill.WithAmount(54_000);

        Assert.Equal(bill.BillId, changed.BillId);
        Assert.Equal(54_000, changed.PaymentId.Amount);
        Assert.Equal(0, changed.PaymentId.YearCode);
        Assert.Equal(0, changed.PaymentId.PeriodCode);
        Assert.True(Bill.IsValid(changed.BillId.ToString(), changed.PaymentId.ToString()));
        Assert.Throws<ArgumentException>(() => bill.WithAmount(54_100));
    }
}
