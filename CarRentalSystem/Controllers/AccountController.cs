using System.Security.Claims;
using CarRentalSystem.Application.Accounts;
using CarRentalSystem.Application.Accounts.Commands;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalSystem.Controllers;

public class AccountController(AccountService accountService) : Controller
{
    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterCustomerCommand command)
    {
        if (!ModelState.IsValid)
            return View(command);

        try
        {
            await accountService.RegisterAsync(command);
            TempData["Success"] = "帳戶建立成功，請登入。";
            return RedirectToAction(nameof(Login));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return View(command);
    }

    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginCustomerCommand command)
    {
        if (!ModelState.IsValid)
            return View(command);

        var customer = await accountService.LoginAsync(command);
        if (customer is null)
        {
            ModelState.AddModelError(string.Empty, "電子郵件或密碼錯誤。");
            return View(command);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, customer.Id.ToString()),
            new(ClaimTypes.Name, customer.Name),
            new(ClaimTypes.Email, customer.Email)
        };
        var identity = new ClaimsIdentity(claims, "Cookies");
        await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(identity));

        return RedirectToAction("Index", "Rental");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("Cookies");
        return RedirectToAction(nameof(Login));
    }
}
