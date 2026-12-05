using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace FreelancingPlatform.Controllers
{
    public class AIServicesController : Controller
    {
        private readonly IConfiguration _configuration;

        public AIServicesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            return View();
        }

        // GET: Display all AI services
        [HttpGet("/api/ai-services")]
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
        [HttpPost("/api/ai-services")]
        public async Task<IActionResult> AddService(
            [FromBody] ServiceRequest? request)
        {
            string? service = request?.Service?.Trim();

            if (string.IsNullOrWhiteSpace(service) || service.Length > 100)
            {
                return BadRequest(new
                {
                    message = "Enter a valid service name (1-100 characters)."
                });
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"INSERT INTO dbo.AI_Service (Service)
                             VALUES (@Service)";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@Service", SqlDbType.NVarChar, 100)
                .Value = service;

            try
            {
                await command.ExecuteNonQueryAsync();

                return Ok(new
                {
                    message = "AI service added successfully."
                });
            }
            catch (SqlException)
            {
                return BadRequest(new
                {
                    message = "Unable to add AI service."
                });
            }
        }

        // PUT: Update an existing AI service
        [HttpPut("/api/ai-services/{id}")]
        public async Task<IActionResult> UpdateService(
            int id, [FromBody] ServiceRequest? request)
        {
            string? service = request?.Service?.Trim();

            if (string.IsNullOrWhiteSpace(service) || service.Length > 100)
            {
                return BadRequest(new
                {
                    message = "Enter a valid service name (1-100 characters)."
                });
            }

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"UPDATE dbo.AI_Service
                             SET Service = @Service
                             WHERE Service_ID = @Id";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@Service", SqlDbType.NVarChar, 100)
                .Value = service;

            command.Parameters.Add("@Id", SqlDbType.Int)
                .Value = id;

            try
            {
                int rows = await command.ExecuteNonQueryAsync();

                if (rows == 0)
                {
                    return NotFound(new
                    {
                        message = "AI service not found."
                    });
                }

                return Ok(new
                {
                    message = "AI service updated successfully."
                });
            }
            catch (SqlException)
            {
                return BadRequest(new
                {
                    message = "Unable to update AI service."
                });
            }
        }

        // DELETE: Remove an AI service
        [HttpDelete("/api/ai-services/{id}")]
        public async Task<IActionResult> DeleteService(int id)
        {
            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            using var connection = new SqlConnection(connectionString);

            await connection.OpenAsync();

            string query = @"DELETE FROM dbo.AI_Service
                             WHERE Service_ID = @Id";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@Id", SqlDbType.Int)
                .Value = id;

            try
            {
                int rows = await command.ExecuteNonQueryAsync();

                if (rows == 0)
                {
                    return NotFound(new
                    {
                        message = "AI service not found."
                    });
                }

                return Ok(new
                {
                    message = "AI service deleted successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return BadRequest(new
                {
                    message = "Cannot delete this service because it is being used by other records."
                });
            }
            catch (SqlException)
            {
                return BadRequest(new
                {
                    message = "Unable to delete AI service."
                });
            }
        }

        public class ServiceRequest
        {
            public string? Service { get; set; }
        }
    }
}