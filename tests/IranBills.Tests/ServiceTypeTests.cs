namespace IranBills.Tests;

public class ServiceTypeTests
{
    [Theory]
    [InlineData(ServiceType.Water, 1, "آب")]
    [InlineData(ServiceType.Electricity, 2, "برق")]
    [InlineData(ServiceType.Gas, 3, "گاز")]
    [InlineData(ServiceType.Landline, 4, "تلفن ثابت")]
    [InlineData(ServiceType.Mobile, 5, "تلفن همراه")]
    [InlineData(ServiceType.Municipality, 6, "شهرداری")]
    [InlineData(ServiceType.Tax, 8, "مالیات")]
    [InlineData(ServiceType.TrafficFines, 9, "جرایم رانندگی")]
    public void KnownTypes_HaveCodeAndPersianName(ServiceType type, int code, string name)
    {
        Assert.Equal(code, (int)type);
        Assert.Equal(name, type.GetPersianName());
        Assert.True(type.IsKnown());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void UnknownCodes_AreReportedAsUnknown(int code)
    {
        var type = (ServiceType)code;
        Assert.False(type.IsKnown());
        Assert.Equal("نامشخص", type.GetPersianName());
    }
}
