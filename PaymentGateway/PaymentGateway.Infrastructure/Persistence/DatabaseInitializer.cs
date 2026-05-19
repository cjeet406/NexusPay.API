using Dapper;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace PaymentGateway.Infrastructure.Persistence;

public class DatabaseInitializer
{
    private readonly string _connectionString;
    private readonly string _schemaScriptPath;

    public DatabaseInitializer(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new ArgumentNullException("Connection string not found");
        _schemaScriptPath = Path.Combine(AppContext.BaseDirectory, "Persistence", "Scripts", "Schema.sql");
    }

    public async Task InitializeAsync()
    {
        // For development/simplicity, we read the script from file.
        // In a real app, you might use embedded resources or a migration tool.

        string script;
        if (File.Exists(_schemaScriptPath))
        {
            script = await File.ReadAllTextAsync(_schemaScriptPath);
        }
        else
        {
            // Fallback for when running from a different directory (like in some tests or environments)
             var alternativePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "PaymentGateway.Infrastructure", "Persistence", "Scripts", "Schema.sql");
             if (File.Exists(alternativePath))
             {
                 script = await File.ReadAllTextAsync(alternativePath);
             }
             else
             {
                 // Hardcoded fallback or throw
                 throw new FileNotFoundException($"Schema script not found at {_schemaScriptPath} or {alternativePath}");
             }
        }

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.ExecuteAsync(script);
    }
}
