using FreelancingPlatform.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using FreelancingPlatform.ViewModels;
using FreelancingPlatform.Models;
using System.Security.Claims;

namespace FreelancingPlatform.Controllers
{
    public class PaymentsController : Controller
    {
        private readonly FreelancingDbContext _context;
        public PaymentsController(FreelancingDbContext context)
        {
            _context = context;
        }
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminPayments()
        {
            var payments = await PaymentRows().Select(ToRow()).ToListAsync();
            return View("~/Views/Payments/AdminPayments.cshtml", payments);
        }

        [Authorize(Roles = "Client")]
        public async Task<IActionResult> ClientPayments()
        {
            if (!TryGetUserId(out var userId)) return Forbid();

            var payments = await PaymentRows()
                .Where(payment => payment.Project.ClientId == userId)
                .Select(ToRow())
                .ToListAsync();
            return View("~/Views/payments/ClientPayments.cshtml", payments);
        }

        [Authorize(Roles = "Freelancer")]
        public async Task<IActionResult> FreelancerPayments()
        {
            if (!TryGetUserId(out var userId)) return Forbid();

            var payments = await PaymentRows()
                .Where(payment => payment.FreelancerId == userId)
                .Select(ToRow())
                .ToListAsync();
            return View("~/Views/payments/FreelancerPayments.cshtml", payments);
        }

        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> ManagerPayments()
        {
            var payments = await PaymentRows()
                .Select(ToRow())
                .ToListAsync();

            return View("~/Views/Payments/ManagerPayments.cshtml", payments);
        }

        private IQueryable<Payment> PaymentRows() =>
            _context.Payments.AsNoTracking();

        private static System.Linq.Expressions.Expression<Func<Payment, PaymentListItemViewModel>> ToRow() =>
            payment => new PaymentListItemViewModel
            {
                PaymentId = payment.PaymentId,
                ProjectTitle = payment.Project.ProjectTitle,
                ClientName = payment.Project.Client.ClientNavigation.Firstname + " " + payment.Project.Client.ClientNavigation.Lastname,
                FreelancerName = payment.Freelancer.FreelancerNavigation.Firstname + " " + payment.Freelancer.FreelancerNavigation.Lastname,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                Status = payment.PaymentStatus ?? "Unknown"
            };

        private bool TryGetUserId(out int userId) =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }
}
