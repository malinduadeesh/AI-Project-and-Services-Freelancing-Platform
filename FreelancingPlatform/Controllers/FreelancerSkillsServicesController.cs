using FreelancingPlatform.Filters;
using FreelancingPlatform.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace FreelancingPlatform.Controllers
{
    [ApiController]
    [Authorize(Roles = "Freelancer")]
    [AutoValidateAntiforgeryToken]
    [TypeFilter(typeof(SqlExceptionFilter))]
    [Route("api/freelancer-skills-services")]
    public class FreelancerSkillsServicesController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public FreelancerSkillsServicesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        private bool IsOwnProfile(int freelancerId)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(userId, out int loggedInUserId)
                && loggedInUserId == freelancerId;
        }

        [HttpGet("catalogue")]
        public async Task<IActionResult> GetCatalogue()
        {
            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500,
                    "Database connection is not configured.");

            await using var connection =
                new SqlConnection(connectionString);

            await SqlConnectionService.OpenWithRetryAsync(connection);

            var skills = new List<string>();
            var services = new List<string>();

            const string skillsSql = """
        SELECT Skill
        FROM dbo.AI_Skill
        ORDER BY Skill;
        """;

            await using (var command =
                new SqlCommand(skillsSql, connection))
            {
                await using var reader =
                    await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                    skills.Add(reader.GetString(0));
            }

            const string servicesSql = """
        SELECT Service
        FROM dbo.AI_Service
        ORDER BY Service;
        """;

            await using (var command =
                new SqlCommand(servicesSql, connection))
            {
                await using var reader =
                    await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                    services.Add(reader.GetString(0));
            }

            return Ok(new { skills, services });
        }

        [HttpGet("{freelancerId:int}")]
        public async Task<IActionResult> GetSkillsServices(int freelancerId)
        {
            if (!IsOwnProfile(freelancerId))
                return Forbid();

            var connectionString =
                        _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database connection is not configured.");

            await using var connection = new SqlConnection(connectionString);
            await SqlConnectionService.OpenWithRetryAsync(connection);

            var skills = new List<string>();
            var services = new List<string>();

            const string skillsSql = """
                SELECT s.Skill
                FROM dbo.Freelancer_Skill fs
                INNER JOIN dbo.AI_Skill s ON fs.Skill_ID = s.Skill_ID
                WHERE fs.Freelancer_ID = @id
                """;

            await using (var command = new SqlCommand(skillsSql, connection))
            {
                command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = freelancerId;

                await using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                    skills.Add(reader.GetString(0));
            }

            const string servicesSql = """
                SELECT s.Service
                FROM dbo.Freelancer_Service fs
                INNER JOIN dbo.AI_Service s ON fs.Service_ID = s.Service_ID
                WHERE fs.Freelancer_ID = @id
                """;

            await using (var command = new SqlCommand(servicesSql, connection))
            {
                command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = freelancerId;

                await using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                    services.Add(reader.GetString(0));
            }

            return Ok(new { freelancerId, skills, services });
        }


        [HttpPost("{freelancerId:int}/skills")]
        public async Task<IActionResult> AddSkill(
    int freelancerId, [FromBody] AddSkillRequest request)
        {
            if (!IsOwnProfile(freelancerId))
                return Forbid();

            var skillName = request?.Name?.Trim();

            if (string.IsNullOrWhiteSpace(skillName))
                return BadRequest("Skill name is required.");

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database connection is not configured.");

            await using var connection = new SqlConnection(connectionString);
            await SqlConnectionService.OpenWithRetryAsync(connection);

            await using var transaction = (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {

                const string sql = """
    DECLARE @skillId INT;

    SELECT @skillId = Skill_ID
    FROM dbo.AI_Skill WITH (UPDLOCK, HOLDLOCK)
    WHERE Skill = @name;

    IF @skillId IS NULL
    BEGIN
        SELECT 0;
        RETURN;
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM dbo.Freelancer_Skill WITH (UPDLOCK, HOLDLOCK)
        WHERE Freelancer_ID = @freelancerId
        AND Skill_ID = @skillId
    )
    BEGIN
        INSERT INTO dbo.Freelancer_Skill (Freelancer_ID, Skill_ID)
        VALUES (@freelancerId, @skillId);
    END;

    SELECT 1;
    """;



                await using var command = new SqlCommand(sql, connection, transaction);
                command.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 200)
                    .Value = skillName;
                command.Parameters.Add("@freelancerId", System.Data.SqlDbType.Int)
                    .Value = freelancerId;

                var result = Convert.ToInt32(
    await command.ExecuteScalarAsync());

                if (result != 1)
                {
                    await transaction.RollbackAsync();

                    return BadRequest(
                        "Please select an existing skill from the administrator-managed catalogue.");
                }

                await transaction.CommitAsync();

                return Ok(new { message = "Skill saved successfully." });
            }
            catch (SqlException ex)
            {
                Console.WriteLine("AddSkill SQL Error: " + ex.Message);
                Console.WriteLine("SQL Error Number: " + ex.Number);

                await transaction.RollbackAsync();

                return StatusCode(500, "Unable to save skill.");
            }
        }

        [HttpPost("{freelancerId:int}/services")]
        public async Task<IActionResult> AddService(
    int freelancerId, [FromBody] AddServiceRequest request)
        {
            if (!IsOwnProfile(freelancerId))
                return Forbid();

            var serviceName = request?.Name?.Trim();

            if (string.IsNullOrWhiteSpace(serviceName))
                return BadRequest("Service name is required.");

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database connection is not configured.");

            await using var connection = new SqlConnection(connectionString);
            await SqlConnectionService.OpenWithRetryAsync(connection);

            await using var transaction = (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {


                const string sql = """
    DECLARE @serviceId INT;

    SELECT @serviceId = Service_ID
    FROM dbo.AI_Service WITH (UPDLOCK, HOLDLOCK)
    WHERE Service = @name;

    IF @serviceId IS NULL
    BEGIN
        SELECT 0;
        RETURN;
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM dbo.Freelancer_Service WITH (UPDLOCK, HOLDLOCK)
        WHERE Freelancer_ID = @freelancerId
          AND Service_ID = @serviceId
    )
    BEGIN
        INSERT INTO dbo.Freelancer_Service
            (Freelancer_ID, Service_ID)
        VALUES (@freelancerId, @serviceId);
    END;

    SELECT 1;
    """;

                await using var command = new SqlCommand(sql, connection, transaction);

                command.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 200)
                    .Value = serviceName;

                command.Parameters.Add("@freelancerId", System.Data.SqlDbType.Int)
                    .Value = freelancerId;

                var result = Convert.ToInt32(
    await command.ExecuteScalarAsync());

                if (result != 1)
                {
                    await transaction.RollbackAsync();

                    return BadRequest(
                        "Please select an existing service from the administrator-managed catalogue.");
                }

                await transaction.CommitAsync();

                return Ok(new { message = "Service saved successfully." });
            }
            catch (SqlException)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "Unable to save service.");
            }
        }

        [HttpPut("{freelancerId:int}/skills")]
        public async Task<IActionResult> EditSkill(
    int freelancerId,
    [FromBody] EditSkillRequest request)
        {
            if (!IsOwnProfile(freelancerId))
                return Forbid();

            var oldName = request?.OldName?.Trim();
            var newName = request?.NewName?.Trim();

            if (string.IsNullOrWhiteSpace(oldName) ||
                string.IsNullOrWhiteSpace(newName))
                return BadRequest("Skill names are required.");

            if (oldName.Length > 200 || newName.Length > 200)
                return BadRequest("Skill name is too long.");

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database connection is not configured.");

            await using var connection = new SqlConnection(connectionString);
            await SqlConnectionService.OpenWithRetryAsync(connection);

            await using var transaction = (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {
                const string sql = """
                    DECLARE @oldId INT;
                    DECLARE @newId INT;

                    SELECT @oldId = s.Skill_ID
                    FROM dbo.AI_Skill s
                    INNER JOIN dbo.Freelancer_Skill fs WITH (UPDLOCK, HOLDLOCK)
                        ON s.Skill_ID = fs.Skill_ID
                    WHERE s.Skill = @oldName
                      AND fs.Freelancer_ID = @freelancerId;

                    IF @oldId IS NULL
                    BEGIN
                        SELECT 0;
                        RETURN;
                    END;

                    SELECT @newId = Skill_ID
                    FROM dbo.AI_Skill WITH (UPDLOCK, HOLDLOCK)
                    WHERE Skill = @newName;

                    IF @newId IS NULL
                    BEGIN
                     SELECT -2;
                     RETURN;
                    END;

                    IF @oldId <> @newId
                    BEGIN
                        IF EXISTS (
                            SELECT 1
                            FROM dbo.Freelancer_Skill WITH (UPDLOCK, HOLDLOCK)
                            WHERE Freelancer_ID = @freelancerId
                              AND Skill_ID = @newId
                        )
                        BEGIN
                            SELECT -1;
                            RETURN;
                        END;

                        UPDATE dbo.Freelancer_Skill
                        SET Skill_ID = @newId
                        WHERE Freelancer_ID = @freelancerId
                          AND Skill_ID = @oldId;
                    END;

                    SELECT 1;
                    """;

                await using var command =
                    new SqlCommand(sql, connection, transaction);

                command.Parameters.Add(
                    "@oldName", System.Data.SqlDbType.NVarChar, 200)
                    .Value = oldName;

                command.Parameters.Add(
                    "@newName", System.Data.SqlDbType.NVarChar, 200)
                    .Value = newName;

                command.Parameters.Add(
                    "@freelancerId", System.Data.SqlDbType.Int)
                    .Value = freelancerId;

                var result = Convert.ToInt32(
                    await command.ExecuteScalarAsync());

                if (result != 1)
                {
                    await transaction.RollbackAsync();

                    if (result == -1)
                        return Conflict("Skill already assigned.");

                    if (result == -2)
                        return BadRequest(
                            "Please select an existing skill from the administrator-managed catalogue.");

                    return NotFound("Skill not found.");
                }

                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Skill updated successfully."
                });
            }
            catch (SqlException)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "Unable to update skill.");
            }
        }

        public class EditSkillRequest
        {
            public string? OldName { get; set; }
            public string? NewName { get; set; }
        }


        [HttpPut("{freelancerId:int}/services")]
        public async Task<IActionResult> EditService(
    int freelancerId,
    [FromBody] EditServiceRequest request)
        {
            if (!IsOwnProfile(freelancerId))
                return Forbid();

            var oldName = request?.OldName?.Trim();
            var newName = request?.NewName?.Trim();

            if (string.IsNullOrWhiteSpace(oldName) ||
                string.IsNullOrWhiteSpace(newName))
                return BadRequest("Service names are required.");

            if (oldName.Length > 200 || newName.Length > 200)
                return BadRequest("Service name is too long.");

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database connection is not configured.");

            await using var connection = new SqlConnection(connectionString);
            await SqlConnectionService.OpenWithRetryAsync(connection);

            await using var transaction = (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {
                const string sql = """
                    DECLARE @oldId INT;
                    DECLARE @newId INT;

                    SELECT @oldId = s.Service_ID
                    FROM dbo.AI_Service s
                    INNER JOIN dbo.Freelancer_Service fs
                        ON s.Service_ID = fs.Service_ID
                    WHERE s.Service = @oldName
                      AND fs.Freelancer_ID = @freelancerId;

                    IF @oldId IS NULL
                    BEGIN
                        SELECT 0;
                        RETURN;
                    END;

                    SELECT @newId = Service_ID
                    FROM dbo.AI_Service WITH (UPDLOCK, HOLDLOCK)
                    WHERE Service = @newName;

                    IF @newId IS NULL
                    BEGIN
                     SELECT -2;
                     RETURN;
                    END;

                    IF @oldId <> @newId
                    BEGIN
                        IF EXISTS (
                            SELECT 1
                            FROM dbo.Freelancer_Service
                            WHERE Freelancer_ID = @freelancerId
                              AND Service_ID = @newId
                        )
                        BEGIN
                            SELECT -1;
                            RETURN;
                        END;

                        UPDATE dbo.Freelancer_Service
                        SET Service_ID = @newId
                        WHERE Freelancer_ID = @freelancerId
                          AND Service_ID = @oldId;
                    END;

                    SELECT 1;
                    """;

                await using var command =
                    new SqlCommand(sql, connection, transaction);

                command.Parameters.Add(
                    "@oldName", System.Data.SqlDbType.NVarChar, 200)
                    .Value = oldName;

                command.Parameters.Add(
                    "@newName", System.Data.SqlDbType.NVarChar, 200)
                    .Value = newName;

                command.Parameters.Add(
                    "@freelancerId", System.Data.SqlDbType.Int)
                    .Value = freelancerId;

                var result = Convert.ToInt32(
                    await command.ExecuteScalarAsync());

                if (result != 1)
                {
                    await transaction.RollbackAsync();

                    if (result == -1)
                        return Conflict("Service already assigned.");

                    if (result == -2)
                        return BadRequest(
                            "Please select an existing service from the administrator-managed catalogue.");

                    return NotFound("Service not found.");
                }

                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Service updated successfully."
                });
            }
            catch (SqlException)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "Unable to update service.");
            }
        }

        [HttpDelete("{freelancerId:int}/skills")]
        public async Task<IActionResult> RemoveSkill(
    int freelancerId,
    [FromBody] RemoveSkillRequest request)
        {
            if (!IsOwnProfile(freelancerId))
                return Forbid();

            var name = request?.Name?.Trim();

            if (string.IsNullOrWhiteSpace(name))
                return BadRequest("Skill name is required.");

            if (name.Length > 200)
                return BadRequest("Skill name is too long.");

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500,
                    "Database connection is not configured.");

            try
            {
                await using var connection =
                    new SqlConnection(connectionString);

                await SqlConnectionService.OpenWithRetryAsync(connection);

                const string sql = """
                    DELETE fs
                    FROM dbo.Freelancer_Skill fs
                    INNER JOIN dbo.AI_Skill s
                        ON fs.Skill_ID = s.Skill_ID
                    WHERE fs.Freelancer_ID = @freelancerId
                      AND s.Skill = @name;
                    """;

                await using var command =
                    new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@name", System.Data.SqlDbType.NVarChar, 200)
                    .Value = name;

                command.Parameters.Add(
                    "@freelancerId", System.Data.SqlDbType.Int)
                    .Value = freelancerId;

                var rowsAffected =
                    await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                    return NotFound("Skill not found.");

                return Ok(new
                {
                    message = "Skill removed successfully."
                });
            }
            catch (SqlException)
            {
                return StatusCode(500,
                    "Unable to remove skill.");
            }
        }

        public class RemoveSkillRequest
        {
            public string? Name { get; set; }
        }


        [HttpDelete("{freelancerId:int}/services")]
        public async Task<IActionResult> RemoveService(
    int freelancerId,
    [FromBody] AddServiceRequest request)
        {
            if (!IsOwnProfile(freelancerId))
                return Forbid();

            var serviceName = request?.Name?.Trim();

            if (string.IsNullOrWhiteSpace(serviceName))
                return BadRequest("Service name is required.");

            if (serviceName.Length > 200)
                return BadRequest("Service name is too long.");

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500,
                    "Database connection is not configured.");

            await using var connection =
                new SqlConnection(connectionString);

            await SqlConnectionService.OpenWithRetryAsync(connection);

            try
            {
                const string sql = """
                    DELETE fs
                    FROM dbo.Freelancer_Service fs
                    INNER JOIN dbo.AI_Service s
                        ON fs.Service_ID = s.Service_ID
                    WHERE fs.Freelancer_ID = @freelancerId
                      AND s.Service = @name;
                    """;

                await using var command =
                    new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@freelancerId", System.Data.SqlDbType.Int)
                    .Value = freelancerId;

                command.Parameters.Add(
                    "@name", System.Data.SqlDbType.NVarChar, 200)
                    .Value = serviceName;

                var rowsAffected =
                    await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                    return NotFound("Service not found.");

                return Ok(new
                {
                    message = "Service removed successfully."
                });
            }
            catch (SqlException)
            {
                return StatusCode(500,
                    "Unable to remove service.");
            }
        }


        public class EditServiceRequest
        {
            public string? OldName { get; set; }
            public string? NewName { get; set; }
        }


        public class AddSkillRequest

        {
            public string? Name { get; set; }
        }

        public class AddServiceRequest
        {
            public string? Name { get; set; }
        }

    }
}
