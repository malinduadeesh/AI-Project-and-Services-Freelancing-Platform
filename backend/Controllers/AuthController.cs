
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using FreelancingPlatformAPI.Models;
using FreelancingPlatformAPI.Services;
using System.Data;

namespace FreelancingPlatformAPI.Controllers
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

        [HttpPost("register")]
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

                await connection.OpenAsync();

                await using var transaction =
                    (SqlTransaction)await connection.BeginTransactionAsync();

                try
                {
                    var hashedPassword =
                        _passwordService.HashPassword(request.Password);

                    const string userSql = """
                        INSERT INTO dbo.[User]
                        (
                            Firstname, Lastname, Username,
                            Email, Contact_Num, [Password], User_Type
                        )
                        OUTPUT INSERTED.User_ID
                        VALUES
                        (
                            @Firstname, @Lastname, @Username,
                            @Email, @ContactNumber, @Password, 'Freelancer'
                        );
                        """;

                    await using var userCommand =
                        new SqlCommand(userSql, connection, transaction);

                    userCommand.Parameters.Add("@Firstname", SqlDbType.NVarChar, 50).Value = request.Firstname;
                    userCommand.Parameters.Add("@Lastname", SqlDbType.NVarChar, 50).Value = request.Lastname;
                    userCommand.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = request.Username;
                    userCommand.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = request.Email;
                    userCommand.Parameters.Add("@ContactNumber", SqlDbType.NVarChar, 20).Value =
                        (object?)request.ContactNumber ?? DBNull.Value;
                    userCommand.Parameters.Add("@Password", SqlDbType.NVarChar, 255).Value =
                        hashedPassword;

                    var userId =
                        Convert.ToInt32(await userCommand.ExecuteScalarAsync());

                    const string freelancerSql = """
                      INSERT INTO dbo.Freelancer
                      (Freelancer_ID, Freelancer_Description, Git)
                      VALUES (@UserId, @Description, @Git);
                      """;

                    await using var freelancerCommand =
                        new SqlCommand(freelancerSql, connection, transaction);

                    freelancerCommand.Parameters.Add("@UserId", SqlDbType.Int).Value =
                        userId;
                    freelancerCommand.Parameters.Add(
                      "@Description", SqlDbType.NVarChar, -1
                    ).Value = (object?)request.Description ?? DBNull.Value;

                    freelancerCommand.Parameters.Add(
                      "@Git", SqlDbType.NVarChar, 255
                    ).Value = (object?)request.Git ?? DBNull.Value;

                    await freelancerCommand.ExecuteNonQueryAsync();

                    const string skillSql = """
                      INSERT INTO dbo.Freelancer_Skill
                      (Freelancer_ID, Skill_ID)
                      SELECT @UserId, Skill_ID
                      FROM dbo.AI_Skill
                      WHERE Skill = @Skill;
                      """;

                    foreach (var skill in request.Skills ?? new List<string>())
                    {
                        await using var skillCommand =
                           new SqlCommand(skillSql, connection, transaction);

                        skillCommand.Parameters.Add("@UserId", SqlDbType.Int).Value =
                           userId;

                        skillCommand.Parameters.Add("@Skill", SqlDbType.NVarChar, 255).Value =
                           skill;

                        var rowsAffected = await skillCommand.ExecuteNonQueryAsync();

                        if (rowsAffected != 1)
                            throw new InvalidOperationException(
                              "Skill was not found or was duplicated: " + skill);
                    }
                    const string serviceSql = """
                      INSERT INTO dbo.Freelancer_Service
                      (Freelancer_ID, Service_ID)
                      SELECT @UserId, Service_ID
                      FROM dbo.AI_Service
                      WHERE Service = @Service;
                      """;

                    foreach (var service in request.Services ?? new List<string>())
                    {
                        await using var serviceCommand =
                            new SqlCommand(serviceSql, connection, transaction);

                        serviceCommand.Parameters.Add("@UserId", SqlDbType.Int).Value =
                            userId;

                        serviceCommand.Parameters.Add("@Service", SqlDbType.NVarChar, 255).Value =
                            service;

                        var rowsAffected = await serviceCommand.ExecuteNonQueryAsync();

                        if (rowsAffected != 1)
                            throw new InvalidOperationException(
                                "Service was not found or was duplicated: " + service);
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
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                return Conflict("Username or email already exists.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Freelancer registration failed.");

                return StatusCode(
                    500,
                    "Registration failed. Please try again."
                );
            }
        }
    }
}
