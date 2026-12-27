using System.Globalization;

namespace Barbershop.Models;

public static class Display
{
    public static readonly TimeZoneInfo SalonZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    public static DateTime SalonTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), SalonZone);

    public static string Moment(DateTime utc) => SalonTime(utc).ToString("dd MMM yyyy, HH:mm", Polish);
    public static string Money(decimal price) => price.ToString("0.##", Polish) + " zł";

    public static string Status(ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "Oczekuje",
        ReservationStatus.Approved => "Zatwierdzona",
        ReservationStatus.Rejected => "Odrzucona",
        ReservationStatus.Cancelled => "Anulowana",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}
