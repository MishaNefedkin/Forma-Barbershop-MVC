using Barbershop.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Data;

public static class Seed
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, bool isDevelopment)
    {
        var db = services.GetRequiredService<ShopDb>();
        await db.Database.MigrateAsync();
        await InitializeRequiredDataAsync(db, services.GetRequiredService<RoleManager<IdentityRole>>(), isDevelopment);
        await InitializeAdminAsync(db, services.GetRequiredService<UserManager<AppUser>>(),
            services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(Seed).FullName!), configuration);
    }

    private static async Task InitializeRequiredDataAsync(ShopDb db, RoleManager<IdentityRole> roles, bool isDevelopment)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var role in new[] { Roles.Admin, Roles.User })
        {
            if (!await roles.RoleExistsAsync(role))
                EnsureSuccess(await roles.CreateAsync(new IdentityRole(role)));
        }

        if (isDevelopment && !await db.Slots.AnyAsync())
        {
            var today = Display.SalonTime(DateTime.UtcNow).Date;
            for (var day = today.AddDays(1); day <= today.AddDays(14); day = day.AddDays(1))
            {
                if (day.DayOfWeek == DayOfWeek.Sunday)
                    continue;

                foreach (var hour in new[] { 10, 12, 15, 17 })
                {
                    db.Slots.Add(new AppointmentSlot
                    {
                        StartsAtUtc = TimeZoneInfo.ConvertTimeToUtc(day.AddHours(hour), Display.SalonZone)
                    });
                }
            }
            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }

    private static async Task InitializeAdminAsync(ShopDb db, UserManager<AppUser> users, ILogger logger,
        IConfiguration configuration)
    {
        var email = configuration["SeedAdmin:Email"]?.Trim();
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
            return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogError("Aby utworzyć konto administratora, ustaw SeedAdmin:Email i SeedAdmin:Password.");
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var admin = await users.FindByEmailAsync(email);
        if (admin is not null)
        {
            if (!await users.IsInRoleAsync(admin, Roles.Admin))
                logger.LogError("SeedAdmin:Email musi wskazywać nowe konto lub istniejącego administratora.");
            return;
        }

        admin = new AppUser { UserName = email, Email = email };
        var result = await users.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            logger.LogError("Nie utworzono konta administratora. Sprawdź SeedAdmin:Email i SeedAdmin:Password, a następnie uruchom aplikację ponownie. Hasło musi mieć co najmniej 8 znaków, małą i wielką literę (A–Z), cyfrę i znak specjalny. Kody Identity: {Errors}.",
                string.Join(", ", result.Errors.Select(error => error.Code)));
            return;
        }

        result = await users.AddToRoleAsync(admin, Roles.Admin);
        if (!result.Succeeded)
        {
            logger.LogError("Nie utworzono konta administratora, ponieważ przypisanie roli Admin się nie powiodło. Kody Identity: {Errors}.",
                string.Join(", ", result.Errors.Select(error => error.Code)));
            return;
        }

        await transaction.CommitAsync();
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
