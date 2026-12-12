namespace VeterinerKlinigi.Services;

public static class AppointmentRules
{
    // Randevu saatlerinin artış aralığı
    public const int SlotIntervalMinutes = 15;

    // En fazla kaç gün sonrasına randevu alınabilir
    public const int MaxBookingDays = 60;

    // Türkiye saatine göre güncel zamanı getir
    public static DateTime GetClinicNow()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Istanbul");

        var localTime = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            timeZone);

        return DateTime.SpecifyKind(
            localTime,
            DateTimeKind.Unspecified);
    }

    // İki randevunun çakışıp çakışmadığını kontrol et
    public static bool Overlaps(
        DateTime firstStart,
        DateTime firstEnd,
        DateTime secondStart,
        DateTime secondEnd)
    {
        return firstStart < secondEnd &&
               firstEnd > secondStart;
    }

    // Randevunun bitiş saatini hesapla
    public static DateTime CalculateEndTime(
        DateTime startTime,
        int durationMinutes)
    {
        return startTime.AddMinutes(durationMinutes);
    }

    // Randevu tarihinin geçerli olup olmadığını kontrol et
    public static bool IsValidBookingDate(
        DateOnly date,
        DateOnly today)
    {
        return date >= today &&
               date <= today.AddDays(MaxBookingDays);
    }
}