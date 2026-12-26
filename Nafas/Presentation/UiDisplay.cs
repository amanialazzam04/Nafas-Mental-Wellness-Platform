using System.Globalization;

namespace Nafas.Presentation;

public static class UiDisplay
{
    private static readonly TimeZoneInfo Jordan = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");
    private static readonly CultureInfo Arabic = CultureInfo.GetCultureInfo("ar-JO");
    public static string Date(DateTimeOffset value, bool arabic) =>
        TimeZoneInfo.ConvertTime(value, Jordan).ToString(arabic ? "dddd، d MMMM yyyy · h:mm tt" : "dddd, d MMMM yyyy · h:mm tt", arabic ? Arabic : English);
    public static string Day(DateTimeOffset value, bool arabic) =>
        TimeZoneInfo.ConvertTime(value, Jordan).ToString(arabic ? "dddd، d MMMM yyyy" : "dddd, d MMMM yyyy", arabic ? Arabic : English);
    public static string Time(DateTimeOffset value, bool arabic) =>
        TimeZoneInfo.ConvertTime(value, Jordan).ToString("h:mm tt", arabic ? Arabic : English);
    public static string Amount(decimal value) => value.ToString("0.00#", CultureInfo.InvariantCulture);
    public static string StatusArabic(string status) => status switch
    {
        "Pending" => "معلق", "Accepted" => "مقبول", "Scheduled" => "مجدول",
        "Confirmed" => "مؤكد", "Awaiting payment" => "بانتظار الدفع", "Reserved" => "محجوز مؤقتًا",
        "Completed" => "مكتمل", "Cancelled" => "ملغى", "Rejected" or "Declined" => "مرفوض",
        "Expired" => "منتهي", "Approved" => "معتمد", "Revoked" => "مسحوب",
        "Verified" => "موثّق", "Failed" => "فشل", "Refunded" => "مسترد", "Processing" => "قيد المعالجة",
        _ => status
    };
    public static string StatusClass(string status) => status switch
    {
        "Accepted" or "Confirmed" or "Completed" or "Approved" or "Verified" => "positive",
        "Pending" or "Awaiting payment" or "Reserved" => "pending",
        "Cancelled" or "Rejected" or "Declined" or "Expired" or "Revoked" => "muted",
        _ => "info"
    };
}
