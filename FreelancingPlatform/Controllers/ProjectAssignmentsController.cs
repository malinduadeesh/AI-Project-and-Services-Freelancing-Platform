using System.Security.Claims;
using FreelancingPlatform.Data;
using FreelancingPlatform.Models;
using FreelancingPlatform.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FreelancingPlatform.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class ProjectAssignmentsController : Controller
    {
        private readonly FreelancingDbContext _context;

        public ProjectAssignmentsController(FreelancingDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Client")]
        [HttpGet]
        public async Task<IActionResult> ClientRequests()
        {
            if (!TryGetUserId(out var clientId))
                return Unauthorized();

            var model = new ClientAssignmentWorkflowViewModel
            {
                Projects = await _context.Projects
                    .AsNoTracking()
                    .Where(project => project.ClientId == clientId)
                    .OrderBy(project => project.ProjectTitle)
                    .Select(project => new ClientAssignmentWorkflowViewModel.ProjectOption(
                        project.ProjectId, project.ProjectTitle))
                    .ToListAsync(),
                Freelancers = await _context.Freelancers
                    .AsNoTracking()
                    .Where(freelancer => freelancer.FreelancerNavigation.IsActive)
                    .OrderBy(freelancer => freelancer.FreelancerNavigation.Lastname)
                    .ThenBy(freelancer => freelancer.FreelancerNavigation.Firstname)
                    .Select(freelancer => new ClientAssignmentWorkflowViewModel.FreelancerOption(
                        freelancer.FreelancerId,
                        freelancer.FreelancerNavigation.Firstname + " " + freelancer.FreelancerNavigation.Lastname))
                    .ToListAsync(),
                Assignments = await _context.ProjectAssignments
                    .AsNoTracking()
                    .Where(assignment => assignment.Project.ClientId == clientId)
                    .OrderByDescending(assignment => assignment.AssignedDate)
                    .Select(assignment => new ClientAssignmentWorkflowViewModel.AssignmentRow(
                        assignment.ProjectId,
                        assignment.FreelancerId,
                        assignment.Project.ProjectTitle,
                        assignment.Freelancer.FreelancerNavigation.Firstname + " " + assignment.Freelancer.FreelancerNavigation.Lastname,
                        assignment.AssignedDate,
                        assignment.Price,
                        assignment.AssignmentStatus ?? "Requested"))
                    .ToListAsync()
            };

            return View(model);
        }

        [Authorize(Roles = "Client")]
        [HttpPost]
        public async Task<IActionResult> CreateRequest(int projectId, int freelancerId)
        {
            if (!TryGetUserId(out var clientId))
                return Unauthorized();

            var ownsProject = await _context.Projects.AnyAsync(project =>
                project.ProjectId == projectId && project.ClientId == clientId);
            if (!ownsProject)
                return NotFound();

            var freelancerExists = await _context.Freelancers.AnyAsync(freelancer =>
                freelancer.FreelancerId == freelancerId &&
                freelancer.FreelancerNavigation.IsActive);
            if (!freelancerExists)
                return NotFound();

            var existingAssignment = await _context.ProjectAssignments
                .AnyAsync(assignment =>
                    assignment.ProjectId == projectId &&
                    assignment.FreelancerId == freelancerId);
            if (existingAssignment)
            {
                TempData["AssignmentMessage"] =
                    "A request already exists for this project and freelancer.";
                return RedirectToAction(nameof(ClientRequests));
            }

            _context.ProjectAssignments.Add(new ProjectAssignment
            {
                ProjectId = projectId,
                FreelancerId = freelancerId,
                AssignedDate = DateOnly.FromDateTime(DateTime.Today),
                Price = null,
                AssignmentStatus = "Requested"
            });

            await _context.SaveChangesAsync();
            TempData["AssignmentMessage"] =
                "Request sent. The freelancer can now propose a price.";
            return RedirectToAction(nameof(ClientRequests));
        }

        [Authorize(Roles = "Freelancer")]
        [HttpPost]
        public async Task<IActionResult> ProposePrice(int projectId, decimal? proposedPrice)
        {
            if (!TryGetUserId(out var freelancerId))
                return Unauthorized();

            if (proposedPrice is null || proposedPrice <= 0 || proposedPrice > 99999999.99m)
            {
                TempData["AssignmentMessage"] =
                    "Enter a price greater than zero and within the allowed limit.";
                return RedirectToAction("MyAssignments", "Freelancer");
            }

            var assignment = await _context.ProjectAssignments.FindAsync(projectId, freelancerId);
            if (assignment is null)
                return NotFound();

            var currentStatus = assignment.AssignmentStatus?.Trim();
            var terminalStatus = new[]
                { "Active", "Completed", "Cancelled", "Canceled", "Rejected", "Declined" }
                .Contains(currentStatus, StringComparer.OrdinalIgnoreCase);

            // In this workflow, a null price means the client request still needs a quote.
            // Older rows may use "Assigned" instead of "Requested", so accept any
            // non-terminal, unpriced assignment owned by this freelancer.
            if (assignment.Price.HasValue || terminalStatus)
            {
                TempData["AssignmentMessage"] =
                    "This request is no longer waiting for your price.";
                return RedirectToAction("MyAssignments", "Freelancer");
            }

            assignment.Price = decimal.Round(proposedPrice.Value, 2);
            assignment.AssignmentStatus = "Awaiting Client Approval";
            await _context.SaveChangesAsync();

            TempData["AssignmentMessage"] =
                "Your price was sent to the client for approval.";
            return RedirectToAction("MyAssignments", "Freelancer");
        }

        [Authorize(Roles = "Client")]
        [HttpPost]
        public async Task<IActionResult> AcceptPrice(int projectId, int freelancerId)
        {
            if (!TryGetUserId(out var clientId))
                return Unauthorized();

            var assignment = await _context.ProjectAssignments
                .Include(item => item.Project)
                .FirstOrDefaultAsync(item =>
                    item.ProjectId == projectId &&
                    item.FreelancerId == freelancerId &&
                    item.Project.ClientId == clientId);

            if (assignment is null)
                return NotFound();

            if (assignment.Price is null ||
                assignment.Price <= 0 ||
                assignment.AssignmentStatus != "Awaiting Client Approval")
            {
                TempData["AssignmentMessage"] =
                    "This assignment has no price waiting for approval.";
                return RedirectToAction(nameof(ClientRequests));
            }

            assignment.AssignmentStatus = "Active";
            await _context.SaveChangesAsync();

            TempData["AssignmentMessage"] =
                "Price accepted. The assignment is now active.";
            return RedirectToAction(nameof(ClientRequests));
        }

        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out userId);
        }
    }
}
