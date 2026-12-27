using Barbershop.Data;
using Barbershop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Controllers;

[Authorize(Roles = Roles.Admin)]
[Route("admin")]
public sealed class AdminController(ShopDb db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var now = DateTime.UtcNow;
        var counts = await db.Reservations.AsNoTracking()
            .GroupBy(r => new { r.Status, Upcoming = r.Slot.StartsAtUtc > now })
            .Select(group => new { group.Key.Status, group.Key.Upcoming, Count = group.Count() }).ToListAsync();

        var pending = counts.Where(c => c.Upcoming && c.Status == ReservationStatus.Pending).Sum(c => c.Count);
        var approved = counts.Where(c => c.Upcoming && c.Status == ReservationStatus.Approved).Sum(c => c.Count);
        var queue = await db.Reservations.AsNoTracking().Include(r => r.Service).Include(r => r.Slot).Include(r => r.User)
            .OrderByDescending(r => r.Status == ReservationStatus.Pending && r.Slot.StartsAtUtc > now)
            .ThenByDescending(r => r.Slot.StartsAtUtc).ThenByDescending(r => r.Id)
            .ToListAsync();
        return View(new Dashboard(pending + approved, pending, approved, counts.Sum(c => c.Count) - pending - approved, queue));
    }

    [HttpPost("rezerwacje/{id:int}/decyzja")]
    public async Task<IActionResult> Decide(int id, Guid version, bool? approve)
    {
        if (!ModelState.IsValid || approve is null)
            return BadRequest();

        var now = DateTime.UtcNow;
        var status = approve.Value ? ReservationStatus.Approved : ReservationStatus.Rejected;
        var newVersion = Guid.NewGuid();
        var updated = await db.Reservations
            .Where(r => r.Id == id && r.Version == version && r.Status == ReservationStatus.Pending && r.Slot.StartsAtUtc > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.Status, status).SetProperty(r => r.Version, newVersion));

        TempData["Notice"] = updated == 0 ? "Rezerwacja się zmieniła lub jej termin minął."
            : approve.Value ? "Rezerwacja zatwierdzona." : "Rezerwacja odrzucona.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("uslugi")]
    public async Task<IActionResult> Services() =>
        View(await db.SelectableServices().ToListAsync());

    [HttpGet("uslugi/nowa")]
    public IActionResult CreateService() => ServiceEditor(new ServiceForm());

    [HttpPost("uslugi/nowa")]
    public Task<IActionResult> CreateService(ServiceForm form) => SaveServiceAsync(form, null);

    [HttpGet("uslugi/{id:int}/edycja")]
    public async Task<IActionResult> EditService(int id)
    {
        var service = await db.SelectableServices().FirstOrDefaultAsync(s => s.Id == id);
        return service is null ? NotFound() : ServiceEditor(new ServiceForm
        {
            Name = service.Name,
            Description = service.Description,
            Price = service.Price
        }, id);
    }

    [HttpPost("uslugi/{id:int}/edycja")]
    public Task<IActionResult> EditService(int id, ServiceForm form) => SaveServiceAsync(form, id);

    [HttpPost("uslugi/{id:int}/usun")]
    public async Task<IActionResult> RemoveService(int id)
    {
        var updated = await db.Services.Where(s => s.Id == id && !s.IsArchived)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.IsArchived, true));
        if (updated == 0)
            return NotFound();

        TempData["Notice"] = "Usługa została usunięta z katalogu.";
        return RedirectToAction(nameof(Services));
    }

    [HttpGet("terminy")]
    public async Task<IActionResult> Slots()
    {
        var now = DateTime.UtcNow;
        var blockingReservations = db.BlockingReservations();
        var slots = await db.Slots.AsNoTracking().Where(s => s.StartsAtUtc > now).OrderBy(s => s.StartsAtUtc)
            .Select(s => new SlotRow(s.Id, s.StartsAtUtc, s.IsOpen,
                blockingReservations.Any(r => r.SlotId == s.Id)))
            .ToListAsync();
        return View(slots);
    }

    [HttpGet("terminy/nowy")]
    public IActionResult CreateSlot() => View(new SlotForm { IntervalMinutes = 30 });

    [HttpPost("terminy/nowy")]
    public async Task<IActionResult> CreateSlot(SlotForm form)
    {
        if (!ModelState.IsValid || form.Day is null || form.Time is null)
            return View(form);

        var day = form.Day.Value;
        var start = form.Time.Value.ToTimeSpan();
        var intervalMinutes = form.WholeDay ? form.IntervalMinutes!.Value : 0;
        var end = form.WholeDay ? form.EndTime!.Value.ToTimeSpan() : start;
        var count = form.WholeDay ? (int)((end - start).TotalMinutes / intervalMinutes) + 1 : 1;
        var now = DateTime.UtcNow;
        var starts = new List<DateTime>(count);
        for (var index = 0; index < count; index++)
        {
            var time = start + TimeSpan.FromMinutes(intervalMinutes * index);
            var local = day.ToDateTime(TimeOnly.FromTimeSpan(time));
            if (Display.SalonZone.IsInvalidTime(local) || Display.SalonZone.IsAmbiguousTime(local))
            {
                if (form.WholeDay)
                    continue;

                ModelState.AddModelError(nameof(form.Time), "Wybierz godzinę poza zmianą czasu.");
                return View(form);
            }

            var utc = TimeZoneInfo.ConvertTimeToUtc(local, Display.SalonZone);
            if (utc > now)
                starts.Add(utc);
        }

        if (starts.Count == 0)
        {
            ModelState.AddModelError(nameof(form.Day), form.WholeDay
                ? "W wybranym zakresie nie ma przyszłych terminów poza zmianą czasu."
                : "Wybierz termin w przyszłości.");
            return View(form);
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var first = starts[0];
        var last = starts[^1];
        var existing = await db.Slots.Where(slot => slot.StartsAtUtc >= first && slot.StartsAtUtc <= last)
            .Select(slot => slot.StartsAtUtc).ToListAsync();
        var newSlots = starts.Except(existing).Select(utc => new AppointmentSlot { StartsAtUtc = utc }).ToList();
        if (newSlots.Count == 0)
        {
            ModelState.AddModelError(nameof(form.Time), form.WholeDay
                ? "Wszystkie terminy do dodania już istnieją."
                : "Taki termin już istnieje.");
            return View(form);
        }

        db.Slots.AddRange(newSlots);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Notice"] = form.WholeDay ? $"Dodano terminy: {newSlots.Count}." : "Termin został dodany.";
        return RedirectToAction(nameof(Slots));
    }

    [HttpPost("terminy/{id:int}/dostepnosc")]
    public async Task<IActionResult> SetSlotAvailability(int id, bool? open)
    {
        if (!ModelState.IsValid || open is null)
            return BadRequest();

        var now = DateTime.UtcNow;
        var blockingReservations = db.BlockingReservations();
        var updated = await db.Slots.Where(s => s.Id == id && s.StartsAtUtc > now &&
                (open.Value || !blockingReservations.Any(r => r.SlotId == s.Id)))
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.IsOpen, open.Value));

        TempData["Notice"] = updated == 0 ? "Zmiana niedostępna. Sprawdź termin i jego rezerwacje."
            : open.Value ? "Termin otwarty." : "Termin zamknięty.";
        return RedirectToAction(nameof(Slots));
    }

    private ViewResult ServiceEditor(ServiceForm form, int? id = null)
    {
        ViewData["ServiceId"] = id;
        return View("ServiceEditor", form);
    }

    private async Task<IActionResult> SaveServiceAsync(ServiceForm form, int? id)
    {
        if (ModelState.GetFieldValidationState(nameof(form.Price)) != ModelValidationState.Invalid &&
            decimal.Round(form.Price, 2) != form.Price)
            ModelState.AddModelError(nameof(form.Price), "Cena może mieć najwyżej dwa miejsca po przecinku.");

        if (!ModelState.IsValid)
            return ServiceEditor(form, id);

        var name = form.Name.Trim();
        var description = form.Description.Trim();
        if (id.HasValue)
        {
            var updated = await db.Services.Where(s => s.Id == id && !s.IsArchived)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(s => s.Name, name)
                    .SetProperty(s => s.Description, description)
                    .SetProperty(s => s.Price, form.Price));
            if (updated == 0)
                return NotFound();
        }
        else
        {
            db.Services.Add(new Service { Name = name, Description = description, Price = form.Price });
            await db.SaveChangesAsync();
        }

        TempData["Notice"] = "Usługa została zapisana.";
        return RedirectToAction(nameof(Services));
    }
}
