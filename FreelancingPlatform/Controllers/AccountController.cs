
using FreelancingPlatform.Data;
using FreelancingPlatform.Models;
using FreelancingPlatform.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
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

        // ==========================================
        // LOGIN - GET
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        // ==========================================
        // LOGIN - POST
        // ==========================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> Login(
            string username,
            string password)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error =
                    "Please enter your username and password.";
                return View();
            }

            username = username.Trim();

            User? user;

            try
            {
                user = await _context.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Username == username);
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is RetryLimitExceededException)
            {
                ViewBag.Error =
                    "Database connection is temporarily unavailable.";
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
                    user.Password,
                    password);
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
                    "Your account has been deactivated.";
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
                "Freelancer" =>
                    RedirectToAction("Index", "Freelancer"),

                "Admin" =>
                    RedirectToAction("Index", "Admin"),

                "Manager" =>
                    RedirectToAction("Index", "Manager"),

                "Client" =>
                    RedirectToAction("Dashboard", "Client"),

                _ => RedirectToAction("Login")
            };
        }

        // ==========================================
        // CLIENT REGISTRATION - GET
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ClientRegistration()
        {
            return View();
        }

        // ==========================================
        // CLIENT REGISTRATION - POST
        // ==========================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("RegistrationPolicy")]
        public async Task<IActionResult> ClientRegistration(
            string firstname,
            string lastname,
            string username,
            string email,
            string? contactNum,
            string password,
            string confirmPassword,
            string? description)
        {
            firstname = firstname?.Trim() ?? "";
            lastname = lastname?.Trim() ?? "";
            username = username?.Trim() ?? "";
            email = email?.Trim() ?? "";
            contactNum = contactNum?.Trim();
            description = description?.Trim();

            // Validate fields

            if (string.IsNullOrWhiteSpace(firstname) ||
                firstname.Length > 50)
            {
                ModelState.AddModelError(
                    "firstname",
                    "Enter a valid first name.");
            }

            if (string.IsNullOrWhiteSpace(lastname) ||
                lastname.Length > 50)
            {
                ModelState.AddModelError(
                    "lastname",
                    "Enter a valid last name.");
            }

            if (string.IsNullOrWhiteSpace(username) ||
                username.Length > 50)
            {
                ModelState.AddModelError(
                    "username",
                    "Enter a valid username.");
            }

            if (string.IsNullOrWhiteSpace(email) ||
                email.Length > 100 ||
                !new System.ComponentModel.DataAnnotations
                    .EmailAddressAttribute().IsValid(email))
            {
                ModelState.AddModelError(
                    "email",
                    "Enter a valid email address.");
            }

            if (contactNum?.Length > 20)
            {
                ModelState.AddModelError(
                    "contactNum",
                    "Contact number is too long.");
            }

            if (string.IsNullOrWhiteSpace(password) ||
                password.Length < 8)
            {
                ModelState.AddModelError(
                    "password",
                    "Password must contain at least 8 characters.");
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError(
                    "confirmPassword",
                    "Passwords do not match.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Error =
                    "Please correct the registration details.";
                return View();
            }

            try
            {
                // Check duplicate accounts

                bool usernameExists =
                    await _context.Users.AnyAsync(
                        u => u.Username == username);

                bool emailExists =
                    await _context.Users.AnyAsync(
                        u => u.Email == email);

                if (usernameExists || emailExists)
                {
                    ViewBag.Error = usernameExists
                        ? "Username already exists."
                        : "Email already registered.";

                    return View();
                }

                // Execute transaction using EF execution strategy

                var strategy =
                    _context.Database.CreateExecutionStrategy();

                await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction =
                        await _context.Database
                            .BeginTransactionAsync();

                    try
                    {
                        // Create user

                        var clientUser = new User
                        {
                            Firstname = firstname,
                            Lastname = lastname,
                            Username = username,
                            Email = email,
                            ContactNum = contactNum,
                            Password =
                                _passwordService.HashPassword(password),
                            UserType = "Client",
                            IsActive = true
                        };

                        _context.Users.Add(clientUser);

                        await _context.SaveChangesAsync();

                        // Create client profile

                        var client = new Client
                        {
                            ClientId = clientUser.UserId,

                            ClientDescription = description,

                            ClientNavigation = clientUser
                        };

                        _context.Clients.Add(client);

                        await _context.SaveChangesAsync();

                        // Save both records together

                        await transaction.CommitAsync();
                    }
                    catch
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                });

                TempData["Success"] =
                    "Client account created successfully. Please login.";

                return RedirectToAction("Login");
            }
            catch (DbUpdateException ex)
            {
                var sqlException =
                    ex.GetBaseException() as SqlException;

                if (sqlException != null &&
                    (sqlException.Number == 2601 ||
                     sqlException.Number == 2627))
                {
                    ViewBag.Error =
                        "Username or email already exists.";
                    return View();
                }

                ViewBag.Error =
                    "Could not save your client account. Please check the database structure and permissions.";

                return View();
            }
            catch (Exception ex)
            {
                // Log the actual exception for debugging.
                Console.WriteLine(
                    "CLIENT REGISTRATION ERROR: " + ex);

                ViewBag.Error =
                    "Registration failed. Please check your database connection and try again.";

                return View();
            }
        }

        // ==========================================
        // FREELANCER REGISTRATION
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult FreelancerRegistration()
        {
            return View();
        }

        // ==========================================
        // REGISTER ACCOUNT TYPE SELECTION
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        // ==========================================
        // LOGOUT
        // ==========================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Login");
        }

        // ==========================================
        // ACCESS DENIED
        // ==========================================

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return StatusCode(403, "Access denied.");
        }
    }
}
