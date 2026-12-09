using FreelancingPlatform.Filters;
using FreelancingPlatform.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using FreelancingPlatform.Models;

namespace FreelancingPlatform.Controllers
{
    [ApiController]
    [Authorize(Roles = "Freelancer")]
    [AutoValidateAntiforgeryToken]
    [TypeFilter(typeof(SqlExceptionFilter))]
    [Route("api/freelancer-records")]
    public class FreelancersController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public FreelancersController(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        private bool IsOwnProfile(int id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(userId, out int loggedInUserId)
                && loggedInUserId == id;
        }
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Freelancer>> GetFreelancer(int id)
        {
            if (!IsOwnProfile(id))
                return Forbid();
            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database connection is not configured.");

            await using var connection = new SqlConnection(connectionString);
            await SqlConnectionService.OpenWithRetryAsync(connection);

            const string sql = """
                SELECT Freelancer_ID, Freelancer_Description, Git, Earnings
                FROM dbo.Freelancer
                WHERE Freelancer_ID = @id
                """;

            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return NotFound("Freelancer not found.");

            var freelancer = new Freelancer
            {
                FreelancerId = reader.GetInt32(0),
                FreelancerDescription = reader.IsDBNull(1) ? null : reader.GetString(1),
                Git = reader.IsDBNull(2) ? null : reader.GetString(2),
                Earnings = reader.IsDBNull(3) ? null : reader.GetDecimal(3)
            };

            return Ok(freelancer);
        }


        [HttpGet("{id:int}/profile")]
        public async Task<IActionResult> GetProfile(int id)
        {
            if (!IsOwnProfile(id))
                return Forbid();
            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500,
                    "Database connection is not configured.");

            await using var connection =
                new SqlConnection(connectionString);

            await SqlConnectionService.OpenWithRetryAsync(connection);

            const string sql = """
                SELECT u.Firstname,
                    u.Lastname,
                    u.Username,
                    u.Email,
                    u.Contact_Num,
                    f.Git,
                    f.Freelancer_Description,
                    (
                        SELECT AVG(CAST(r.Review_Rating AS decimal(5,2)))
                        FROM dbo.Review r
                        WHERE r.Receiver_ID = f.Freelancer_ID
                    ) AS AverageRating
                FROM dbo.[User] u
                INNER JOIN dbo.Freelancer f
                    ON u.User_ID = f.Freelancer_ID
                WHERE f.Freelancer_ID = @id;
                """;

            await using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@id", System.Data.SqlDbType.Int).Value = id;

            await using var reader =
                await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return NotFound("Freelancer profile not found.");

            return Ok(new
            {
                freelancerId = id,
                firstname = reader.GetString(0),
                lastname = reader.GetString(1),
                username = reader.GetString(2),
                email = reader.GetString(3),
                contactNumber = reader.IsDBNull(4)
                    ? null : reader.GetString(4),
                git = reader.IsDBNull(5)
                    ? null : reader.GetString(5),
                description = reader.IsDBNull(6)
                    ? null : reader.GetString(6),
                averageRating = reader.IsDBNull(7)
                    ? (decimal?)null
                    : Math.Round(reader.GetDecimal(7), 1)
            });
        }

        [HttpPut("{id:int}/profile")]
        public async Task<IActionResult> UpdateProfile(
            int id,
            [FromBody] UpdateProfileRequest request)
        {
            if (!IsOwnProfile(id))
                return Forbid();

            if (request == null)
                return BadRequest("Profile information is required.");

            var firstname = request.Firstname?.Trim();
            var lastname = request.Lastname?.Trim();
            var username = request.Username?.Trim();
            var email = request.Email?.Trim();
            var contactNumber = request.ContactNumber?.Trim();
            var git = request.Git?.Trim();
            var description = request.Description?.Trim();

            if (string.IsNullOrWhiteSpace(firstname) ||
                string.IsNullOrWhiteSpace(lastname) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email))
            {
                return BadRequest(
                    "First name, last name, username and email are required.");
            }

