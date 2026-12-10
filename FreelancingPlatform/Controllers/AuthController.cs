
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using FreelancingPlatform.Models;
using FreelancingPlatform.Services;
using System.Data;

namespace FreelancingPlatform.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly PasswordService _passwordService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            PasswordService passwordService,
            IConfiguration configuration,
            ILogger<AuthController> logger)
        {
            _passwordService = passwordService;
            _configuration = configuration;
            _logger = logger;
        }

        // ==========================================
        // GET SKILLS AND SERVICES
        // ==========================================

        [HttpGet("catalogue")]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public async Task<IActionResult> GetCatalogue()
        {
            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database is not configured.");

            try
            {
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
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Catalogue retrieval failed.");

                return StatusCode(
                    503,
                    "Catalogue temporarily unavailable. Please try again."
                );
            }
        }

        // ==========================================
        // FREELANCER REGISTRATION
        // ==========================================

        [HttpPost("register")]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        [EnableRateLimiting("RegistrationPolicy")]
        public async Task<IActionResult> Register(
            [FromBody] RegisterRequest request)
        {
            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database is not configured.");

            try
            {
                await using var connection =
                    new SqlConnection(connectionString);

                await SqlConnectionService.OpenWithRetryAsync(connection);

                await using var transaction =
                    (SqlTransaction)await connection.BeginTransactionAsync();

                try
                {
                    var hashedPassword =
                        _passwordService.HashPassword(request.Password);

                    const string userSql = """
                        INSERT INTO dbo.[User]
                        (
                            Firstname,
                            Lastname,
                            Username,
                            Email,
                            Contact_Num,
                            [Password],
                            User_Type
                        )
                        OUTPUT INSERTED.User_ID
                        VALUES
                        (
                            @Firstname,
                            @Lastname,
                            @Username,
                            @Email,
                            @ContactNumber,
                            @Password,
                            'Freelancer'
                        );
                        """;

                    await using var userCommand =
                        new SqlCommand(userSql, connection, transaction);

                    userCommand.Parameters.Add(
                        "@Firstname", SqlDbType.NVarChar, 50
                    ).Value = request.Firstname.Trim();

                    userCommand.Parameters.Add(
                        "@Lastname", SqlDbType.NVarChar, 50
                    ).Value = request.Lastname.Trim();

                    userCommand.Parameters.Add(
                        "@Username", SqlDbType.NVarChar, 50
                    ).Value = request.Username.Trim();

                    userCommand.Parameters.Add(
                        "@Email", SqlDbType.NVarChar, 100
                    ).Value = request.Email.Trim();

                    userCommand.Parameters.Add(
                        "@ContactNumber", SqlDbType.NVarChar, 20
                    ).Value = (object?)request.ContactNumber ?? DBNull.Value;

                    userCommand.Parameters.Add(
                        "@Password", SqlDbType.NVarChar, 255
                    ).Value = hashedPassword;

                    var userId = Convert.ToInt32(
                        await userCommand.ExecuteScalarAsync()
                    );

                    const string freelancerSql = """
                        INSERT INTO dbo.Freelancer
                        (
                            Freelancer_ID,
                            Freelancer_Description,
                            Git
                        )
                        VALUES
                        (
                            @UserId,
                            @Description,
                            @Git
                        );
                        """;

                    await using var freelancerCommand =
                        new SqlCommand(
                            freelancerSql,
                            connection,
                            transaction
                        );

                    freelancerCommand.Parameters.Add(
                        "@UserId", SqlDbType.Int
                    ).Value = userId;

                    freelancerCommand.Parameters.Add(
                        "@Description", SqlDbType.NVarChar, -1
                    ).Value = (object?)request.Description ?? DBNull.Value;

                    freelancerCommand.Parameters.Add(
                        "@Git", SqlDbType.NVarChar, 255
                    ).Value = (object?)request.Git ?? DBNull.Value;

                    await freelancerCommand.ExecuteNonQueryAsync();

                    const string skillSql = """
                        INSERT INTO dbo.Freelancer_Skill
                        (
                            Freelancer_ID,
                            Skill_ID
                        )
                        SELECT @UserId, Skill_ID
                        FROM dbo.AI_Skill
                        WHERE Skill = @Skill;
                        """;

                    foreach (var skill in
                        (request.Skills ?? new List<string>())
                        .Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        await using var skillCommand =
                            new SqlCommand(
                                skillSql,
                                connection,
                                transaction
                            );

                        skillCommand.Parameters.Add(
                            "@UserId", SqlDbType.Int
                        ).Value = userId;

                        skillCommand.Parameters.Add(
                            "@Skill", SqlDbType.NVarChar, 255
                        ).Value = skill;

                        var rowsAffected =
                            await skillCommand.ExecuteNonQueryAsync();

                        if (rowsAffected != 1)
                        {
                            await transaction.RollbackAsync();

                            return BadRequest(
                                "Please select valid skills from the administrator-managed catalogue."
                            );
                        }
                    }

                    const string serviceSql = """
                        INSERT INTO dbo.Freelancer_Service
                        (
                            Freelancer_ID,
                            Service_ID
                        )
                        SELECT @UserId, Service_ID
                        FROM dbo.AI_Service
                        WHERE Service = @Service;
                        """;

                    foreach (var service in
                        (request.Services ?? new List<string>())
                        .Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        await using var serviceCommand =
                            new SqlCommand(
                                serviceSql,
                                connection,
                                transaction
                            );

                        serviceCommand.Parameters.Add(
                            "@UserId", SqlDbType.Int
                        ).Value = userId;

                        serviceCommand.Parameters.Add(
                            "@Service", SqlDbType.NVarChar, 255
                        ).Value = service;

                        var rowsAffected =
                            await serviceCommand.ExecuteNonQueryAsync();

                        if (rowsAffected != 1)
                        {
                            await transaction.RollbackAsync();

                            return BadRequest(
                                "Please select valid services from the administrator-managed catalogue."
                            );
                        }
                    }

                    await transaction.CommitAsync();

                    return StatusCode(201, new
                    {
                        Message = "Freelancer registered successfully.",
                        UserId = userId
                    });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (SqlException ex) when (
                ex.Number == 2601 || ex.Number == 2627)
            {
                return Conflict("Username or email already exists.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Freelancer registration failed."
                );

                return StatusCode(
                    500,
                    "Registration failed. Please try again."
                );
            }
        }

        // ==========================================
        // CLIENT REGISTRATION
        // ==========================================

        [HttpPost("register/client")]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        [EnableRateLimiting("RegistrationPolicy")]
        public async Task<IActionResult> RegisterClient(
            [FromBody] ClientRegisterRequest request)
        {
            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database is not configured.");

            try
            {
                await using var connection =
                    new SqlConnection(connectionString);

                await SqlConnectionService.OpenWithRetryAsync(connection);

                await using var transaction =
                    (SqlTransaction)await connection.BeginTransactionAsync();

                try
                {
                    var hashedPassword =
                        _passwordService.HashPassword(request.Password);

                    const string userSql = """
                        INSERT INTO dbo.[User]
                        (
                            Firstname,
                            Lastname,
                            Username,
                            Email,
                            Contact_Num,
                            [Password],
                            User_Type,
                            IsActive
                        )
                        OUTPUT INSERTED.User_ID
                        VALUES
                        (
                            @Firstname,
                            @Lastname,
                            @Username,
                            @Email,
                            @ContactNumber,
                            @Password,
                            'Client',
                            1
                        );
                        """;

                    await using var userCommand =
                        new SqlCommand(
                            userSql,
                            connection,
                            transaction
                        );

                    userCommand.Parameters.Add(
                        "@Firstname", SqlDbType.NVarChar, 50
                    ).Value = request.Firstname.Trim();

                    userCommand.Parameters.Add(
                        "@Lastname", SqlDbType.NVarChar, 50
                    ).Value = request.Lastname.Trim();

                    userCommand.Parameters.Add(
                        "@Username", SqlDbType.NVarChar, 50
                    ).Value = request.Username.Trim();

                    userCommand.Parameters.Add(
                        "@Email", SqlDbType.NVarChar, 100
                    ).Value = request.Email.Trim();

                    userCommand.Parameters.Add(
                        "@ContactNumber", SqlDbType.NVarChar, 20
                    ).Value =
                        (object?)request.ContactNumber ?? DBNull.Value;

                    userCommand.Parameters.Add(
                        "@Password", SqlDbType.NVarChar, 255
                    ).Value = hashedPassword;

                    var userId = Convert.ToInt32(
                        await userCommand.ExecuteScalarAsync()
                    );

                    const string clientSql = """
                        INSERT INTO dbo.Client
                        (
                            Client_ID,
                            Client_Description
                        )
                        VALUES
                        (
                            @ClientId,
                            @Description
                        );
                        """;

                    await using var clientCommand =
                        new SqlCommand(
                            clientSql,
                            connection,
                            transaction
                        );

                    clientCommand.Parameters.Add(
                        "@ClientId", SqlDbType.Int
                    ).Value = userId;

                    clientCommand.Parameters.Add(
                        "@Description", SqlDbType.NVarChar, -1
                    ).Value =
                        (object?)request.Description?.Trim()
                        ?? DBNull.Value;

                    await clientCommand.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();

                    return StatusCode(201, new
                    {
                        Success = true,
                        Message = "Client registered successfully.",
                        UserId = userId
                    });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (SqlException ex) when (
                ex.Number == 2601 || ex.Number == 2627)
            {
                return Conflict("Username or email already exists.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Client registration failed."
                );

                return StatusCode(
                    500,
                    "Client registration failed. Please try again."
                );
            }
        }
    }
}
