namespace IranBills.Tests;

public class PaymentIdTests
{
    // Standard example (docs/bill.pdf): payment ID 25100068 belongs to bill ID 772263913142
    // as printed; with the bill ID check digit corrected (772263913143) it becomes 25100065.
    private static readonly BillId SampleBillId = BillId.Parse("772263913143");
    private const string SamplePaymentId = "25100065";

    [Fact]
    public void Create_MatchesStandardExample()
    {
        var id = PaymentId.Create(SampleBillId, 251_000, yearCode: 0, periodCode: 0);

        Assert.Equal(SamplePaymentId, id.ToString());
        Assert.Equal(6, id.CheckDigit1);
        Assert.Equal(5, id.CheckDigit2);
        Assert.Equal("0000025100065", id.ToPaddedString());
    }

    [Fact]
    public void Create_StandardAmountExamples()
    {
        // "54,000 rials -> 54" and "546,884,000 rials -> 546884"
        Assert.StartsWith("54", PaymentId.Create(SampleBillId, 54_000, 5, 2).ToString());
        Assert.StartsWith("546884", PaymentId.Create(SampleBillId, 546_884_000, 5, 2).ToString());
    }

    [Fact]
    public void Create_PadsPeriodToTwoDigits()
    {
        var id = PaymentId.Create(SampleBillId, 1_000, 3, 2);
        Assert.Equal("1302", id.ToString()[..4]);
    }

    [Fact]
    public void Create_AcceptsBoundaryValues()
    {
        var max = PaymentId.Create(SampleBillId, PaymentId.MaxAmount, 9, 99);
        Assert.Equal(13, max.ToString().Length);

        var min = PaymentId.Create(SampleBillId, PaymentId.MinAmount, 0, 0);
        Assert.Equal(6, min.ToString().Length);
    }

    [Theory]
    [InlineData(0L, 1, 1)]
    [InlineData(-1_000L, 1, 1)]
    [InlineData(100_000_000_000L, 1, 1)]
    [InlineData(1_000L, -1, 1)]
    [InlineData(1_000L, 10, 1)]
    [InlineData(1_000L, 1, -1)]
    [InlineData(1_000L, 1, 100)]
    public void Create_OutOfRange_Throws(long amount, int yearCode, int periodCode) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PaymentId.Create(SampleBillId, amount, yearCode, periodCode));

    [Theory]
    [InlineData(54_500L)]
    [InlineData(1_001L)]
    public void Create_AmountNotMultipleOfThousand_Throws(long amount)
    {
        var ex = Assert.Throws<ArgumentException>(() => PaymentId.Create(SampleBillId, amount, 1, 1));
        Assert.Equal("amount", ex.ParamName);
    }

    [Fact]
    public void Create_NullBillId_Throws() =>
        Assert.Throws<ArgumentNullException>(() => PaymentId.Create(null!, 1_000, 1, 1));

    [Fact]
    public void Parse_InterpretsAllParts()
    {
        var id = PaymentId.Parse(SamplePaymentId);

        Assert.Equal(251_000, id.Amount);
        Assert.Equal(251, id.AmountInThousands);
        Assert.Equal(0, id.YearCode);
        Assert.Equal(0, id.PeriodCode);
        Assert.Equal(6, id.CheckDigit1);
        Assert.Equal(5, id.CheckDigit2);
    }

    [Theory]
    [InlineData("0000025100065")]
    [InlineData(" 25100065 ")]
    [InlineData("۲۵۱۰۰۰۶۵")]
    public void Parse_AcceptsLeadingZerosWhitespaceAndPersianDigits(string input) =>
        Assert.Equal(SamplePaymentId, PaymentId.Parse(input).ToString());

    [Fact]
    public void Parse_DoesNotVerifySecondCheckDigit()
    {
        // Only the last digit changed: check digit 1 still valid.
        Assert.True(PaymentId.TryParse("25100067", out var id));
        Assert.Equal(7, id.CheckDigit2);
    }

    [Theory]
    [InlineData(null, BillValidationErrorCode.PaymentIdInvalidFormat)]
    [InlineData("", BillValidationErrorCode.PaymentIdInvalidFormat)]
    [InlineData("25x00068", BillValidationErrorCode.PaymentIdInvalidFormat)]
    [InlineData("12345", BillValidationErrorCode.PaymentIdInvalidLength)]
    [InlineData("0012345", BillValidationErrorCode.PaymentIdInvalidLength)]
    [InlineData("12345678901234", BillValidationErrorCode.PaymentIdInvalidLength)]
    [InlineData("25100078", BillValidationErrorCode.PaymentIdInvalidCheckDigit1)]
    [InlineData("26100068", BillValidationErrorCode.PaymentIdInvalidCheckDigit1)]
    public void Parse_Invalid_ThrowsWithCode(string? input, BillValidationErrorCode code)
    {
        var ex = Assert.Throws<BillFormatException>(() => PaymentId.Parse(input!));
        Assert.Equal(code, Assert.Single(ex.Errors).Code);
        Assert.False(PaymentId.TryParse(input, out var result));
        Assert.Null(result);
    }
}
