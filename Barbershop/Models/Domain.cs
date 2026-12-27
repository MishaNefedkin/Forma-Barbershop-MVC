using Microsoft.AspNetCore.Identity;

namespace Barbershop.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

public sealed class AppUser : IdentityUser;

public sealed class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public bool IsArchived { get; set; }
}

public sealed class AppointmentSlot
{
    public int Id { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public bool IsOpen { get; set; } = true;
}

public enum ReservationStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3
}

public sealed class Reservation
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public AppUser User { get; set; } = null!;
    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    public int SlotId { get; set; }
    public AppointmentSlot Slot { get; set; } = null!;
    public string CustomerName { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public decimal Price { get; set; }
    public ReservationStatus Status { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();

    public bool CanChange(DateTime now) =>
        (Status is ReservationStatus.Pending or ReservationStatus.Approved) && Slot.StartsAtUtc > now;
}
