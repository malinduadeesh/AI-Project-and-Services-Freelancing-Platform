using FreelancingPlatform.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FreelancingPlatform.Controllers
{
    public class PaymentsController : Controller
    {
        private readonly FreelancingDbContext _context;
        public PaymentsController(FreelancingDbContext context)
        {
            _context = context;
        }
        public IActionResult AdminPayments() => RedirectToAction("MarketplaceMonitoring", "Admin");
        public IActionResult ClientPayments()
        {
            return View();
        }
        public IActionResult FreelancerPayments()
        {
            return View();
        }
        public async Task<IActionResult> ManagerPayments()
        {
            var payments = await _context.Payments
                .AsNoTracking()
                .ToListAsync();

            return View("~/Views/Payments/ManagerPayments.cshtml", payments);
        }
    }
}
