namespace IranBills;

/// <summary>
/// The type of utility service that issued a bill (کد نوع خدمت), stored as the
/// second-to-last digit of the bill ID.
/// </summary>
public enum ServiceType
{
    /// <summary>Water (آب).</summary>
    Water = 1,

    /// <summary>Electricity (برق).</summary>
    Electricity = 2,

    /// <summary>Gas (گاز).</summary>
    Gas = 3,

    /// <summary>Landline telephone (تلفن ثابت).</summary>
    Landline = 4,

    /// <summary>Mobile telephone (تلفن همراه).</summary>
    Mobile = 5,

    /// <summary>Municipality (شهرداری).</summary>
    Municipality = 6,

    /// <summary>Tax (مالیات).</summary>
    Tax = 8,

    /// <summary>Traffic fines (جرایم رانندگی).</summary>
    TrafficFines = 9,
}

/// <summary>Helpers for <see cref="ServiceType"/>.</summary>
public static class ServiceTypeExtensions
{
    /// <summary>
    /// Returns the Persian name of the service type, or «نامشخص» (unknown) for a
    /// code that is not a defined <see cref="ServiceType"/>.
    /// </summary>
    public static string GetPersianName(this ServiceType serviceType) => serviceType switch
    {
        ServiceType.Water => "آب",
        ServiceType.Electricity => "برق",
        ServiceType.Gas => "گاز",
        ServiceType.Landline => "تلفن ثابت",
        ServiceType.Mobile => "تلفن همراه",
        ServiceType.Municipality => "شهرداری",
        ServiceType.Tax => "مالیات",
        ServiceType.TrafficFines => "جرایم رانندگی",
        _ => "نامشخص",
    };

    /// <summary>Whether the value is one of the defined service types.</summary>
    public static bool IsKnown(this ServiceType serviceType) => Enum.IsDefined(serviceType);
}
