using Barbershop.Data;
using Barbershop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Controllers;

[Authorize(Roles = Roles.User)]
public sealed class ReservationsController(ShopDb db, UserManager<AppUser> users) : Controller
{
    private const string FormPrefix = nameof(ReservationEditor.Form);
    private const string ServiceField = FormPrefix + "." + nameof(ReservationForm.ServiceId);
    private const string SlotField = FormPrefix + "." + nameof(ReservationForm.SlotId);

    private string CurrentUserId => users.GetUserId(User)!;

    private IQueryable<Reservation> OwnedReservations => db.Reservations.Where(r => r.UserId == CurrentUserId);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var reservations = await OwnedReservations.AsNoTracking()
            .Include(r => r.Service).Include(r => r.Slot)
            .OrderByDescending(r => r.Slot.StartsAtUtc).ToListAsync();
        return View(reservations);
    }

    [HttpGet]
    public Task<IActionResult> Create(int? serviceId, int? slotId) =>
        EditorAsync(new ReservationForm { ServiceId = serviceId ?? 0, SlotId = slotId ?? 0 });

    [HttpPost]
    public Task<IActionResult> Create([Bind(Prefix = FormPrefix)] ReservationForm form) =>
        SaveAsync(null, form);

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var reservation = await FindOwnedAsync(id);
        if (reservation is null)
            return NotFound();
        if (!reservation.CanChange(DateTime.UtcNow))
            return NoLongerEditable();

        var form = new ReservationForm
        {
            ServiceId = reservation.ServiceId,
            SlotId = reservation.SlotId,
            CustomerName = reservation.CustomerName,
            PhoneNumber = reservation.PhoneNumber,
            Version = reservation.Version
        };
        return await EditorAsync(form, reservation);
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, [Bind(Prefix = FormPrefix)] ReservationForm form) =>
        SaveAsync(id, form);

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, Guid version)
    {
        var reservation = await FindOwnedAsync(id);
        if (reservation is null)
            return NotFound();
        if (!reservation.CanChange(DateTime.UtcNow) || reservation.Version != version)
            return NoLongerEditable();

        reservation.Status = ReservationStatus.Cancelled;
        reservation.Version = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NoLongerEditable();
        }

        TempData["Notice"] = "Rezerwacja została anulowana.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SaveAsync(int? id, ReservationForm form)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var reservation = id.HasValue ? await FindOwnedAsync(id.Value) : null;
        if (id.HasValue)
        {
            if (reservation is null)
                return NotFound();
            if (!reservation.CanChange(DateTime.UtcNow) || reservation.Version != form.Version)
                return NoLongerEditable();
        }

        var service = await db.SelectableServices(reservation?.ServiceId).FirstOrDefaultAsync(s => s.Id == form.ServiceId);
        if (service is null && ModelState.GetFieldValidationState(ServiceField) != ModelValidationState.Invalid)
            ModelState.AddModelError(ServiceField, "Ta usługa nie jest już dostępna.");

        var slotAvailable = await db.AvailableSlots(id).AnyAsync(s => s.Id == form.SlotId);
        if (!slotAvailable && ModelState.GetFieldValidationState(SlotField) != ModelValidationState.Invalid)
            ModelState.AddModelError(SlotField, "Wybierz dostępny termin.");

        if (service is null || !ModelState.IsValid)
            return await EditorAsync(form, reservation);

        if (reservation is null)
        {
            reservation = new Reservation { UserId = CurrentUserId };
            db.Reservations.Add(reservation);
        }

        if (reservation.ServiceId != service.Id)
            reservation.Price = service.Price;

        reservation.ServiceId = service.Id;
        reservation.SlotId = form.SlotId;
        reservation.CustomerName = form.CustomerName.Trim();
        reservation.PhoneNumber = form.PhoneNumber?.Trim();
        reservation.Status = ReservationStatus.Pending;
        reservation.Version = Guid.NewGuid();

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NoLongerEditable();
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            ModelState.AddModelError(SlotField, "Ktoś właśnie zajął ten termin. Wybierz inny.");
            return await EditorAsync(form, id.HasValue ? await FindOwnedAsync(id.Value) : null);
        }

        TempData["Notice"] = id.HasValue ? "Zmiany zapisane. Rezerwacja ponownie oczekuje na decyzję."
            : "Rezerwacja została wysłana do zatwierdzenia.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Reservation?> FindOwnedAsync(int id) =>
        OwnedReservations.Include(r => r.Slot).SingleOrDefaultAsync(r => r.Id == id);

    private async Task<IActionResult> EditorAsync(ReservationForm form, Reservation? current = null)
    {
        var services = await db.SelectableServices(current?.ServiceId).ToListAsync();
        var options = services.Select(service => ReservationServiceOption.FromService(service, current)).ToList();
        var slots = await db.AvailableSlots(current?.Id).ToListAsync();
        return View("Editor", new ReservationEditor(current?.Id, form, options, slots));
    }

    private IActionResult NoLongerEditable()
    {
        TempData["Notice"] = "Rezerwacja się zmieniła lub jej termin minął. Sprawdź aktualny stan.";
        return RedirectToAction(nameof(Index));
    }
}