            if (firstname.Length > 50 ||
                lastname.Length > 50 ||
                username.Length > 50 ||
                email.Length > 100 ||
                (contactNumber?.Length ?? 0) > 20 ||
                (git?.Length ?? 0) > 255)
            {
                return BadRequest("One or more fields are too long.");
            }

            if (!new System.ComponentModel.DataAnnotations
                .EmailAddressAttribute().IsValid(email))
            {
                return BadRequest("Invalid email address.");
            }

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500,
                    "Database connection is not configured.");

            await using var connection =
                new SqlConnection(connectionString);

            await SqlConnectionService.OpenWithRetryAsync(connection);

            await using var transaction = (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {
                const string userSql = """
                    UPDATE dbo.[User]
                    SET Firstname = @firstname,
                        Lastname = @lastname,
                        Username = @username,
                        Email = @email,
                        Contact_Num = @contactNumber
                    WHERE User_ID = @id
                      AND EXISTS (
                          SELECT 1
                          FROM dbo.Freelancer
                          WHERE Freelancer_ID = @id
                      );
                    """;

                await using var userCommand =
                    new SqlCommand(userSql, connection, transaction);

                userCommand.Parameters.Add(
                    "@firstname", System.Data.SqlDbType.NVarChar, 50)
                    .Value = firstname;

                userCommand.Parameters.Add(
                    "@lastname", System.Data.SqlDbType.NVarChar, 50)
                    .Value = lastname;

                userCommand.Parameters.Add(
                    "@username", System.Data.SqlDbType.NVarChar, 50)
                    .Value = username;

                userCommand.Parameters.Add(
                    "@email", System.Data.SqlDbType.NVarChar, 100)
                    .Value = email;

                userCommand.Parameters.Add(
                    "@contactNumber", System.Data.SqlDbType.NVarChar, 20)
                    .Value = string.IsNullOrWhiteSpace(contactNumber)
                        ? DBNull.Value : (object)contactNumber;

                userCommand.Parameters.Add(
                    "@id", System.Data.SqlDbType.Int)
                    .Value = id;

                var userRows =
                    await userCommand.ExecuteNonQueryAsync();

                if (userRows == 0)
                {
                    await transaction.RollbackAsync();
                    return NotFound("Freelancer not found.");
                }

                const string freelancerSql = """
                    UPDATE dbo.Freelancer
                    SET Freelancer_Description = @description,
                        Git = @git
                    WHERE Freelancer_ID = @id;
                    """;

                await using var freelancerCommand =
                    new SqlCommand(
                        freelancerSql, connection, transaction);

                freelancerCommand.Parameters.Add(
                    "@description", System.Data.SqlDbType.NVarChar, -1)
                    .Value = string.IsNullOrWhiteSpace(description)
                        ? DBNull.Value : (object)description;

                freelancerCommand.Parameters.Add(
                    "@git", System.Data.SqlDbType.NVarChar, 255)
                    .Value = string.IsNullOrWhiteSpace(git)
                        ? DBNull.Value : (object)git;

                freelancerCommand.Parameters.Add(
                    "@id", System.Data.SqlDbType.Int)
                    .Value = id;

                var freelancerRows =
                    await freelancerCommand.ExecuteNonQueryAsync();

                if (freelancerRows == 0)
                {
                    await transaction.RollbackAsync();
                    return NotFound("Freelancer profile not found.");
                }

                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Profile updated successfully."
                });
            }
            catch (SqlException ex)
                when (ex.Number == 2601 || ex.Number == 2627)
            {
                await transaction.RollbackAsync();

                return Conflict(
                    "Username or email already exists.");
            }
            catch (SqlException)
            {
                await transaction.RollbackAsync();

                return StatusCode(500,
                    "Unable to update profile.");
            }
        }

        public class UpdateProfileRequest
        {
            public string? Firstname { get; set; }
            public string? Lastname { get; set; }
            public string? Username { get; set; }
            public string? Email { get; set; }
            public string? ContactNumber { get; set; }
            public string? Git { get; set; }
            public string? Description { get; set; }
        }


    }
}
