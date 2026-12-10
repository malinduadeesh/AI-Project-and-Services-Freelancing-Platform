using FreelancingPlatform.Data;
using FreelancingPlatform.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FreelancingPlatform.Controllers
{
    [Authorize(Roles = "Client")]
    public class ClientController : Controller
    {
        private readonly FreelancingDbContext _context;

        public ClientController(FreelancingDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var userId = GetClientUserId();
            if (userId == null) return Challenge();

            var clientExists = await _context.Clients
                .AsNoTracking()
                .AnyAsync(c => c.ClientId == userId.Value);

            if (!clientExists)
                return NotFound("Your client profile was not found.");

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetProjects()
        {
            var userId = GetClientUserId();
            if (userId == null) return Unauthorized();

            var projects = await _context.Projects
                .AsNoTracking()
                .Where(p => p.ClientId == userId.Value)
                .OrderByDescending(p => p.ProjectDate)
                .Select(p => new
                {
                    id = p.ProjectId,
                    title = p.ProjectTitle,
                    description = p.ProjectDescription,
                    status = p.ProjectStatus,
                    postedDate = p.ProjectDate
                })
                .ToListAsync();

            return Json(projects);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveProject(
            [FromForm] int? id,
            [FromForm] string? title,
            [FromForm] string? description)
        {
            var userId = GetClientUserId();
            if (userId == null) return Unauthorized();

            title = title?.Trim();
            description = description?.Trim();

            if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
                return BadRequest(new { message = "Enter a project title (maximum 200 characters)." });

            if (string.IsNullOrWhiteSpace(description))
                return BadRequest(new { message = "Enter a project description." });

            if (id.HasValue && id.Value > 0)
            {
                var existing = await _context.Projects
                    .FirstOrDefaultAsync(p =>
                        p.ProjectId == id.Value &&
                        p.ClientId == userId.Value);

                if (existing == null) return NotFound(new { message = "Project not found." });

                existing.ProjectTitle = title;
                existing.ProjectDescription = description;
            }
            else
            {
                var project = new Project
                {
                    ClientId = userId.Value,
                    ProjectTitle = title,
                    ProjectDescription = description,
                    ProjectStatus = "Pending",
                    ProjectDate = DateTime.Now
                };

                _context.Projects.Add(project);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Project saved successfully." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProjectStatus(
            [FromForm] int id,
            [FromForm] string? status)
        {
            var userId = GetClientUserId();
            if (userId == null) return Unauthorized();

            var allowedStatuses = new[]
            {
                "Pending", "In Progress", "Completed", "Cancelled"
            };

            if (string.IsNullOrWhiteSpace(status) ||
                !allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
                return BadRequest(new { message = "Invalid project status." });

            var project = await _context.Projects
                .FirstOrDefaultAsync(p =>
                    p.ProjectId == id &&
                    p.ClientId == userId.Value);

            if (project == null) return NotFound(new { message = "Project not found." });

            project.ProjectStatus = allowedStatuses.First(
                s => s.Equals(status, StringComparison.OrdinalIgnoreCase));

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Project status updated." });
        }

        [HttpGet]
        public async Task<IActionResult> ClientProfile()
        {
            var userId = GetClientUserId();
            if (userId == null) return Challenge();

            var client = await _context.Clients
                .Include(c => c.ClientNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ClientId == userId.Value);

            if (client == null)
                return NotFound("Client profile not found.");

            return View("~/Views/client/ClientProfile.cshtml", client);
        }

        private int? GetClientUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : null;
        }
    }
}
