using Microsoft.AspNetCore.Mvc;

namespace FreelancingPlatform.Controllers
{
    public class ReviewsController : Controller
    {
        public IActionResult ClientReviews()
        {
            return View();
        }
        public IActionResult FreelancerReviews() 
        {
            return View();
        }
    }
}
