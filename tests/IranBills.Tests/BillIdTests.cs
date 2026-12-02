namespace IranBills.Tests;

public class BillIdTests
{
    // Standard example (docs/bill.pdf) with its check digit corrected: the PDF prints
    // 772263913142, but the Annex 1 algorithm gives 3 as the last digit.
    private const string SampleBillId = "772263913143";

    [Fact]
    public void Create_MatchesStandardExample()
    {
        var id = BillId.Create(7722639, 131, ServiceType.Landline);

        Assert.Equal(SampleBillId, id.ToString());
        Assert.Equal(3, id.CheckDigit);
        Assert.Equal("0772263913143", id.ToPaddedString());
    }

    [Fact]
    public void Create_PadsCompanyCodeToThreeDigits()
    {
        var id = BillId.Create(1, 5, ServiceType.Water);
        Assert.StartsWith("10051", id.ToString());
        Assert.Equal(6, id.ToString().Length);
    }

    [Fact]
    public void Create_AcceptsBoundaryValues()
    {
        var max = BillId.Create(BillId.MaxSubscriptionId, BillId.MaxCompanyCode, ServiceType.TrafficFines);
        Assert.Equal(13, max.ToString().Length);
        Assert.Equal(max, BillId.Parse(max.ToString()));

        var min = BillId.Create(BillId.MinSubscriptionId, 0, (ServiceType)0);
        Assert.Equal(6, min.ToString().Length);
        Assert.Equal(min, BillId.Parse(min.ToString()));
    }

    [Theory]
    [InlineData(0, 100, 1)]
    [InlineData(-1, 100, 1)]
    [InlineData(100_000_000, 100, 1)]
    [InlineData(1, -1, 1)]
    [InlineData(1, 1000, 1)]
    [InlineData(1, 100, -1)]
    [InlineData(1, 100, 10)]
    public void Create_OutOfRange_Throws(int subscriptionId, int companyCode, int serviceCode) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BillId.Create(subscriptionId, companyCode, (ServiceType)serviceCode));

    [Fact]
    public void Parse_InterpretsAllParts()
    {
        var id = BillId.Parse(SampleBillId);

        Assert.Equal(7722639, id.SubscriptionId);
        Assert.Equal(131, id.CompanyCode);
        Assert.Equal(4, id.ServiceCode);
        Assert.Equal(ServiceType.Landline, id.ServiceType);
        Assert.Equal("تلفن ثابت", id.ServiceTypeName);
        Assert.Equal(3, id.CheckDigit);
    }

    [Theory]
    [InlineData("0772263913143")]
    [InlineData("  772263913143 ")]
    [InlineData("۷۷۲۲۶۳۹۱۳۱۴۳")]
    [InlineData("٧٧٢٢٦٣٩١٣١٤٣")]
    public void Parse_AcceptsLeadingZerosWhitespaceAndPersianDigits(string input)
    {
        var id = BillId.Parse(input);
        Assert.Equal(SampleBillId, id.ToString());
    }

    [Fact]
    public void Parse_UnknownServiceDigit_IsAccepted()
    {
        var created = BillId.Create(1234, 56, (ServiceType)7);
        var parsed = BillId.Parse(created.ToString());

        Assert.Equal(7, parsed.ServiceCode);
        Assert.False(parsed.ServiceType.IsKnown());
        Assert.Equal("نامشخص", parsed.ServiceTypeName);
    }

    [Theory]
    [InlineData(null, BillValidationErrorCode.BillIdInvalidFormat)]
    [InlineData("", BillValidationErrorCode.BillIdInvalidFormat)]
    [InlineData("   ", BillValidationErrorCode.BillIdInvalidFormat)]
    [InlineData("77226391314a", BillValidationErrorCode.BillIdInvalidFormat)]
    [InlineData("7722-63913142", BillValidationErrorCode.BillIdInvalidFormat)]
    [InlineData("12345", BillValidationErrorCode.BillIdInvalidLength)]
    [InlineData("0000012345", BillValidationErrorCode.BillIdInvalidLength)]
    [InlineData("000000", BillValidationErrorCode.BillIdInvalidLength)]
    [InlineData("00772263913143", BillValidationErrorCode.BillIdInvalidLength)]
    [InlineData("12345678901234", BillValidationErrorCode.BillIdInvalidLength)]
    [InlineData("772263913142", BillValidationErrorCode.BillIdInvalidCheckDigit)] // as printed in the PDF
    [InlineData("772263913243", BillValidationErrorCode.BillIdInvalidCheckDigit)]
    public void Parse_Invalid_ThrowsWithCode(string? input, BillValidationErrorCode code)
    {
        var ex = Assert.Throws<BillFormatException>(() => BillId.Parse(input!));
        Assert.Equal(code, Assert.Single(ex.Errors).Code);
        Assert.False(BillId.IsValid(input));
        Assert.False(BillId.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Fact]
    public void TryParse_Valid_ReturnsTrue()
    {
        Assert.True(BillId.TryParse(SampleBillId, out var id));
        Assert.Equal(7722639, id.SubscriptionId);
        Assert.True(BillId.IsValid(SampleBillId));
    }

    [Fact]
    public void Equality_IsByValue()
    {
        Assert.Equal(BillId.Parse(SampleBillId), BillId.Create(7722639, 131, ServiceType.Landline));
        Assert.NotEqual(BillId.Parse(SampleBillId), BillId.Create(7722639, 132, ServiceType.Landline));
    }
}
