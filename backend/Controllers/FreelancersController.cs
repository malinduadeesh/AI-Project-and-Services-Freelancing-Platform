
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using FreelancingPlatformAPI.Models;

namespace FreelancingPlatformAPI.Controllers
{
    [ApiController]
    [Route("api/freelancer-records")]
    public class FreelancersController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public FreelancersController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Freelancer>> GetFreelancer(int id)
        {
            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(500, "Database connection is not configured.");

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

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
                Freelancer_ID = reader.GetInt32(0),
                Freelancer_Description = reader.IsDBNull(1) ? null : reader.GetString(1),
                Git = reader.IsDBNull(2) ? null : reader.GetString(2),
                Earnings = reader.IsDBNull(3) ? null : reader.GetDecimal(3)
            };

            return Ok(freelancer);
        }
    }
}
