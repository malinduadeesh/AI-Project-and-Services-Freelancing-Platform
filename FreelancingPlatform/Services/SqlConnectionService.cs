
using Microsoft.Data.SqlClient;

namespace FreelancingPlatform.Services
{
    public static class SqlConnectionService
    {
        public static async Task OpenWithRetryAsync(
            SqlConnection connection)
        {
            const int maxAttempts = 3;

            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    await connection.OpenAsync();
                    return;
                }
                catch (SqlException ex)
                    when (attempt < maxAttempts && ex.IsTransient)
                {
                    await connection.CloseAsync();

                    await Task.Delay(
                        TimeSpan.FromSeconds(attempt * 2));
                }
            }
        }
    }
}
