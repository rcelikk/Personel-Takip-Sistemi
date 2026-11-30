namespace PersonelTakip.Api.Services;

// Şirketin yerel saati (Türkiye). Container UTC ile çalıştığı için
// "bugün" ve "şu an" bilgisini buradan alıyoruz.
public interface ICompanyClock
{
    DateOnly Today { get; }
    TimeOnly Now { get; }
}

public class CompanyClock : ICompanyClock
{
    private static readonly TimeZoneInfo Zone = ResolveZone();

    private static TimeZoneInfo ResolveZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        }
        catch
        {
            // Saat dilimi verisi bulunamazsa: Türkiye sabit UTC+3
            return TimeZoneInfo.CreateCustomTimeZone("Turkey", TimeSpan.FromHours(3), "Türkiye", "Türkiye");
        }
    }

    private static DateTime LocalNow => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

    public DateOnly Today => DateOnly.FromDateTime(LocalNow);
    public TimeOnly Now => TimeOnly.FromDateTime(LocalNow);
}
