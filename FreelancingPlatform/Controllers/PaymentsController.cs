using Microsoft.AspNetCore.Mvc;

namespace FreelancingPlatform.Controllers
{
    public class PaymentsController : Controller
    {
        public IActionResult AdminPayments()
        {
            return View();
        }
        public IActionResult ClientPayments()
        {
            return View();
        }
        public IActionResult FreelancerPayments()
        {
            return View();
        }
        public IActionResult ManagerPayments()
        {
            return View();
        }
    }
}
