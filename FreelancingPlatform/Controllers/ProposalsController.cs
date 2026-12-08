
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
                return Unauthorized();

            var proposals = await _context.Proposals
                .Where(p => p.FreelancerId == userId)
                .OrderByDescending(p => p.ProposalDate)
                .ToListAsync();

            return View(proposals);
        }

        [HttpPost]
        [Authorize(Roles = "Freelancer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int projectId,
            string proposalDescription,
            IFormFile? proposalUpload)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
                return Unauthorized();

            var freelancerExists = await _context.Freelancers
                .AnyAsync(f => f.FreelancerId == userId);

            if (!freelancerExists)
                return BadRequest("Freelancer account not found.");

            if (string.IsNullOrWhiteSpace(proposalDescription))
                return BadRequest("Proposal description is required.");

            var projectIsOpen = await _context.Projects
                .AnyAsync(p => p.ProjectId == projectId &&
                               p.ProjectStatus == "Open");

            if (!projectIsOpen)
                return BadRequest(
                    "The selected project does not exist or is not Open.");

            var alreadySubmitted = await _context.Proposals
                .AnyAsync(p => p.ProjectId == projectId &&
                               p.FreelancerId == userId);

            if (alreadySubmitted)
                return BadRequest(
                    "You have already submitted a proposal for this project.");

            byte[]? fileData = null;

            if (proposalUpload != null)
            {
                if (proposalUpload.Length == 0)
                    return BadRequest("The uploaded file is empty.");

                if (proposalUpload.Length > MaxFileSize)
                    return BadRequest("The uploaded file must not exceed 5 MB.");

                var extension = Path.GetExtension(
                    proposalUpload.FileName).ToLowerInvariant();

                if (!AllowedExtensions.Contains(extension))
                    return BadRequest(
                        "Only PDF, DOC and DOCX files are allowed.");

                using var memoryStream = new MemoryStream();
                await proposalUpload.CopyToAsync(memoryStream);
                fileData = memoryStream.ToArray();
            }

            var proposal = new Proposal
            {
                ProjectId = projectId,
                FreelancerId = userId,
                ProposalDescription = proposalDescription.Trim(),
                ProposalDate = DateOnly.FromDateTime(DateTime.Today),
                ProposalStatus = "Pending",
                ProposalFile = fileData
            };

            _context.Proposals.Add(proposal);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your proposal was submitted successfully!";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            if (status != "Accepted" && status != "Rejected")
                return BadRequest("Invalid proposal status.");

            var proposal = await _context.Proposals.FindAsync(id);

            if (proposal == null)
                return NotFound();

            proposal.ProposalStatus = status;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
