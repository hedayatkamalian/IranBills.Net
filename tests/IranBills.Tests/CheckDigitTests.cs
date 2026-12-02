namespace IranBills.Tests;

public class CheckDigitTests
{
    [Theory]
    [InlineData("167703625", 3)] // Annex 1 example
    [InlineData("77226391314", 3)] // bill ID body of the standard's example (the PDF prints 2 by mistake)
    [InlineData("251000", 6)] // payment ID body of the standard's example
    [InlineData("7722639131422510006", 8)] // Annex 2 example
    public void Compute_MatchesStandardExamples(string digits, int expected) =>
        Assert.Equal(expected, CheckDigit.Compute(digits));

    [Theory]
    [InlineData("0", 0)] // 0*2=0, remainder 0 -> 0
    [InlineData("6", 0)] // 6*2=12, remainder 1 -> 0
    [InlineData("1", 9)] // 1*2=2, remainder 2 -> 11-2
    [InlineData("5", 1)] // 5*2=10, remainder 10 -> 11-10
    public void Compute_SingleDigit(string digits, int expected) =>
        Assert.Equal(expected, CheckDigit.Compute(digits));

    [Fact]
    public void Compute_WeightsCycleFromTwoToSeven()
    {
        // Seven ones: weights 2,3,4,5,6,7,2 = 29; 29 % 11 = 7; 11 - 7 = 4
        Assert.Equal(4, CheckDigit.Compute("1111111"));
    }

    [Fact]
    public void Compute_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => CheckDigit.Compute(null!));

    [Theory]
    [InlineData("")]
    [InlineData("12a4")]
    [InlineData("۱۲۳")]
    [InlineData(" 12")]
    public void Compute_InvalidInput_Throws(string digits) =>
        Assert.Throws<ArgumentException>(() => CheckDigit.Compute(digits));
}
