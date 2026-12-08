
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace FreelancingPlatform.Filters
{
    public class SqlExceptionFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            if (context.Exception is SqlException ex)
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILogger<SqlExceptionFilter>>();

                logger.LogError(ex, "Database operation failed.");

                context.Result = new ObjectResult(new
                {
                    message = ex.IsTransient
                        ? "Database temporarily unavailable. Please try again."
                        : "Unable to complete the database operation."
                })
                {
                    StatusCode = ex.IsTransient ? 503 : 500
                };

                context.ExceptionHandled = true;
            }
        }
    }
}
