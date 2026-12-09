
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;
using System.Data;
using FreelancingPlatform.Data;
using FreelancingPlatform.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace FreelancingPlatform.Controllers
{
    public class ComplaintsController : Controller
    {
        
        private readonly FreelancingDbContext _context;
        private readonly IConfiguration _configuration;

        public ComplaintsController(
                FreelancingDbContext context,
                IConfiguration configuration
            )
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> AdminComplaints()
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            var complaints = new List<object>();

            using var connection = new SqlConnection(
                _configuration.GetConnectionString("DefaultConnection"));

            await connection.OpenAsync();

            string query = @"
                SELECT Complaint_ID,
                       User_ID,
                       Admin_ID,
                       Complaint,
                       Complaint_Status,
                       Complaint_Date
                FROM dbo.Complaint
                ORDER BY Complaint_Date DESC";

            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                complaints.Add(new
                {
                    ComplaintId = reader.GetInt32(0),
                    UserId = reader.GetInt32(1),
                    AdminId = reader.IsDBNull(2)
                        ? (int?)null
                        : reader.GetInt32(2),
                    Complaint = reader.GetString(3),
                    Status = reader.GetString(4),
                    ComplaintDate = reader.GetDateTime(5)
                });
            }

            return View(complaints);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResolveComplaint(int id)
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

            string? adminIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(adminIdValue, out int adminId) ||
                adminId <= 0)
            {
                return StatusCode(403);
            }

            using var connection = new SqlConnection(
                _configuration.GetConnectionString("DefaultConnection"));

            await connection.OpenAsync();

            string query = @"
                UPDATE dbo.Complaint
                SET Complaint_Status = @status,
                    Admin_ID = @adminId
                WHERE Complaint_ID = @id
                  AND Complaint_Status = 'Open'
                  AND EXISTS (
                      SELECT 1
                      FROM dbo.[User]
                      WHERE User_ID = @adminId
                        AND User_Type = 'Admin'
                        AND IsActive = 1
                  )";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@status", SqlDbType.NVarChar, 20)
                .Value = "Resolved";

            command.Parameters.Add("@adminId", SqlDbType.Int)
                .Value = adminId;

            command.Parameters.Add("@id", SqlDbType.Int)
                .Value = id;

            int rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected > 0)
            {
                TempData["Success"] =
                    "Complaint resolved successfully.";
            }
            else
            {
                TempData["Error"] =
                    "Complaint could not be resolved.";
            }

            return RedirectToAction(nameof(AdminComplaints));
        }

        [Authorize(Roles = "Freelancer,Client")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string complaint)
        {
            var userIdClaim = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdClaim, out var userId))
                return Unauthorized();

            if (string.IsNullOrWhiteSpace(complaint) ||
                complaint.Trim().Length > 2000)
            {
                return BadRequest("Please enter a valid complaint.");
            }

            var newComplaint = new Complaint
            {
                UserId = userId,
                Complaint1 = complaint.Trim(),
                ComplaintStatus = "Pending",
                ComplaintDate = DateTime.UtcNow,
                AdminId = null
            };

            _context.Complaints.Add(newComplaint);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Your complaint was submitted successfully."
            });
        }

        public IActionResult ManagerComplaints()
        {
            return View();
        }
    }
}
