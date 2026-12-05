using Microsoft.AspNetCore.Mvc;

namespace FreelancingPlatform.Controllers
{
    public class ComplaintsController : Controller
    {
        public IActionResult AdminComplaints()
        {
            return View();
        }
        public IActionResult ManagerComplaints()
        {
            return View();
        }
    }
}
