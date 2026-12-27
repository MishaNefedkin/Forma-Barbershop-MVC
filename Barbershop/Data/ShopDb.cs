using Barbershop.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Data;

public sealed class ShopDb(DbContextOptions<ShopDb> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<AppointmentSlot> Slots => Set<AppointmentSlot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    public IQueryable<Service> SelectableServices(int? currentServiceId = null) =>
        Services.AsNoTracking().Where(service => !service.IsArchived || service.Id == currentServiceId)
            .OrderBy(service => service.Id);

    public IQueryable<Reservation> BlockingReservations() =>
        Reservations.Where(reservation =>
            reservation.Status == ReservationStatus.Pending || reservation.Status == ReservationStatus.Approved);

    public IQueryable<AppointmentSlot> AvailableSlots(int? reservationId = null)
    {
        var now = DateTime.UtcNow;
        var blockingReservations = BlockingReservations();
        return Slots.AsNoTracking().Where(slot => slot.IsOpen && slot.StartsAtUtc > now &&
                !blockingReservations.Any(reservation => reservation.SlotId == slot.Id && reservation.Id != reservationId))
            .OrderBy(slot => slot.StartsAtUtc);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Name).HasMaxLength(80).IsRequired();
            entity.Property(s => s.Description).HasMaxLength(400).IsRequired();
            entity.Property(s => s.Price).HasPrecision(8, 2);
            entity.HasData(
                new Service { Id = 1, Name = "Strzyżenie włosów", Price = 80m, Description = "Konsultacja, strzyżenie maszynką lub nożyczkami i stylizacja na koniec." },
                new Service { Id = 2, Name = "Trymowanie brody", Price = 55m, Description = "Nadanie kształtu, wykończenie konturów i pielęgnacja olejkiem." },
                new Service { Id = 3, Name = "Włosy i broda", Price = 120m, Description = "Strzyżenie włosów i modelowanie brody podczas jednej wizyty." });
        });

        builder.Entity<AppointmentSlot>().HasIndex(s => s.StartsAtUtc).IsUnique();

        builder.Entity<Reservation>(entity =>
        {
            entity.Property(r => r.CustomerName).HasMaxLength(100).IsRequired();
            entity.Property(r => r.PhoneNumber).HasMaxLength(30);
            entity.Property(r => r.Price).HasPrecision(8, 2);
            entity.Property(r => r.Version).IsConcurrencyToken();
            entity.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Service).WithMany().HasForeignKey(r => r.ServiceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Slot).WithMany().HasForeignKey(r => r.SlotId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(r => r.SlotId).IsUnique()
                .HasFilter($"""
                    "Status" IN ({(int)ReservationStatus.Pending}, {(int)ReservationStatus.Approved})
                    """);
        });
    }
}
