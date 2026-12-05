using Application.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class AppDatabaseService : IAppDatabaseService
{
    private readonly string _databasePath;
    private readonly IAppRuntimeService _runtime;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AppDatabaseService> _logger;

    public AppDatabaseService(
        IWebHostEnvironment environment,
        IAppRuntimeService runtime,
        IServiceScopeFactory scopeFactory,
        ILogger<AppDatabaseService> logger)
    {
        _databasePath = Path.Combine(
            environment.ContentRootPath,
            "AppData",
            "Application.db");

        _runtime = runtime;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<bool> TryUnlockAsync(string accessCode)
    {
        if (string.IsNullOrWhiteSpace(accessCode) || _runtime.IsLocked)
        {
            return false;
        }

        // Opening and querying the database verifies the key.
        try
        {
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = _databasePath,
                Password = accessCode
            }.ToString();

            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA cipher_version;";
            var cipherVersion = await command.ExecuteScalarAsync();

            if (cipherVersion == null ||
                string.IsNullOrWhiteSpace(cipherVersion.ToString()))
            {
                throw new InvalidOperationException(
                    "SQLCipher is not available.");
            }

            command.CommandText = "SELECT count(*) FROM sqlite_master;";
            await command.ExecuteScalarAsync();
        }
        catch (SqliteException)
        {
            return false;
        }

        _runtime.SetAccessCode(accessCode);

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await db.Database.OpenConnectionAsync();

            try
            {
                await db.Database.MigrateAsync();

                var initiation = scope.ServiceProvider
                    .GetRequiredService<IAppInitiationService>();

                if (!await initiation.InitiateAsync())
                {
                    throw new InvalidOperationException(
                        "Application initialization failed.");
                }
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }

            var runtimeCached = await _runtime.CacheAllAsync();

            if (!runtimeCached)
            {
                throw new InvalidOperationException(
                    "Application runtime cache failed.");
            }

            return true;
        }
        catch (Exception ex)
        {
            _runtime.ClearAccessCode();
            _logger.LogError(ex, "Database unlock or initialization failed.");
            throw;
        }
    }
}