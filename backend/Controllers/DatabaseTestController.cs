using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace SkillForgeAI.API.Controllers;

[ApiController]
[Route("api/database-test")]
public class DatabaseTestController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public DatabaseTestController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> TestConnection()
    {
        try
        {
            string? connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            using SqlConnection connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync();

            return Ok(new
            {
                message = "Database connection successful!"
            });
        }
        catch (Exception)
        {
            return StatusCode(500, new
            {
                message = "Database connection failed."
            });
        }
    }
}