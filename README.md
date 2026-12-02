# IranBills.Net

[![CI](https://github.com/hedayatkamalian/IranBills.Net/actions/workflows/ci.yml/badge.svg)](https://github.com/hedayatkamalian/IranBills.Net/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/IranBills.svg)](https://www.nuget.org/packages/IranBills)

<div dir="rtl">

کتابخانه‌ای ساده برای **تولید، اعتبارسنجی و تفسیر شناسه قبض و شناسه پرداخت** قبوض خدماتی ایران
(آب، برق، گاز، تلفن، شهرداری و…) مطابق «مستندات طرح هماهنگ پرداخت الکترونیکی قبوض» کمیسیون انفورماتیک بانک‌ها.

📄 متن کامل سند استاندارد: [docs/bill.pdf](https://github.com/hedayatkamalian/IranBills.Net/blob/main/docs/bill.pdf)

[English](#english)

## نصب

</div>

```bash
dotnet add package IranBills
```

<div dir="rtl">

نیازمند .NET 8 یا بالاتر.

## ساختار شناسه‌ها

جزئیات کامل در [سند استاندارد](https://github.com/hedayatkamalian/IranBills.Net/blob/main/docs/bill.pdf) آمده است: بخش «راهنمای درج شناسه و بارکد»، پیوست ۱ (رقم کنترلی) و پیوست ۲ (رقم کنترلی دوم شناسه پرداخت).

| شناسه قبض | کد پرونده (۱ تا ۸ رقم) | کد شرکت تابعه (۳ رقم) | کد نوع خدمت (۱ رقم) | رقم کنترلی (۱ رقم) |
|---|---|---|---|---|

| شناسه پرداخت | مبلغ به هزار ریال (تا ۸ رقم) | کد سال (۱ رقم) | کد دوره (۲ رقم) | رقم کنترلی ۱ | رقم کنترلی ۲ |
|---|---|---|---|---|---|

- رقم‌های کنترلی با الگوریتم پیمانه ۱۱ (ضرایب ۲ تا ۷ از راست) محاسبه می‌شوند.
- رقم کنترلی ۲ روی «شناسه قبض + شناسه پرداخت» محاسبه می‌شود، پس شناسه پرداخت فقط همراه شناسه قبض کاملاً معتبرسنجی می‌شود.
- بارکد: ۲۶ رقم، یعنی شناسه قبض و شناسه پرداخت هر کدام با صفر تا ۱۳ رقم پر شده‌اند.

| کد | نوع خدمت |
|---|---|
| 1 | آب (`Water`) |
| 2 | برق (`Electricity`) |
| 3 | گاز (`Gas`) |
| 4 | تلفن ثابت (`Landline`) |
| 5 | تلفن همراه (`Mobile`) |
| 6 | شهرداری (`Municipality`) |
| 8 | مالیات (`Tax`) |
| 9 | جرایم رانندگی (`TrafficFines`) |

## تولید قبض

</div>

```csharp
using IranBills;

var bill = Bill.Create(
    subscriptionId: 7722639,          // کد پرونده
    companyCode: 131,                 // کد شرکت تابعه
    serviceType: ServiceType.Landline,
    amount: 251_000,                  // مبلغ به ریال (مضرب ۱۰۰۰)
    yearCode: 0,                      // رقم یکان سال
    periodCode: 0);                   // دوره

Console.WriteLine(bill.BillId);     // 772263913143
Console.WriteLine(bill.PaymentId);  // 25100065
Console.WriteLine(bill.Barcode);    // 07722639131430000025100065
```

<div dir="rtl">

مبلغی که مضرب ۱۰۰۰ ریال نباشد یا مقدارهای خارج از محدوده، `ArgumentException` می‌دهند.
برای تغییر مبلغ یک قبض موجود: `bill.WithAmount(54_000)`.

## اعتبارسنجی

</div>

```csharp
var result = Bill.Validate("772263913143", "25100065");

if (result.IsValid)
{
    var bill = result.Bill!;
}
else
{
    foreach (var error in result.Errors)
        Console.WriteLine($"{error.Code}: {error.Message}");
}

bool ok = Bill.IsValid("772263913143", "25100065");
bool billIdOk = BillId.IsValid("772263913143");   // فقط شناسه قبض
```

<div dir="rtl">

کدهای خطا (`BillValidationErrorCode`): قالب، طول و رقم کنترلی شناسه قبض؛ قالب، طول و رقم‌های کنترلی ۱ و ۲ شناسه پرداخت؛ و قالب بارکد.
ورودی می‌تواند صفرهای سمت چپ، فاصله در ابتدا و انتها، و رقم‌های فارسی یا عربی داشته باشد.

## تفسیر

</div>

```csharp
var bill = Bill.Parse("772263913143", "25100065");   // اگر نامعتبر باشد BillFormatException
// یا: Bill.TryParse(...)، Bill.ParseBarcode("07722639131430000025100065")

bill.BillId.SubscriptionId;    // 7722639
bill.BillId.CompanyCode;       // 131
bill.BillId.ServiceType;       // ServiceType.Landline
bill.BillId.ServiceTypeName;   // "تلفن ثابت"
bill.BillId.CheckDigit;        // 3

bill.PaymentId.Amount;             // 251000 (ریال)
bill.PaymentId.AmountInThousands;  // 251
bill.PaymentId.YearCode;           // 0
bill.PaymentId.PeriodCode;         // 0
bill.PaymentId.CheckDigit1;        // 6
bill.PaymentId.CheckDigit2;        // 5
```

<div dir="rtl">

> نکته: مثال داخل سند استاندارد (شناسه قبض `772263913142`) رقم کنترلی اشتباه دارد؛ طبق الگوریتم پیوست ۱، رقم کنترلی آن ۳ است.
> این کتابخانه الگوریتم را دنبال می‌کند، نه مثال سند را.

## انتشار نسخه جدید

۱. در GitHub یک Release با تگ نسخه بسازید (مثلاً `v1.2.0`).
۲. Workflow مربوط به انتشار، پروژه را build و تست می‌کند، پکیج را با همان نسخه می‌سازد، روی nuget.org منتشر می‌کند و فایل `.nupkg` را به Release پیوست می‌کند.
۳. پیش‌نیاز یک‌باره (Trusted Publishing، بدون API Key): در nuget.org یک policy از نوع GitHub Actions برای مخزن `hedayatkamalian/IranBills.Net` و فایل `publish.yml` بسازید و در GitHub یک secret با نام `NUGET_USER` (نام کاربری nuget.org) اضافه کنید.

</div>

---

## English

A small library to **generate, validate and interpret** Iranian utility bill identifiers:
the bill ID (شناسه قبض) and payment ID (شناسه پرداخت), as defined by the Iranian banks'
informatics commission standard. It targets .NET 8.

The full standard (in Persian) is in [docs/bill.pdf](https://github.com/hedayatkamalian/IranBills.Net/blob/main/docs/bill.pdf). The ID layout is in the bill ID and barcode guide; check digits are in annexes 1 and 2.

```bash
dotnet add package IranBills
```

### Generate

```csharp
var bill = Bill.Create(7722639, 131, ServiceType.Landline, amount: 251_000, yearCode: 0, periodCode: 0);
bill.BillId.ToString();     // "772263913143"
bill.PaymentId.ToString();  // "25100065"
bill.Barcode;               // "07722639131430000025100065" (26 digits, Code 128)
```

`amount` is in rials. It must be a multiple of 1,000 and lie between 1,000 and 99,999,999,000. Invalid arguments throw `ArgumentException`.

### Validate

```csharp
BillValidationResult result = Bill.Validate(billId, paymentId);
result.IsValid; result.Errors; result.Bill;
Bill.IsValid(billId, paymentId);
BillId.IsValid(billId);
```

Every problem is reported with a `BillValidationErrorCode` and an English message.
Leading zeros, surrounding whitespace and Persian or Arabic-Indic digits are accepted.
`PaymentId.Parse` checks only check digit 1. Check digit 2 also covers the bill ID, so use `Bill.Validate` or `Bill.Parse` to verify it.

### Interpret

```csharp
var bill = Bill.Parse(billId, paymentId);        // throws BillFormatException
Bill.TryParse(billId, paymentId, out var b);
Bill.ParseBarcode("07722639131430000025100065");

bill.BillId.SubscriptionId / CompanyCode / ServiceType / ServiceTypeName / CheckDigit
bill.PaymentId.Amount / AmountInThousands / YearCode / PeriodCode / CheckDigit1 / CheckDigit2
```

### Releasing

Publish a GitHub Release tagged `vX.Y.Z`. The `Publish NuGet package` workflow then builds and tests the code, packs it with that version, pushes it to nuget.org and attaches the `.nupkg` to the release.
It uses nuget.org Trusted Publishing, so no API key is stored. One-time setup: create a GitHub Actions trusted publishing policy on nuget.org for `hedayatkamalian/IranBills.Net` / `publish.yml`, and add the repository secret `NUGET_USER` (your nuget.org username).

## License

MIT
