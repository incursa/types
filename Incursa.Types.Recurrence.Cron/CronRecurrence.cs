namespace Incursa;

/// <summary>Parses and evaluates cron expressions using Cronos.</summary>
public static class CronRecurrence
{
    public static RecurringPeriod Parse(string expression)
    {
        _ = Cronos.CronExpression.Parse(expression);
        return new RecurringPeriod(expression);
    }

    public static Period GetPeriod(RecurringPeriod recurrence, DateTime startUtc)
    {
        Cronos.CronExpression expression = Cronos.CronExpression.Parse(recurrence.Expression);
        DateTime utcStart = startUtc.Kind == DateTimeKind.Utc ? startUtc : startUtc.ToUniversalTime();
        DateTime previous = expression.GetOccurrences(utcStart.AddDays(-60), utcStart, TimeZoneInfo.Utc).LastOrDefault();
        if (previous == default)
        {
            return default;
        }

        DateTimeOffset start = new(DateTime.SpecifyKind(previous, DateTimeKind.Utc));
        DateTimeOffset? end = expression.GetNextOccurrence(utcStart, TimeZoneInfo.Utc);
        return end.HasValue ? new Period(start, end.Value) : default;
    }
}
