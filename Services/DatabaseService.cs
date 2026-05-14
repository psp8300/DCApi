using Microsoft.Data.SqlClient;

namespace DClutterAPI.Services;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("LocalDB")
            ?? throw new InvalidOperationException("LocalDB connection string is missing.");
    }

    public SqlConnection GetConnection() => new SqlConnection(_connectionString);
}
