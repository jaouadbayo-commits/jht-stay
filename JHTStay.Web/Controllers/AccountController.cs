using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using JHTStay.Data;
using JHTStay.Data.Entities;
using JHTStay.Web.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Web.Controllers;

public class AccountController : Controller
{
    private readonly JHTStayDbContext _context;
    private readonly PasswordHasher<Customer> _hasher = new();

    public AccountController(JHTStayDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        string email = model.Email.Trim().ToLowerInvariant();
        var existing = await _context.Customers.FirstOrDefaultAsync(c => c.Email == email);

        // Un client déjà enregistré avec un mot de passe ne peut pas être recréé
        if (existing is not null && !string.IsNullOrEmpty(existing.PasswordHash))
        {
            ModelState.AddModelError("Email", "Un compte existe déjà avec cet email.");
            return View(model);
        }

        var customer = existing ?? new Customer { CreatedAt = DateTime.UtcNow };
        customer.FirstName = model.FirstName.Trim();
        customer.LastName = model.LastName.Trim();
        customer.Email = email;
        customer.Phone = model.Phone?.Trim();
        customer.PasswordHash = _hasher.HashPassword(customer, model.Password);

        if (existing is null)
        {
            _context.Customers.Add(customer);
        }

        await _context.SaveChangesAsync();
        await SignInAsync(customer);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login() => View(new LoginViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        string email = model.Email.Trim().ToLowerInvariant();
        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Email == email);

        if (customer is null || string.IsNullOrEmpty(customer.PasswordHash) ||
            _hasher.VerifyHashedPassword(customer, customer.PasswordHash, model.Password)
                == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Email ou mot de passe incorrect.");
            return View(model);
        }

        await SignInAsync(customer);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private async Task SignInAsync(Customer customer)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, customer.Id.ToString()),
            new(ClaimTypes.Name, $"{customer.FirstName} {customer.LastName}"),
            new(ClaimTypes.Email, customer.Email)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }
}
