
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using System.Security.Claims;
using FreelancingPlatform.Services;
using FreelancingPlatform.Filters;
using System.Data;
using Microsoft.EntityFrameworkCore;
using FreelancingPlatform.Data;
namespace FreelancingPlatform.Controllers
{
    [Authorize(Roles = "Freelancer")]
    public class FreelancerController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly FreelancingDbContext _context;

        public FreelancerController(
            IConfiguration configuration,
            FreelancingDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Dashboard()
        {
            return View();
        }

        [HttpGet("/api/freelancer/dashboard")]
        [TypeFilter(typeof(SqlExceptionFilter))]
        public async Task<IActionResult> GetDashboardData()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int freelancerId))
                return Unauthorized();

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database is not configured.");

            await using var connection =
                new SqlConnection(connectionString);

            await SqlConnectionService.OpenWithRetryAsync(connection);

            const string sql = """
        SELECT
            u.Firstname,

            (SELECT COUNT(*)
             FROM dbo.Project
             WHERE Project_Status = 'Open')
             AS AvailableProjects,

            (SELECT COUNT(*)
             FROM dbo.Proposal
             WHERE Freelancer_ID = @FreelancerId)
             AS MyProposals,

            (SELECT COUNT(*)
             FROM dbo.Project_Assignment
             WHERE Freelancer_ID = @FreelancerId
               AND Assignment_Status IN ('Active', 'Assigned'))
             AS ActiveAssignments,

            COALESCE(f.Earnings, 0) AS TotalEarnings

        FROM dbo.Freelancer f
        INNER JOIN dbo.[User] u
            ON f.Freelancer_ID = u.User_ID

        WHERE f.Freelancer_ID = @FreelancerId;
        """;

            await using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@FreelancerId", SqlDbType.Int
            ).Value = freelancerId;

            await using var reader =
                await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return NotFound("Freelancer profile not found.");

            return Ok(new
            {
                firstname = reader.GetString(0),
                availableProjects = reader.GetInt32(1),
                myProposals = reader.GetInt32(2),
                activeAssignments = reader.GetInt32(3),
                totalEarnings = reader.GetDecimal(4)
            });
        }

        [HttpGet("/api/freelancer/recommended-projects")]
        [TypeFilter(typeof(SqlExceptionFilter))]
        public async Task<IActionResult> GetRecommendedProjects()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int freelancerId))
                return Unauthorized();

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database is not configured.");

            await using var connection =
                new SqlConnection(connectionString);

            await SqlConnectionService.OpenWithRetryAsync(connection);

            const string sql = """
        SELECT TOP (4)
            p.Project_ID,
            p.Project_Title,
            p.Project_Description,
            p.Project_Status,
            CONCAT(u.Firstname, ' ', u.Lastname) AS ClientName,
            COUNT(DISTINCT prs.Skill_ID) AS MatchingSkills
        FROM dbo.Project p
        INNER JOIN dbo.[User] u
            ON p.Client_ID = u.User_ID
        INNER JOIN dbo.Project_Required_Skill prs
            ON p.Project_ID = prs.Project_ID
        INNER JOIN dbo.Freelancer_Skill fs
            ON prs.Skill_ID = fs.Skill_ID
        WHERE fs.Freelancer_ID = @FreelancerId
          AND p.Project_Status = 'Open'
        GROUP BY
            p.Project_ID,
            p.Project_Title,
            p.Project_Description,
            p.Project_Status,
            u.Firstname,
            u.Lastname
        ORDER BY MatchingSkills DESC, p.Project_ID DESC;
        """;

            await using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@FreelancerId", SqlDbType.Int
            ).Value = freelancerId;

            await using var reader =
                await command.ExecuteReaderAsync();

            var projects = new List<object>();

            while (await reader.ReadAsync())
            {
                projects.Add(new
                {
                    projectId = reader.GetInt32(0),
                    title = reader.GetString(1),
                    description = reader.IsDBNull(2)
                        ? "" : reader.GetString(2),
                    status = reader.GetString(3),
                    clientName = reader.GetString(4),
                    matchingSkills = reader.GetInt32(5)
                });
            }

            return Ok(projects);
        }

        [HttpGet("/api/freelancer/current-assignment")]
        [TypeFilter(typeof(SqlExceptionFilter))]
        public async Task<IActionResult> GetCurrentAssignment()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int freelancerId))
                return Unauthorized();

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database is not configured.");

            await using var connection =
                new SqlConnection(connectionString);

            await SqlConnectionService.OpenWithRetryAsync(connection);

            const string sql = """
        SELECT TOP (1)
            p.Project_ID,
            p.Project_Title,
            CONCAT(u.Firstname, ' ', u.Lastname) AS ClientName,
            pa.Assigned_Date,
            pa.Price,
            pa.Assignment_Status
        FROM dbo.Project_Assignment pa
        INNER JOIN dbo.Project p
            ON pa.Project_ID = p.Project_ID
        INNER JOIN dbo.[User] u
            ON p.Client_ID = u.User_ID
        WHERE pa.Freelancer_ID = @FreelancerId
          AND pa.Assignment_Status IN ('Active', 'Assigned')
        ORDER BY pa.Assigned_Date DESC, pa.Project_ID DESC;
        """;

            await using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@FreelancerId", SqlDbType.Int
            ).Value = freelancerId;

            await using var reader =
                await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return Ok(new { hasAssignment = false });

            return Ok(new
            {
                hasAssignment = true,
                projectId = reader.GetInt32(0),
                title = reader.GetString(1),
                clientName = reader.GetString(2),
                assignedDate = reader.IsDBNull(3)
                    ? null : reader.GetDateTime(3).ToString("yyyy-MM-dd"),
                price = reader.IsDBNull(4)
                    ? (decimal?)null : reader.GetDecimal(4),
                status = reader.GetString(5)
            });
        }

        [HttpGet("/api/freelancer/projects")]
        [TypeFilter(typeof(SqlExceptionFilter))]
        public async Task<IActionResult> GetAvailableProjects()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int freelancerId))
                return Unauthorized();

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database is not configured.");

            await using var connection =
                new SqlConnection(connectionString);

            await SqlConnectionService.OpenWithRetryAsync(connection);

            const string sql = """
        SELECT
            p.Project_ID,
            p.Project_Title,
            p.Project_Description,
            CONCAT(u.Firstname, ' ', u.Lastname) AS ClientName,
            p.Project_Date,
            p.Project_Status,

            (SELECT STRING_AGG(
                CAST(s.Skill AS NVARCHAR(MAX)), ', ')
             FROM dbo.Project_Required_Skill prs
             INNER JOIN dbo.AI_Skill s
                 ON prs.Skill_ID = s.Skill_ID
             WHERE prs.Project_ID = p.Project_ID)
             AS RequiredSkills,

            (SELECT STRING_AGG(
                CAST(s.Service AS NVARCHAR(MAX)), ', ')
             FROM dbo.Project_Service ps
             INNER JOIN dbo.AI_Service s
                 ON ps.Service_ID = s.Service_ID
             WHERE ps.Project_ID = p.Project_ID)
             AS RequiredServices,

            CAST(CASE WHEN EXISTS
            (
                SELECT 1
                FROM dbo.Proposal pr
                WHERE pr.Project_ID = p.Project_ID
                  AND pr.Freelancer_ID = @FreelancerId
            )
            THEN 1 ELSE 0 END AS BIT)
            AS HasSubmittedProposal

        FROM dbo.Project p
        INNER JOIN dbo.[User] u
            ON p.Client_ID = u.User_ID

        WHERE p.Project_Status = 'Open'

        ORDER BY p.Project_Date DESC,
                 p.Project_ID DESC;
        """;

            await using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@FreelancerId", SqlDbType.Int
            ).Value = freelancerId;

            await using var reader =
                await command.ExecuteReaderAsync();

            var projects = new List<object>();

            while (await reader.ReadAsync())
            {
                projects.Add(new
                {
                    projectId = reader.GetInt32(0),

                    title = reader.GetString(1),

                    description = reader.IsDBNull(2)
                        ? "" : reader.GetString(2),

                    clientName = reader.GetString(3),

                    projectDate = reader.GetDateTime(4)
                        .ToString("yyyy-MM-dd"),

                    status = reader.GetString(5),

                    skills = reader.IsDBNull(6)
                        ? Array.Empty<string>()
                        : reader.GetString(6).Split(
                            ", ",
                            StringSplitOptions.RemoveEmptyEntries),

                    services = reader.IsDBNull(7)
                        ? Array.Empty<string>()
                        : reader.GetString(7).Split(
                            ", ",
                            StringSplitOptions.RemoveEmptyEntries),

                    hasSubmittedProposal = reader.GetBoolean(8)
                });
            }

            return Ok(projects);
        }

        public IActionResult Profile()
        {
            return View();
        }

        public IActionResult Projects()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> MyAssignments()
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Unauthorized();
            }

            var assignments = await _context.ProjectAssignments
                .Include(a => a.Project)
                .Where(a => a.FreelancerId == userId)
                .OrderByDescending(a => a.AssignedDate)
                .ToListAsync();

            return View(assignments);
        }
    }
}
