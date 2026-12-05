using FreelancingPlatformAPI.Services;
using Microsoft.Data.SqlClient;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<PasswordService>();

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("LocalFrontend", policy =>
    {
        policy.SetIsOriginAllowed(origin => origin == "null")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("LocalFrontend");
app.MapControllers();

app.MapGet("/", () => "Freelancing Platform API is running");

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.MapGet("/test-db", async (IConfiguration configuration) =>
{
    try
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection");

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        return Results.Ok("Azure SQL Database connected successfully!");
    }
    catch (Exception ex)
{
    app.Logger.LogError(ex, "Azure SQL connection failed");

    return Results.Problem(
        "Database connection failed. Check the server logs.",
        statusCode: 500
    );
    }
});
app.MapGet("/api/freelancers/{id:int}", async (
    int id,
    IConfiguration configuration) =>
{
    var connectionString =
        configuration.GetConnectionString("DefaultConnection");

    if (string.IsNullOrWhiteSpace(connectionString))
        return Results.Problem("Database connection is not configured.");

    try
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT
                u.User_ID,
                u.Firstname,
                u.Lastname,
                u.Username,
                u.Email,
                u.Contact_Num,
                f.Freelancer_Description,
                f.Git,
                f.Earnings
            FROM dbo.Freelancer AS f
            INNER JOIN dbo.[User] AS u
                ON f.Freelancer_ID = u.User_ID
            WHERE f.Freelancer_ID = @FreelancerId;
            """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@FreelancerId", System.Data.SqlDbType.Int).Value = id;

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return Results.NotFound("Freelancer not found.");

        return Results.Ok(new
        {
            UserId = reader.GetInt32(0),
            Firstname = reader.IsDBNull(1) ? null : reader.GetString(1),
            Lastname = reader.IsDBNull(2) ? null : reader.GetString(2),
            Username = reader.IsDBNull(3) ? null : reader.GetString(3),
            Email = reader.IsDBNull(4) ? null : reader.GetString(4),
            ContactNumber = reader.IsDBNull(5) ? null : reader.GetString(5),
            Description = reader.IsDBNull(6) ? null : reader.GetString(6),
            Git = reader.IsDBNull(7) ? null : reader.GetString(7),
            Earnings = reader.IsDBNull(8) ? (decimal?)null : reader.GetDecimal(8)
        });
    }
    catch (SqlException)
    {
        return Results.Problem("Unable to retrieve freelancer profile.");
    }
});
app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
