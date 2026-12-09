using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using FreelancingPlatform.Data;
using FreelancingPlatform.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace FreelancingPlatform.Controllers
{
    public class AccountController : Controller
    {
        private readonly FreelancingDbContext _context;
        private readonly PasswordService _passwordService;

        public AccountController(
            FreelancingDbContext context,
            PasswordService passwordService)
        {
            _context = context;
            _passwordService = passwordService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> Login(
            string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please enter your username and password.";
                return View();
            }

            username = username.Trim();

            FreelancingPlatform.Models.User? user;

            try
            {
                user = await _context.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Username == username);
            }
            catch (SqlException)
            {
                ViewBag.Error =
                    "Database connection is temporarily unavailable. Please try again.";
                return View();
            }
            catch (Microsoft.EntityFrameworkCore.Storage.RetryLimitExceededException)
            {
                ViewBag.Error =
                    "Database connection is temporarily unavailable. Please try again.";
                return View();
            }

            if (user == null)
            {
                ViewBag.Error = "Invalid username or password.";
                return View();
            }

            bool validPassword;

            try
            {
                validPassword = _passwordService.VerifyPassword(
                    user.Password, password);
            }
            catch (FormatException)
            {
                validPassword = false;
            }

            if (!validPassword)
            {
                ViewBag.Error = "Invalid username or password.";
                return View();
            }
            if (!user.IsActive)
            {
                ViewBag.Error =
                    "Your account has been deactivated. Please contact the administrator.";

                return View();
            }
            string role = user.UserType.Trim();

            if (role != "Admin" &&
                role != "Manager" &&
                role != "Freelancer" &&
                role != "Client")
            {
                ViewBag.Error = "Invalid user role.";
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.UserId.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    user.Username),

                new Claim(
                    ClaimTypes.Email,
                    user.Email),

                new Claim(
                    ClaimTypes.Role,
                    role),

                new Claim("Firstname", user.Firstname),

                new Claim("Lastname", user.Lastname)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal);

            return role switch
            {
                "Freelancer" => RedirectToAction("Index", "Freelancer"),
                "Admin" => RedirectToAction("Index", "Admin"),
                "Manager" => RedirectToAction("Index", "Manager"),
                "Client" => RedirectToAction("Index", "Home"),
                _ => RedirectToAction("Login", "Account")
            };
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return StatusCode(403, "Access denied.");
        }

        public IActionResult FreelancerRegistration()
        {
            return View();
        }

        public IActionResult ClientRegistration()
        {
            return View();
        }

        public IActionResult Register()
        {
            return View();
        }
    }
}
