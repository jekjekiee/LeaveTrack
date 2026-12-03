using LeaveManagement.Models;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace LeaveManagement.Services;

/// <summary>
/// Chooses the MySQL server version used by EF Core.
/// Defaults to auto-detection; set "Database:ServerVersion" (for example
/// "10.11.10-MariaDB") to skip detection. Detection removes the database name
/// from the connection string so the application can start against a fresh
/// MySQL server where the database has not been created yet.
/// </summary>
public static class DatabaseServerVersion
{
    public static ServerVersion Resolve(string connectionString, IConfiguration configuration)
    {
        var configured = configuration["Database:ServerVersion"];

        if (!string.IsNullOrWhiteSpace(configured) &&
            !configured.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return configured.Contains("MariaDB", StringComparison.OrdinalIgnoreCase)
                ? MariaDbServerVersion.Parse(configured)
                : MySqlServerVersion.Parse(configured);
        }

        var builder = new MySqlConnectionStringBuilder(connectionString) { Database = string.Empty };
        return ServerVersion.AutoDetect(builder.ConnectionString);
    }
}
