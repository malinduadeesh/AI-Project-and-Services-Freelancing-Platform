using System.Security.Claims;
using FreelancingPlatform.Data;
using FreelancingPlatform.Models;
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

        [Authorize(Roles = "Client")]
        [HttpGet]
        public async Task<IActionResult> ClientReviews()
        {
            if (!TryGetUserId(out var clientUserId))
                return Unauthorized();

            return View(await GetReceivedReviewsAsync(clientUserId));
        }

        [Authorize(Roles = "Freelancer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitClientReview(
            int projectId,
            decimal rating,
            string? comment)
        {
            if (!TryGetUserId(out var freelancerUserId))
                return Unauthorized();

            if (projectId <= 0 || rating < 1 || rating > 5 ||
                decimal.Round(rating, 1) != rating ||
                (comment?.Length ?? 0) > 2000)
            {
                TempData["ReviewMessage"] =
                    "Choose a rating from 1 to 5 and keep comments under 2,000 characters.";
                return RedirectToAction("MyAssignments", "Freelancer");
            }

            var clientId = await _context.ProjectAssignments
                .AsNoTracking()
                .Where(assignment =>
                    assignment.ProjectId == projectId &&
                    assignment.FreelancerId == freelancerUserId &&
                    assignment.AssignmentStatus == "Active")
                .Select(assignment => (int?)assignment.Project.ClientId)
                .FirstOrDefaultAsync();

            if (!clientId.HasValue)
                return Forbid();

            _context.Reviews.Add(new Review
            {
                SenderId = freelancerUserId,
                ReceiverId = clientId.Value,
                ReviewRating = rating,
                Review1 = string.IsNullOrWhiteSpace(comment)
                    ? null
                    : comment.Trim()
            });

            await _context.SaveChangesAsync();
            TempData["ReviewMessage"] = "Your review and rating were sent to the client.";
            return RedirectToAction("MyAssignments", "Freelancer");
        }

        private async Task<ReceivedReviewsViewModel> GetReceivedReviewsAsync(int receiverUserId)
        {
            var reviews = await _context.Reviews
                .AsNoTracking()
                .Where(review => review.ReceiverId == receiverUserId)
                .OrderByDescending(review => review.ReviewId)
                .Select(review => new ReceivedReviewsViewModel.ReviewRow(
                    review.Sender.Firstname + " " + review.Sender.Lastname,
                    review.ReviewRating,
                    review.Review1 ?? string.Empty))
                .ToListAsync();

            return new ReceivedReviewsViewModel
            {
                AverageRating = reviews.Count == 0
                    ? null
                    : Math.Round(reviews.Average(review => review.Rating), 1),
                Reviews = reviews
            };
        }

        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out userId);
        }

        [Authorize(Roles = "Freelancer")]
        [HttpGet]
        public async Task<IActionResult> FreelancerReviews()
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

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

            decimal? averageRating = reviews.Count == 0
                ? null
                : Math.Round(reviews.Average(review => review.Rating), 1);

            return View("~/Views/reviews/FreelancerReviews.cshtml",
                new ReviewPageViewModel
                {
                    Reviews = reviews,
                    AverageRating = averageRating
                });
        }
    }
}