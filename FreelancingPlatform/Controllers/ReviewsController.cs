using System.Security.Claims;
using FreelancingPlatform.Data;
using FreelancingPlatform.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FreelancingPlatform.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly FreelancingDbContext _context;

        public ReviewsController(FreelancingDbContext context)
        {
            _context = context;
        }

        public IActionResult ClientReviews()
        {
            return View();
        }

        [Authorize(Roles = "Freelancer")]
        [HttpGet]
        public async Task<IActionResult> FreelancerReviews()
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var freelancerUserId))
            {
                return Unauthorized();
            }

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Where(review => review.ReceiverId == freelancerUserId)
                .OrderByDescending(review => review.ReviewId)
                .Select(review => new FreelancerReviewsViewModel.ReviewRow(
                    review.Sender.Firstname + " " + review.Sender.Lastname,
                    review.ReviewRating,
                    review.Review1 ?? string.Empty))
                .ToListAsync();

            return View(new FreelancerReviewsViewModel
            {
                AverageRating = reviews.Count == 0
                    ? null
                    : Math.Round(reviews.Average(review => review.Rating), 1),
                Reviews = reviews
            });
        }
    }
}