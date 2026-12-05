using Microsoft.AspNetCore.Mvc;

namespace FreelancingPlatform.Controllers
{
    public class ProjectsController : Controller
    {
        public IActionResult AdminProjects()
        {
            return View();
        }
        public IActionResult Browse()
        {
            return View();
        }
        public IActionResult ManagerProjects()
        {
            return View();
        }
    }
}