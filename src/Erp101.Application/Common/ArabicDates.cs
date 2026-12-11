namespace Erp101.Application.Common;

/// <summary>
/// Dates written inside Arabic messages the screens show as they are (notifications, alerts): "6 كانون الأول 2026", the same month names
/// and Latin digits as the web app's date pipe (ar-SY), never the ISO form.
/// </summary>
public static class ArabicDates
{
    private static readonly string[] Months =
    [
        "كانون الثاني", "شباط", "آذار", "نيسان", "أيار", "حزيران", "تموز", "آب", "أيلول", "تشرين الأول", "تشرين الثاني", "كانون الأول",
    ];

    public static string Format(DateOnly date) => $"{date.Day} {Months[date.Month - 1]} {date.Year}";
}
