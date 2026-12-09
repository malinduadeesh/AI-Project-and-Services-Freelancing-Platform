
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FreelancingPlatform.Data;
using FreelancingPlatform.Models;

namespace FreelancingPlatform.Controllers
{
    public class ProposalsController : Controller
    {
        private readonly FreelancingDbContext _context;

        private const long MaxFileSize = 5 * 1024 * 1024;

        private static readonly string[] AllowedExtensions =
        {
            ".pdf", ".doc", ".docx"
        };

        public ProposalsController(FreelancingDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Freelancer")]
        public async Task<IActionResult> Index()
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Unauthorized();
            }

            var proposals = await _context.Proposals
                .Include(p => p.Project)
                .AsNoTracking()
                .Where(p => p.FreelancerId == userId)
                .OrderByDescending(p => p.ProposalDate)
                .ToListAsync();

            return View(proposals);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> AdminProposals()
        {
            var proposals = await _context.Proposals
                .AsNoTracking()
                .OrderByDescending(p => p.ProposalDate)
                .ToListAsync();

            return View("~/Views/Proposals/AdminProposals.cshtml", proposals);
        }

        [Authorize(Roles = "Freelancer")]
        [HttpGet]
        public IActionResult Success()
        {
            return View();
        }

        private IActionResult ReturnToProposalForm(
            int projectId,
            string? projectTitle,
            string error,
            string? description)
        {
            ViewBag.ProjectId = projectId;
            ViewBag.ProjectTitle = projectTitle;
            ViewBag.ErrorMessage = error;
            ViewBag.ProposalDescription = description;

            return View("Create");
        }

        [Authorize(Roles = "Freelancer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromForm] int projectId,
            [FromForm] string proposalDescription,
            [FromForm] IFormFile? proposalUpload)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Unauthorized();
            }

            if (projectId <= 0)
            {
                return ReturnToProposalForm(
                    projectId, null,
                    "Invalid project ID. Please select a project again.",
                    proposalDescription);
            }

            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.ProjectId == projectId);

            if (project == null)
            {
                return ReturnToProposalForm(
                    projectId, null,
                    "The selected project could not be found.",
                    proposalDescription);
            }

            string? projectTitle = project.ProjectTitle;

            if (!string.Equals(
                project.ProjectStatus?.Trim(),
                "Open",
                StringComparison.OrdinalIgnoreCase))
            {
                return ReturnToProposalForm(
                    projectId, projectTitle,
                    "This project is not available for proposals.",
                    proposalDescription);
            }

            if (string.IsNullOrWhiteSpace(proposalDescription))
            {
                return ReturnToProposalForm(
                    projectId, projectTitle,
                    "Please enter your proposal description.",
                    proposalDescription);
            }

            var freelancerExists = await _context.Freelancers
                .AnyAsync(f => f.FreelancerId == userId);

            if (!freelancerExists)
            {
                return ReturnToProposalForm(
                    projectId, projectTitle,
                    "Your freelancer account could not be found.",
                    proposalDescription);
            }

            var alreadySubmitted = await _context.Proposals
                .AnyAsync(p =>
                    p.ProjectId == projectId &&
                    p.FreelancerId == userId);

            if (alreadySubmitted)
            {
                return ReturnToProposalForm(
                    projectId, projectTitle,
                    "You have already submitted a proposal for this project.",
                    proposalDescription);
            }

            byte[]? fileData = null;

            if (proposalUpload != null)
            {
                if (proposalUpload.Length == 0)
                {
                    return ReturnToProposalForm(
                        projectId, projectTitle,
                        "The uploaded file is empty.",
                        proposalDescription);
                }

                if (proposalUpload.Length > MaxFileSize)
                {
                    return ReturnToProposalForm(
                        projectId, projectTitle,
                        "The maximum file size is 5 MB.",
                        proposalDescription);
                }

                var extension = Path.GetExtension(
                    proposalUpload.FileName).ToLowerInvariant();

                if (!AllowedExtensions.Contains(extension))
                {
                    return ReturnToProposalForm(
                        projectId, projectTitle,
                        "Only PDF, DOC and DOCX files are allowed.",
                        proposalDescription);
                }

                using var memoryStream = new MemoryStream();
                await proposalUpload.CopyToAsync(memoryStream);
                fileData = memoryStream.ToArray();
            }

            var proposal = new Proposal
            {
                ProjectId = projectId,
                FreelancerId = userId,
                ProposalDate = DateOnly.FromDateTime(DateTime.Today),
                ProposalDescription = proposalDescription.Trim(),
                ProposalFile = fileData,
                ProposalStatus = "Pending"
            };

            try
            {
                _context.Proposals.Add(proposal);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Success));
            }
            catch (DbUpdateException)
            {
                _context.Entry(proposal).State = EntityState.Detached;

                return ReturnToProposalForm(
                    projectId, projectTitle,
                    "The proposal could not be saved. Please try again.",
                    proposalDescription);
            }
            catch (Exception)
            {
                _context.Entry(proposal).State = EntityState.Detached;

                return ReturnToProposalForm(
                    projectId, projectTitle,
                    "An unexpected error occurred while submitting your proposal.",
                    proposalDescription);
            }
        }
    }
}
