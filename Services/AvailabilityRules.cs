namespace VeterinerKlinigi.Services;

public static class AvailabilityRules
{
    public static bool Overlaps(
        TimeOnly firstStart,
        TimeOnly firstEnd,
        TimeOnly secondStart,
        TimeOnly secondEnd)
    {
        return firstStart < secondEnd &&
               firstEnd > secondStart;
    }

    public static bool IsWithinWorkingHours(
        TimeOnly start,
        TimeOnly end,
        TimeOnly opening,
        TimeOnly closing)
    {
        return start >= opening &&
               end <= closing &&
               end > start;
    }
}