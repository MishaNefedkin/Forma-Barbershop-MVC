using System.ComponentModel.DataAnnotations;

namespace Barbershop.Models;

public class LoginForm
{
    [Required(ErrorMessage = "Podaj e-mail."), EmailAddress(ErrorMessage = "Podaj poprawny e-mail."), StringLength(254)]
    [Display(Name = "Adres e-mail")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Podaj hasło."), DataType(DataType.Password), StringLength(128)]
    [Display(Name = "Hasło")]
    public string Password { get; set; } = "";
}

public sealed class RegisterForm : LoginForm
{
    [Required(ErrorMessage = "Powtórz hasło."), DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Hasła muszą być takie same.")]
    [Display(Name = "Powtórz hasło")]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class ReservationForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz usługę.")]
    [Display(Name = "Usługa")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Wybierz termin.")]
    [Display(Name = "Godzina")]
    public int SlotId { get; set; }

    [Required(ErrorMessage = "Podaj imię i nazwisko."), StringLength(100)]
    [Display(Name = "Imię i nazwisko")]
    public string CustomerName { get; set; } = "";

    [Phone(ErrorMessage = "Podaj poprawny numer telefonu."), StringLength(30)]
    [Display(Name = "Telefon (opcjonalnie)")]
    public string? PhoneNumber { get; set; }

    public Guid Version { get; set; }
}

public sealed record ReservationServiceOption(int Id, string Name, decimal Price, bool IsArchived)
{
    public static ReservationServiceOption FromService(Service service, Reservation? current = null) =>
        new(service.Id, service.Name, current?.ServiceId == service.Id ? current.Price : service.Price, service.IsArchived);
}

public sealed record ReservationEditor(int? Id, ReservationForm Form,
    IReadOnlyList<ReservationServiceOption> Services, IReadOnlyList<AppointmentSlot> Slots, bool IsGuest = false);

public sealed record HomePage(IReadOnlyList<Service> Services, ReservationEditor? Booking);

public sealed class ServiceForm
{
    [Required(ErrorMessage = "Podaj nazwę."), StringLength(80)]
    [Display(Name = "Nazwa usługi")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Podaj opis."), StringLength(400)]
    [Display(Name = "Opis")]
    public string Description { get; set; } = "";

    [Range(typeof(decimal), "0.01", "9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Podaj cenę od 0,01 do 9999 zł.")]
    [Display(Name = "Cena (zł)")]
    public decimal Price { get; set; }
}

public sealed class SlotForm : IValidatableObject
{
    [Required(ErrorMessage = "Wybierz datę.")]
    [Display(Name = "Data")]
    public DateOnly? Day { get; set; }

    [Required(ErrorMessage = "Wybierz godzinę.")]
    [Display(Name = "Godzina rozpoczęcia")]
    public TimeOnly? Time { get; set; }

    [Display(Name = "Tryb dodawania")]
    public bool WholeDay { get; set; }

    [Display(Name = "Godzina, do której dodawać terminy")]
    public TimeOnly? EndTime { get; set; }

    [Range(1, 1439, ErrorMessage = "Podaj odstęp od 1 do 1439 minut.")]
    [Display(Name = "Odstęp między terminami (min)")]
    public int? IntervalMinutes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!WholeDay)
            yield break;

        if (EndTime is null)
            yield return new ValidationResult("Wybierz godzinę końcową.", [nameof(EndTime)]);
        if (IntervalMinutes is null)
            yield return new ValidationResult("Podaj odstęp między terminami.", [nameof(IntervalMinutes)]);

        if (Time is null || EndTime is null || IntervalMinutes is null ||
            IntervalMinutes is < 1 or > 1439)
            yield break;

        if (EndTime < Time)
            yield return new ValidationResult("Godzina końcowa nie może być wcześniejsza niż godzina rozpoczęcia.", [nameof(EndTime)]);
    }
}

public sealed record Dashboard(int Active, int Pending, int Approved, int Closed,
    IReadOnlyList<Reservation> Queue);

public sealed record SlotRow(int Id, DateTime StartsAtUtc, bool IsOpen, bool IsBooked);
