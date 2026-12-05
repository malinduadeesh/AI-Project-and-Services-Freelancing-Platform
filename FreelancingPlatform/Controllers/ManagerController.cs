using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FreelancingPlatform.Data;
using FreelancingPlatform.Models;



namespace FreelancingPlatform.Controllers
{
    public class ManagerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Dashboard()
        {
            return View();
        }
        private readonly FreelancingDbContext _context;
        public ManagerController(FreelancingDbContext context)
        {
            _context = context;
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
    }
}