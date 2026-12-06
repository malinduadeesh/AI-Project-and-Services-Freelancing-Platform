using FreelancingPlatform.Data;
using FreelancingPlatform.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FreelancingPlatform.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly FreelancingDbContext _context;

        public ReviewsController(FreelancingDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Client")]
        public async Task<IActionResult> ClientReviews()
        {
            if (!TryGetUserId(out var userId)) return Forbid();

            var model = new ReviewPageViewModel
            {
                Reviews = await _context.Reviews
                    .AsNoTracking()
                    .Where(review => review.ReceiverId == userId)
                    .OrderByDescending(review => review.ReviewId)
                    .Select(review => new ReviewCardViewModel
                    {
                        ReviewerName = $"{review.Sender.Firstname} {review.Sender.Lastname}",
                        Rating = review.ReviewRating,
                        Comment = review.Review1 ?? string.Empty
                    })
                    .ToListAsync()
            };

            return View("~/Views/reviews/ClientReviews.cshtml", model);
        }

        [Authorize(Roles = "Freelancer")]
        public async Task<IActionResult> FreelancerReviews()
        {
            if (!TryGetUserId(out var userId)) return Forbid();

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Where(review => review.ReceiverId == userId)
                .OrderByDescending(review => review.ReviewId)
                .Select(review => new ReviewCardViewModel
                {
                    ReviewerName = $"{review.Sender.Firstname} {review.Sender.Lastname}",
                    Rating = review.ReviewRating,
                    Comment = review.Review1 ?? string.Empty
                })
                .ToListAsync();

            var averageRating = await _context.Database
                .SqlQuery<decimal?>($"SELECT dbo.fn_average_freelancer_rating({userId}) AS [Value]")
                .SingleOrDefaultAsync();

            return View("~/Views/reviews/FreelancerReviews.cshtml", new ReviewPageViewModel
            {
                Reviews = reviews,
                AverageRating = averageRating
            });
        }

        private bool TryGetUserId(out int userId) =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }
}
