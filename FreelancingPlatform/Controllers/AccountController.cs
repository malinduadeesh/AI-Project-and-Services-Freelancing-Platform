using Microsoft.AspNetCore.Mvc;

namespace FreelancingPlatform.Controllers
{
    public class AccountController : Controller
    {
        public IActionResult Login()
        {
            return View();
        }
        public IActionResult FreelancerRegistration()
        {
            return View();
        }
        public IActionResult ClientRegistration()
        {
            return View();
        }
        public IActionResult Register()
        {
            return View();
        }
    }
}
