
using FreelancingPlatform.Data;
using FreelancingPlatform.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using FreelancingPlatform.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace FreelancingPlatform.Controllers
{
    public class AdminController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly FreelancingDbContext _context;
        private readonly PasswordService _passwordService;

        public AdminController(
            IConfiguration configuration,
            FreelancingDbContext context,
            PasswordService passwordService)
        {
            _configuration = configuration;
            _context = context;
            _passwordService = passwordService;
        }

        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            return View();
        }

        public async Task<IActionResult> Dashboard()
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"
                SELECT
                (SELECT COUNT(*) FROM dbo.[User]),
                (SELECT COUNT(*) FROM dbo.Project),
                (SELECT COUNT(*) FROM dbo.Proposal),
                (SELECT COUNT(*) FROM dbo.Complaint
                 WHERE Complaint_Status = 'Open')";

            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                ViewBag.TotalUsers = reader.GetInt32(0);
                ViewBag.TotalProjects = reader.GetInt32(1);
                ViewBag.TotalProposals = reader.GetInt32(2);
                ViewBag.OpenComplaints = reader.GetInt32(3);
            }

            await reader.CloseAsync();

            var users = await GetUsersAsync();

            return View(users);
        }

        public async Task<IActionResult> ManageUsers()
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            var users = await GetUsersAsync();

            return View(users);
        }

        public async Task<IActionResult> ViewUser(int id)
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"SELECT User_ID, Firstname,
                Lastname, Username, Email, User_Type, IsActive
                FROM dbo.[User]
                WHERE User_ID = @id";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add(
                "@id", SqlDbType.Int).Value = id;

            using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return NotFound();
            }

            ViewBag.UserId = reader.GetInt32(0);
            ViewBag.FirstName = reader.GetString(1);
            ViewBag.LastName = reader.GetString(2);
            ViewBag.Username = reader.GetString(3);
            ViewBag.Email = reader.GetString(4);
            ViewBag.UserType = reader.GetString(5);
            ViewBag.IsActive = reader.GetBoolean(6);

            return View();
        }

        public async Task<IActionResult> MarketplaceMonitoring(int? freelancerId)
        {
            if (User.Identity?.IsAuthenticated != true || !User.IsInRole("Admin"))
                return StatusCode(StatusCodes.Status403Forbidden);
            if (freelancerId.HasValue && freelancerId.Value <= 0) return BadRequest();

            var payments = await _context.Payments.AsNoTracking()
                .OrderByDescending(p => p.PaymentDate).ThenByDescending(p => p.PaymentId)
                .Select(p => new AdminMarketplaceViewModel.PaymentRow(
                    p.PaymentId, p.Project.ProjectTitle,
                    p.Project.Client.ClientNavigation.Firstname + " " + p.Project.Client.ClientNavigation.Lastname,
                    p.Freelancer.FreelancerNavigation.Firstname + " " + p.Freelancer.FreelancerNavigation.Lastname,
                    p.Amount, p.PaymentDate, p.PaymentStatus ?? "Unknown"))
                .ToListAsync();

            var freelancers = await _context.Freelancers.AsNoTracking()
                .OrderBy(f => f.FreelancerNavigation.Lastname).ThenBy(f => f.FreelancerNavigation.Firstname)
                .Select(f => new AdminMarketplaceViewModel.FreelancerRow(
                    f.FreelancerId, f.FreelancerNavigation.Firstname + " " + f.FreelancerNavigation.Lastname,
                    f.FreelancerNavigation.Username, f.FreelancerNavigation.Email ?? "",
                    f.FreelancerNavigation.IsActive, f.Earnings ?? 0, f.ProjectAssignments.Count))
                .ToListAsync();

            var assignmentQuery = _context.ProjectAssignments.AsNoTracking();
            if (freelancerId.HasValue)
                assignmentQuery = assignmentQuery.Where(a => a.FreelancerId == freelancerId.Value);
            var assignments = await assignmentQuery.OrderByDescending(a => a.AssignedDate)
                .Select(a => new AdminMarketplaceViewModel.AssignmentRow(
                    a.FreelancerId,
                    a.Freelancer.FreelancerNavigation.Firstname + " " + a.Freelancer.FreelancerNavigation.Lastname,
                    a.Project.ProjectTitle,
                    a.Project.Client.ClientNavigation.Firstname + " " + a.Project.Client.ClientNavigation.Lastname,
                    a.AssignedDate, a.Price, a.AssignmentStatus ?? "Unknown"))
                .ToListAsync();

            var reviews = await _context.Reviews.AsNoTracking().OrderByDescending(r => r.ReviewId)
                .Select(r => new AdminMarketplaceViewModel.ReviewRow(
                    r.ReviewId, r.Sender.Firstname + " " + r.Sender.Lastname, r.Sender.UserType,
                    r.Receiver.Firstname + " " + r.Receiver.Lastname, r.Receiver.UserType,
                    r.ReviewRating, r.Review1 ?? ""))
                .ToListAsync();

            ViewBag.SelectedFreelancerId = freelancerId;
            return View(new AdminMarketplaceViewModel
            {
                Payments = payments, Freelancers = freelancers,
                Assignments = assignments, Reviews = reviews
            });
        }

        // Create new Admin or Manager accounts
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(
            string firstName,
            string lastName,
            string username,
            string email,
            string? contactNum,
            string password,
            string userType)
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            firstName = firstName?.Trim() ?? "";
            lastName = lastName?.Trim() ?? "";
            username = username?.Trim() ?? "";
            email = email?.Trim() ?? "";
            contactNum = contactNum?.Trim();

            if (userType != "Admin" &&
                userType != "Manager")
            {
                TempData["Error"] = "Invalid user role.";

                return RedirectToAction(nameof(ManageUsers));
            }

            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] =
                    "Please complete all required fields.";

                return RedirectToAction(nameof(ManageUsers));
            }

            if (firstName.Length > 50 ||
                lastName.Length > 50 ||
                username.Length > 50 ||
                email.Length > 100 ||
                (contactNum?.Length ?? 0) > 20)
            {
                TempData["Error"] =
                    "One or more fields are too long.";

                return RedirectToAction(nameof(ManageUsers));
            }

            if (!new EmailAddressAttribute().IsValid(email))
            {
                TempData["Error"] =
                    "Please enter a valid email address.";

                return RedirectToAction(nameof(ManageUsers));
            }

            if (password.Length < 12 ||
                password.Length > 128)
            {
                TempData["Error"] =
                    "Password must contain between 12 and 128 characters.";

                return RedirectToAction(nameof(ManageUsers));
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            try
            {
                using var connection =
                    new SqlConnection(connectionString);

                await connection.OpenAsync();

                string query = @"
                    INSERT INTO dbo.[User]
                    (
                        Firstname,
                        Lastname,
                        Username,
                        Email,
                        Contact_Num,
                        Password,
                        User_Type,
                        IsActive
                    )
                    VALUES
                    (
                        @firstName,
                        @lastName,
                        @username,
                        @email,
                        @contactNum,
                        @password,
                        @userType,
                        1
                    )";

                using var command =
                    new SqlCommand(query, connection);

                command.Parameters.Add(
                    "@firstName",
                    SqlDbType.NVarChar, 50).Value = firstName;

                command.Parameters.Add(
                    "@lastName",
                    SqlDbType.NVarChar, 50).Value = lastName;

                command.Parameters.Add(
                    "@username",
                    SqlDbType.NVarChar, 50).Value = username;

                command.Parameters.Add(
                    "@email",
                    SqlDbType.NVarChar, 100).Value = email;

                command.Parameters.Add(
                    "@contactNum",
                    SqlDbType.NVarChar, 20).Value =
                    string.IsNullOrWhiteSpace(contactNum)
                        ? (object)DBNull.Value
                        : contactNum;

                command.Parameters.Add(
                    "@password",
                    SqlDbType.NVarChar, 255).Value =
                    _passwordService.HashPassword(password);

                command.Parameters.Add(
                    "@userType",
                    SqlDbType.NVarChar, 20).Value = userType;

                await command.ExecuteNonQueryAsync();

                TempData["Success"] =
                    $"{userType} account created successfully.";
            }
            catch (SqlException ex) when (
                ex.Number == 2601 || ex.Number == 2627)
            {
                TempData["Error"] =
                    "Username or email already exists.";
            }
            catch (SqlException)
            {
                TempData["Error"] =
                    "Unable to create the account. Please try again.";
            }

            return RedirectToAction(nameof(ManageUsers));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateUser(int id)
        {
            return await UpdateUserStatusAsync(id, false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReactivateUser(int id)
        {
            return await UpdateUserStatusAsync(id, true);
        }

        private async Task<IActionResult> UpdateUserStatusAsync(
            int id, bool isActive)
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            if (id <= 0)
            {
                return BadRequest();
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"
                UPDATE dbo.[User]
                SET IsActive = @isActive
                WHERE User_ID = @id
                AND UPPER(LTRIM(RTRIM(User_Type))) <> 'ADMIN'";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add(
                "@id", SqlDbType.Int).Value = id;

            command.Parameters.Add(
                "@isActive", SqlDbType.Bit).Value = isActive;

            int affectedRows = await command.ExecuteNonQueryAsync();

            if (affectedRows == 0)
            {
                TempData["Error"] =
                    "User not found or administrator account is protected.";
            }
            else
            {
                TempData["Success"] = isActive
                    ? "User reactivated successfully."
                    : "User deactivated successfully.";
            }

            return RedirectToAction(nameof(ManageUsers));
        }

        private async Task<List<object>> GetUsersAsync()
        {
            var users = new List<object>();

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"SELECT User_ID, Firstname,
                Lastname, Username, Email, User_Type, IsActive
                FROM dbo.[User]
                ORDER BY User_ID";

            using var command = new SqlCommand(query, connection);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                users.Add(new
                {
                    userId = reader.GetInt32(0),
                    firstName = reader.GetString(1),
                    lastName = reader.GetString(2),
                    username = reader.GetString(3),
                    email = reader.GetString(4),
                    userType = reader.GetString(5),
                    isActive = reader.GetBoolean(6)
                });
            }

            return users;
        }
    }
}
