namespace UnidadPastoral.Api.Services;

public static class CalendarTimeZones
{
    public const string DefaultId = "Europe/Brussels";

    public static DateTime ToUtc(DateTime localDateTime, TimeZoneInfo timeZone)
    {
        var value = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        while (timeZone.IsInvalidTime(value))
        {
            value = value.AddMinutes(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(value, timeZone);
    }

    public static DateOnly ToLocalDate(DateTime utcDateTime, string timeZoneId)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, Find(timeZoneId)));
    }

    public static string? Resolve(string? requestedTimeZoneId)
    {
        var timeZoneId = string.IsNullOrWhiteSpace(requestedTimeZoneId)
            ? DefaultId
            : requestedTimeZoneId.Trim();
        try
        {
            _ = Find(timeZoneId);
            return timeZoneId;
        }
        catch (TimeZoneNotFoundException)
        {
            return null;
        }
        catch (InvalidTimeZoneException)
        {
            return null;
        }
    }

    public static TimeZoneInfo Find(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException) when (timeZoneId == "Europe/Brussels")
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time");
        }
        catch (TimeZoneNotFoundException) when (timeZoneId == "Romance Standard Time")
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");
        }
    }
}
