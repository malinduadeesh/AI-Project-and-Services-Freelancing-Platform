
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace SkillForgeAI.API.Controllers
{
    [ApiController]
    [Route("api/ai-services")]
    public class AIServicesController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public AIServicesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Display all AI services
        [HttpGet]
        public async Task<IActionResult> GetServices()
        {
            var services = new List<object>();

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"SELECT Service_ID, Service
                             FROM dbo.AI_Service
                             ORDER BY Service_ID";

            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                services.Add(new
                {
                    serviceId = reader.GetInt32(0),
                    service = reader.GetString(1)
                });
            }

            return Ok(services);
        }

        // POST: Add a new AI service
        [HttpPost]
        public async Task<IActionResult> AddService(
            [FromBody] AIServiceRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Service))
            {
                return BadRequest(new
                {
                    message = "Service name is required."
                });
            }

            string service = request.Service.Trim();

            if (service.Length > 100)
            {
                return BadRequest(new
                {
                    message = "Service name cannot exceed 100 characters."
                });
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"INSERT INTO dbo.AI_Service (Service)
                             OUTPUT INSERTED.Service_ID
                             VALUES (@Service)";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add(
                "@Service", System.Data.SqlDbType.NVarChar, 100
            ).Value = service;

            var serviceId = await command.ExecuteScalarAsync();

            return StatusCode(201, new
            {
                message = "AI service added successfully!",
                serviceId = serviceId,
                service = service
            });
        }

        // PUT: Edit an existing AI service
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateService(
            int id, [FromBody] AIServiceRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Service))
            {
                return BadRequest(new
                {
                    message = "Service name is required."
                });
            }

            string service = request.Service.Trim();

            if (service.Length > 100)
            {
                return BadRequest(new
                {
                    message = "Service name cannot exceed 100 characters."
                });
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"UPDATE dbo.AI_Service
                             SET Service = @Service
                             WHERE Service_ID = @ServiceId";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add(
                "@Service", System.Data.SqlDbType.NVarChar, 100
            ).Value = service;

            command.Parameters.Add(
                "@ServiceId", System.Data.SqlDbType.Int
            ).Value = id;

            int rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return NotFound(new
                {
                    message = "AI service not found."
                });
            }

            return Ok(new
            {
                message = "AI service updated successfully!",
                serviceId = id,
                service = service
            });
        }
            [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteService(int id)
        {
            var connectionString = HttpContext.RequestServices
                .GetRequiredService<IConfiguration>()
                .GetConnectionString("DefaultConnection");

            using var connection =
                new Microsoft.Data.SqlClient.SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"DELETE FROM dbo.AI_Service
                             WHERE Service_ID = @ServiceId";

            using var command =
                new Microsoft.Data.SqlClient.SqlCommand(query, connection);

            command.Parameters.Add(
                "@ServiceId", System.Data.SqlDbType.Int
            ).Value = id;

            try
            {
                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound(new
                    {
                        message = "AI service not found."
                    });
                }

                return Ok(new
                {
                    message = "AI service deleted successfully!",
                    serviceId = id
                });
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
                when (ex.Number == 547)
            {
                return Conflict(new
                {
                    message = "Cannot delete this service because it is in use."
                });
            }
        }}

    public class AIServiceRequest
    {
        public string Service { get; set; } = "";
    }
}

