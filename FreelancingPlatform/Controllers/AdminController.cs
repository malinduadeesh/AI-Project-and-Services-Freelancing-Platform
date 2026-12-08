
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace FreelancingPlatform.Controllers
{
    public class AdminController : Controller
    {
        private readonly IConfiguration _configuration;

        public AdminController(IConfiguration configuration)
        {
            _configuration = configuration;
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
                "@id", System.Data.SqlDbType.Int).Value = id;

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
                "@id", System.Data.SqlDbType.Int).Value = id;

            command.Parameters.Add(
                "@isActive", System.Data.SqlDbType.Bit).Value = isActive;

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
