using Barbershop.Data;
using Barbershop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Controllers;

public sealed class HomeController(ShopDb db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? serviceId)
    {
        var services = await db.SelectableServices().ToListAsync();
        ReservationEditor? booking = null;
        if (!User.IsInRole(Roles.Admin))
        {
            var options = services.Select(service => ReservationServiceOption.FromService(service)).ToList();
            var slots = await db.AvailableSlots().ToListAsync();
            booking = new ReservationEditor(null, new ReservationForm { ServiceId = serviceId ?? 0 },
                options, slots, IsGuest: User.Identity?.IsAuthenticated != true);
        }

        return View(new HomePage(services, booking));
    }

    [IgnoreAntiforgeryToken]
    public IActionResult Error(int? code) => View(code ?? 500);
}
