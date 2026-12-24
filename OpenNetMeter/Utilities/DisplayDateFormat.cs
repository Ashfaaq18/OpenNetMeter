using System;
using System.Globalization;
using OpenNetMeter.Localization;

namespace OpenNetMeter.Utilities;

/// <summary>
/// The date/time text shown in the UI and in exported reports, e.g. "22 Oct 2026" and "22 Oct 2026, 14:05".
/// The order follows the app's language, the clock (12 or 24 hours) the user's Windows region.
/// </summary>
internal static class DisplayDateFormat
{
    public static string Date(DateTime value) =>
        value.ToString(Strings.Format_Date, CultureInfo.CurrentCulture);

    public static string DateTime(DateTime value) =>
        Localizer.Format(Strings.Format_DateTime, Date(value), value.ToString("t", CultureInfo.CurrentCulture));

    /// <summary>A day with its weekday and no year, e.g. "Thu, Oct 22".</summary>
    public static string WeekdayDate(DateTime value) =>
        value.ToString(Strings.Format_WeekdayDate, CultureInfo.CurrentCulture);

    /// <summary>A day without its year, for use inside a sentence, e.g. "22 Oct".</summary>
    public static string DayMonth(DateTime value) =>
        value.ToString(Strings.Format_DayMonth, CultureInfo.CurrentCulture);
}
