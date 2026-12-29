namespace DistriFlow.Application.Orders.Queries;

internal static class OrderCalendar
{
    internal static (DateOnly Date, DateTime FromUtc, DateTime UntilUtc) Today(
        DateTime nowUtc, TimeZoneInfo timeZone)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone));
        return (today, StartOfDayUtc(today, timeZone), StartOfNextDayUtc(today, timeZone));
    }

    internal static (DateTime? FromUtc, DateTime? ToUtc) InclusiveRange(
        DateOnly? from, DateOnly? to, TimeZoneInfo timeZone)
    {
        // The repository accepts inclusive UTC bounds, including for direct UTC requests.
        return (from.HasValue ? StartOfDayUtc(from.Value, timeZone) : null,
            to.HasValue ? StartOfNextDayUtc(to.Value, timeZone).AddTicks(-1) : null);
    }

    private static DateTime StartOfNextDayUtc(DateOnly date, TimeZoneInfo timeZone)
        => StartOfDayUtc(date.AddDays(1), timeZone);

    private static DateTime StartOfDayUtc(DateOnly date, TimeZoneInfo timeZone)
    {
        var midnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        // Some zones advance their clocks at midnight. Use the first valid instant of that day.
        while (timeZone.IsInvalidTime(midnight))
            midnight = midnight.AddMinutes(1);

        if (timeZone.IsAmbiguousTime(midnight))
            return new DateTimeOffset(midnight, timeZone.GetAmbiguousTimeOffsets(midnight).Max()).UtcDateTime;

        return TimeZoneInfo.ConvertTimeToUtc(midnight, timeZone);
    }
}
