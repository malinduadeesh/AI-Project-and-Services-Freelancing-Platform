
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace FreelancingPlatform.Controllers
{
    [AutoValidateAntiforgeryToken]
    public class AISkillsController : Controller
    {
        private readonly IConfiguration _configuration;

        public AISkillsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            return View();
        }

        // GET: Display all AI skills
        [HttpGet("/api/ai-skills")]
        public async Task<IActionResult> GetSkills()
        {
            var skills = new List<object>();

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"SELECT Skill_ID, Skill
                             FROM dbo.AI_Skill
                             ORDER BY Skill_ID";

            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                skills.Add(new
                {
                    skillId = reader.GetInt32(0),
                    skill = reader.GetString(1)
                });
            }

            return Ok(skills);
        }

        // POST: Add a new AI skill
        [HttpPost("/api/ai-skills")]
        public async Task<IActionResult> AddSkill(
            [FromBody] SkillRequest? request)
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            string? skill = request?.Skill?.Trim();

            if (string.IsNullOrWhiteSpace(skill))
            {
                return BadRequest(new
                {
                    message = "Skill name is required."
                });
            }

            if (skill.Length > 100)
            {
                return BadRequest(new
                {
                    message = "Skill name is too long."
                });
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection =
                new SqlConnection(connectionString);

            try
            {
                await connection.OpenAsync();

                string query = @"INSERT INTO dbo.AI_Skill (Skill)
                                 VALUES (@Skill)";

                using var command =
                    new SqlCommand(query, connection);

                command.Parameters.Add(
                    "@Skill", SqlDbType.NVarChar, 100).Value = skill;

                await command.ExecuteNonQueryAsync();

                return Ok(new
                {
                    message = "AI skill added successfully."
                });
            }
            catch (SqlException ex)
                when (ex.Number == 2601 || ex.Number == 2627)
            {
                return BadRequest(new
                {
                    message = "This AI skill already exists."
                });
            }
            catch (SqlException)
            {
                return BadRequest(new
                {
                    message = "Unable to add AI skill."
                });
            }
        }

        // PUT: Update an existing AI skill
        [HttpPut("/api/ai-skills/{id}")]
        public async Task<IActionResult> UpdateSkill(
            int id, [FromBody] SkillRequest? request)
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            string? skill = request?.Skill?.Trim();

            if (string.IsNullOrWhiteSpace(skill))
            {
                return BadRequest(new
                {
                    message = "Skill name is required."
                });
            }

            if (skill.Length > 100)
            {
                return BadRequest(new
                {
                    message = "Skill name is too long."
                });
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            try
            {
                using var connection =
                    new SqlConnection(connectionString);

                await connection.OpenAsync();

                string query = @"UPDATE dbo.AI_Skill
                                 SET Skill = @Skill
                                 WHERE Skill_ID = @Skill_ID";

                using var command =
                    new SqlCommand(query, connection);

                command.Parameters.Add(
                    "@Skill", SqlDbType.NVarChar, 100).Value = skill;

                command.Parameters.Add(
                    "@Skill_ID", SqlDbType.Int).Value = id;

                int rowsAffected =
                    await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound(new
                    {
                        message = "AI skill not found."
                    });
                }

                return Ok(new
                {
                    message = "AI skill updated successfully."
                });
            }
            catch (SqlException ex)
                when (ex.Number == 2601 || ex.Number == 2627)
            {
                return BadRequest(new
                {
                    message = "This AI skill already exists."
                });
            }
            catch (SqlException)
            {
                return BadRequest(new
                {
                    message = "Unable to update AI skill."
                });
            }
        }

        // DELETE: Delete an AI skill
        [HttpDelete("/api/ai-skills/{id}")]
        public async Task<IActionResult> DeleteSkill(int id)
        {
            if (User.Identity?.IsAuthenticated != true ||
                !User.IsInRole("Admin"))
            {
                return StatusCode(403);
            }

            try
            {
                string connectionString =
                    _configuration.GetConnectionString("DefaultConnection")!;

                using var connection =
                    new SqlConnection(connectionString);

                await connection.OpenAsync();

                string query = @"DELETE FROM dbo.AI_Skill
                                 WHERE Skill_ID = @Skill_ID";

                using var command =
                    new SqlCommand(query, connection);

                command.Parameters.Add(
                    "@Skill_ID", SqlDbType.Int).Value = id;

                int rowsAffected =
                    await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound(new
                    {
                        message = "AI skill not found."
                    });
                }

                return Ok(new
                {
                    message = "AI skill deleted successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return Conflict(new
                {
                    message = "Cannot delete this AI skill because it is in use."
                });
            }
            catch (SqlException)
            {
                return StatusCode(500, new
                {
                    message = "Unable to delete AI skill."
                });
            }
        }

        public class SkillRequest
        {
            public string? Skill { get; set; }
        }
    }
}
