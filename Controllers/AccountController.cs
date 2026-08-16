using EmployeeManagementAdvance.Data;
using EmployeeManagementAdvance.Models;
using EmployeeManagementAdvance.Services;
using EmployeeManagementAdvance.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EmployeeManagementAdvance.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordService _passwordService;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        ApplicationDbContext context,
        IPasswordService passwordService,
        ILogger<AccountController> logger)
    {
        _context = context;
        _passwordService = passwordService;
        _logger = logger;
    }

    // ============================================================
    // REGISTER - GET
    // URL: /Account/Register
    // ============================================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        // If already logged in, go to Employee Dashboard
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(
                "Index",
                "Employee");
        }

        return View();
    }

    // ============================================================
    // REGISTER - POST
    // ============================================================

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegisterViewModel model)
    {
        // Validate form
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Normalize email
        var email = model.Email
            .Trim()
            .ToLowerInvariant();

        // Check whether email already exists
        var existingUser =
            await _context.ApplicationUsers
                .FirstOrDefaultAsync(
                    x => x.Email == email);

        if (existingUser != null)
        {
            ModelState.AddModelError(
                "Email",
                "An account with this email already exists.");

            return View(model);
        }

        // Create new user
        var user = new ApplicationUser
        {
            Name = model.Name.Trim(),

            Email = email,

            // Every registered user starts as User
            Role = "User"
        };

        // Hash password before storing
        user.PasswordHash =
            _passwordService.HashPassword(
                user,
                model.Password);

        _context.ApplicationUsers.Add(user);

        await _context.SaveChangesAsync();

        // Application log
        _logger.LogInformation(
            "New user registered successfully. UserId: {UserId}, Email: {Email}",
            user.Id,
            user.Email);

        TempData["Success"] =
            "Registration successful. Please login.";

        return RedirectToAction(
            nameof(Login));
    }

    // ============================================================
    // LOGIN - GET
    // URL: /Account/Login
    // ============================================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(
        string? returnUrl = null)
    {
        // Already authenticated
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(
                "Index",
                "Employee");
        }

        ViewBag.ReturnUrl = returnUrl;

        return View();
    }

    // ============================================================
    // LOGIN - POST
    // ============================================================

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        string? returnUrl = null)
    {
        // Validate form
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Normalize email
        var email = model.Email
            .Trim()
            .ToLowerInvariant();

        // Find user
        var user =
            await _context.ApplicationUsers
                .FirstOrDefaultAsync(
                    x => x.Email == email);

        // User doesn't exist
        if (user == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");

            _logger.LogWarning(
                "Failed login attempt for email: {Email}",
                email);

            return View(model);
        }

        // Verify password
        var passwordValid =
            _passwordService.VerifyPassword(
                user,
                model.Password);

        if (!passwordValid)
        {
            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");

            _logger.LogWarning(
                "Invalid password attempt for email: {Email}",
                email);

            return View(model);
        }

        // ========================================================
        // CREATE CLAIMS
        // ========================================================

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.Id.ToString()),

            new Claim(
                ClaimTypes.Name,
                user.Name),

            new Claim(
                ClaimTypes.Email,
                user.Email),

            new Claim(
                ClaimTypes.Role,
                user.Role)
        };

        // Create identity
        var identity =
            new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

        // Create principal
        var principal =
            new ClaimsPrincipal(identity);

        // ========================================================
        // CREATE AUTHENTICATION COOKIE
        // ========================================================

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent =
                    model.RememberMe,

                ExpiresUtc =
                    DateTimeOffset.UtcNow.AddHours(1),

                AllowRefresh = true
            });

        _logger.LogInformation(
            "User logged in successfully. UserId: {UserId}, Email: {Email}, Role: {Role}",
            user.Id,
            user.Email,
            user.Role);

        // ========================================================
        // RETURN URL
        // ========================================================

        if (!string.IsNullOrEmpty(returnUrl) &&
            Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        // Default destination
        return RedirectToAction(
            "Index",
            "Employee");
    }

    // ============================================================
    // LOGOUT
    // URL: POST /Account/Logout
    // ============================================================

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var email =
            User.FindFirstValue(
                ClaimTypes.Email);

        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        _logger.LogInformation(
            "User logged out. Email: {Email}",
            email);

        return RedirectToAction(
            nameof(Login));
    }

    // ============================================================
    // ACCESS DENIED
    // URL: /Account/AccessDenied
    // ============================================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}