
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FreelancingPlatform.Data;
using FreelancingPlatform.Models;

namespace FreelancingPlatform.Controllers
{
    public class ProposalsController : Controller
    {
        private readonly FreelancingDbContext _context;

        public ProposalsController(FreelancingDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var proposals = await _context.Proposals
                .OrderByDescending(p => p.ProposalDate)
                .ToListAsync();

            return View(proposals);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Proposal proposal,
            IFormFile? proposalUpload)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            proposal.ProposalDate = DateOnly.FromDateTime(DateTime.Today);
            proposal.ProposalStatus = "Pending";

            if (proposalUpload != null && proposalUpload.Length > 0)
            {
                using var memoryStream = new MemoryStream();
                await proposalUpload.CopyToAsync(memoryStream);
                proposal.ProposalFile = memoryStream.ToArray();
            }
            else
            {
                proposal.ProposalFile = null;
            }

            _context.Proposals.Add(proposal);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your proposal was submitted successfully! You can view and track its status in My Proposals.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            if (status != "Accepted" && status != "Rejected")
            {
                return BadRequest("Invalid proposal status.");
            }

            var proposal = await _context.Proposals.FindAsync(id);

            if (proposal == null)
            {
                return NotFound();
            }

            proposal.ProposalStatus = status;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
