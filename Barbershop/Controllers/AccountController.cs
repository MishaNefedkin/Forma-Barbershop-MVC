using Barbershop.Data;
using Barbershop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Controllers;

public sealed class AccountController(
    ShopDb db, UserManager<AppUser> users, SignInManager<AppUser> signIn) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true ? Destination(returnUrl) : ViewWithReturnUrl(new LoginForm(), returnUrl);

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form, string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Destination(returnUrl);

        if (ModelState.IsValid)
        {
            var email = form.Email.Trim();
            var result = await signIn.PasswordSignInAsync(email, form.Password, false, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                if (Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl!);

                var user = await users.FindByEmailAsync(email);
                return Destination(null, user is not null && await users.IsInRoleAsync(user, Roles.Admin));
            }

            ModelState.AddModelError("", result.IsLockedOut
                ? "Zbyt wiele prób. Spróbuj ponownie za kilka minut."
                : "Niepoprawny e-mail lub hasło.");
        }
        return ViewWithReturnUrl(form, returnUrl);
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true ? Destination(returnUrl) : ViewWithReturnUrl(new RegisterForm(), returnUrl);

    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm form, string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Destination(returnUrl);

        if (!ModelState.IsValid)
            return ViewWithReturnUrl(form, returnUrl);

        var email = form.Email.Trim();
        var user = new AppUser { UserName = email, Email = email };
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, form.Password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, Roles.User);

        if (!result.Succeeded)
        {
            var messages = result.Errors.Select(error => error.Code switch
            {
                "DuplicateEmail" or "DuplicateUserName" => "Konto z tym adresem e-mail już istnieje.",
                "InvalidUserName" => "Podaj e-mail bez znaków niedozwolonych w nazwie konta.",
                var code when code.StartsWith("Password", StringComparison.Ordinal)
                    => "Hasło musi mieć co najmniej 8 znaków, małą i dużą literę, cyfrę oraz znak specjalny.",
                _ => "Nie udało się utworzyć konta. Spróbuj ponownie."
            });
            foreach (var message in messages.Distinct())
                ModelState.AddModelError("", message);
            return ViewWithReturnUrl(form, returnUrl);
        }

        await transaction.CommitAsync();
        await signIn.SignInAsync(user, isPersistent: false);
        return Destination(returnUrl, isAdmin: false);
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Denied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private IActionResult Destination(string? returnUrl, bool? isAdmin = null) =>
        Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl!)
            : (isAdmin ?? User.IsInRole(Roles.Admin))
                ? RedirectToAction("Index", "Admin")
                : RedirectToAction("Index", "Home");

    private ViewResult ViewWithReturnUrl(object form, string? returnUrl)
    {
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View(form);
    }
}
