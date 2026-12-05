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

        public async Task<IActionResult> UsersManager()
        {
            var users = await _context.VwUsers
                .AsNoTracking()
                .ToListAsync();
            return View("~/Views/Manager/UsersManager.cshtml", users);
        }
        public async Task<IActionResult> Payments()
        {
            var payments = await _context.Payments
                .AsNoTracking()
                .ToListAsync();

            return View(payments);
        }
        public async Task<IActionResult> ManagerComplaints()
        {
            var complaints = await _context.Complaints
                .AsNoTracking()
                .ToListAsync();

            return View("~/Views/Complaints/ManagerComplaints.cshtml", complaints);
        }
        public async Task<IActionResult> ManagerProjects()
        {
            var projects = await _context.Projects
                .Include(p => p.Client)
                .AsNoTracking()
                .ToListAsync();

            return View("~/Views/Projects/ManagerProjects.cshtml", projects);
        }
    }
}