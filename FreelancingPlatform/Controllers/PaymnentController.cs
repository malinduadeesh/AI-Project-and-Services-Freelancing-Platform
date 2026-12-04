using Microsoft.AspNetCore.Mvc;

namespace FreelancingPlatform.Controllers
{
    public class PaymnentController : Controller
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
    }
}
