using FreelancingPlatform.Data;
using FreelancingPlatform.Models;
using FreelancingPlatform.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client.NativeInterop;
using System.Text;



namespace FreelancingPlatform.Controllers
{
    [Authorize(Roles = "Manager")]
    public class ManagerController : Controller
    {
        private readonly FreelancingDbContext _context;
        public ManagerController(FreelancingDbContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }
        public async Task<IActionResult> Dashboard()
        {
            // Platform Summary
            ViewBag.TotalMembers = await _context.Users.CountAsync();

            ViewBag.TotalProjects = await _context.Projects.CountAsync();

            ViewBag.ActiveProjects = await _context.Projects
                .CountAsync(p => p.ProjectStatus == "In Progress");

            ViewBag.CompletedProjects = await _context.Projects
                .CountAsync(p => p.ProjectStatus == "Completed");

            ViewBag.TotalPayments = await _context.Payments
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            ViewBag.PendingComplaints = await _context.Complaints
                .CountAsync(c => c.ComplaintStatus == "Pending");

            return View();
        }
        public async Task<IActionResult> UsersManager(string? search, string? role)
        {
            var usersQuery = _context.VwUsers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                usersQuery = usersQuery.Where(u =>
                    u.Username.Contains(search) ||
                    u.Name.Contains(search) ||
                    u.Email.Contains(search) ||
                    (u.ContactNum != null &&
                     u.ContactNum.Contains(search)) ||
                    u.Role.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(role) && role != "All")
            {
                usersQuery = usersQuery.Where(u => u.Role == role);
            }

            var users = await usersQuery.ToListAsync();

            ViewBag.Search = search;
            ViewBag.SelectedRole = role ?? "All";

            return View(users);
        }
        public async Task<IActionResult> ManagerComplaints()
        {
            var complaints = await _context.Complaints
                .Include(c => c.User)
                .Include(c => c.Admin)
                .AsNoTracking()
                .ToListAsync();

            return View("~/Views/Complaints/ManagerComplaints.cshtml", complaints);
        }
        public async Task<IActionResult> ManagerProjects()
        {
            var projects = await _context.Projects
                .Include(p => p.Client)
                    .ThenInclude(c => c.ClientNavigation)
                .AsNoTracking()
                .ToListAsync();

            return View("~/Views/Projects/ManagerProjects.cshtml", projects);
        }

        [HttpGet]
        public async Task<IActionResult> ExportReport(
            string type,
            DateTime? from,
            DateTime? to)
        {
            if (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date)
            {
                return BadRequest("Start date cannot be after end date.");
            }

            var reportService = new ReportService(_context, from, to);

            var report = await reportService.BuildAsync(type);

            if (report == null)
                return BadRequest("Invalid report type.");

            var csv = new StringBuilder();

            // Report title
            csv.AppendLine(Csv(report.Title));
            csv.AppendLine();

            // Column headings
            csv.AppendLine(string.Join(",",
                report.Columns.Select(Csv)));

            // Report records
            foreach (var row in report.Rows)
            {
                csv.AppendLine(string.Join(",",
                    row.Select(Csv)));
            }

            // Add UTF-8 BOM for Excel compatibility
            var fileBytes = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();

            var fileName =
                $"{type}-report-{DateTime.Now:yyyyMMdd-HHmm}.csv";

            return File(
                fileBytes,
                "text/csv",
                fileName
            );
        }
        private static string Csv(string? value)
        {
            value ??= "";

            if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
                value = "'" + value;

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        public async Task<IActionResult> Assignments()
        {
            var assignments = await _context.VwProjectAssignments
                .AsNoTracking()
                .OrderByDescending(a => a.AssignedDate)
                .ToListAsync();

            return View("~/Views/Manager/ManagerAssignments.cshtml", assignments);
        }
    }
}