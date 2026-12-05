using FreelancingPlatform.Models;
using FreelancingPlatform.Data;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace FreelancingPlatform.Controllers
{
    public class HomeController : Controller
    {
        private readonly FreelancingDbContext _context;
        public HomeController(FreelancingDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> TestConnection()
        {
            try
            {
                bool connected = await _context.Database.CanConnectAsync();

                return Content(
                    connected
                    ? "Successfully connected to Azure SQL!"
                    : "Could not connect to Azure SQL."
                );
            }
            catch (Exception ex)
            {
                return Content("Connection error: " + ex.Message);
            }
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}