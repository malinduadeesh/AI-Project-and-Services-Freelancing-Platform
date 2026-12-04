using Microsoft.AspNetCore.Mvc;

namespace FreelancingPlatform.Controllers
{
    public class ManagerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}