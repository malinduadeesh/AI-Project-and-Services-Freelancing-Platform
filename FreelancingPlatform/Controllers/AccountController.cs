using FreelancingPlatform.Data;
using FreelancingPlatform.Models;
using FreelancingPlatform.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FreelancingPlatform.Controllers
{
    public class AccountController : Controller
    {
        private readonly FreelancingDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AccountController(FreelancingDbContext context, IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.Users
                .SingleOrDefaultAsync(candidate => candidate.Username == model.Username);

            var passwordIsValid = false;
            if (user is not null && !string.IsNullOrWhiteSpace(user.Password))
            {
                try
                {
                    passwordIsValid = _passwordHasher.VerifyHashedPassword(
                        user, user.Password, model.Password) != PasswordVerificationResult.Failed;
                }
                catch (FormatException)
                {
                    // Reject legacy/plain-text or malformed stored values without exposing details.
                }
            }

            if (!passwordIsValid || user is null)
            {
                ModelState.AddModelError(string.Empty, "The username or password is incorrect.");
                return View(model);
            }

            var role = NormalizeRole(user.UserType);
            if (role is null)
            {
                ModelState.AddModelError(string.Empty, "This account does not have an enabled role.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, role),
                new("display_name", $"{user.Firstname} {user.Lastname}".Trim())
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return role switch
            {
                "Client" => RedirectToAction("ClientPayments", "Payments"),
                "Freelancer" => RedirectToAction("FreelancerPayments", "Payments"),
                "Manager" => RedirectToAction("ManagerPayments", "Payments"),
                _ => RedirectToAction("AdminPayments", "Payments")
            };
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        private static string? NormalizeRole(string? userType) => (userType ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "client" => "Client",
            "freelancer" => "Freelancer",
            "manager" or "decision maker" => "Manager",
            "admin" or "administrator" => "Admin",
            _ => null
        };

        [AllowAnonymous]
        public IActionResult FreelancerRegistration() => View();

        [AllowAnonymous]
        public IActionResult ClientRegistration() => View();

        [AllowAnonymous]
        public IActionResult Register() => View();
    }
}
