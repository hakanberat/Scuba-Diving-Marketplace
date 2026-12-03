using Microsoft.Data.SqlClient;

namespace DiveMarketplace.Tests.Integration;

public sealed class MarketplaceDatabaseFixture : IAsyncLifetime
{
    private const string AdminVariable = "DIVEMARKETPLACE_TEST_ADMIN_CONNECTION";
    public string RunId { get; } = Guid.NewGuid().ToString("N")[..12];
    public string DatabaseName => $"DiveMarketplaceTest_{RunId}";
    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var adminConnection = Environment.GetEnvironmentVariable(AdminVariable);
        if (string.IsNullOrWhiteSpace(adminConnection))
            throw new InvalidOperationException($"{AdminVariable} must target a local disposable SQL Server instance.");
        var adminBuilder = new SqlConnectionStringBuilder(adminConnection) { InitialCatalog = "master" };
        if (string.Equals(adminBuilder.DataSource, string.Empty, StringComparison.Ordinal))
            throw new InvalidOperationException("The test SQL Server must be explicit.");

        await using (var connection = new SqlConnection(adminBuilder.ConnectionString))
        {
            await connection.OpenAsync();
            await new SqlCommand($"CREATE DATABASE [{DatabaseName}]", connection).ExecuteNonQueryAsync();
        }

        var databaseBuilder = new SqlConnectionStringBuilder(adminBuilder.ConnectionString) { InitialCatalog = DatabaseName };
        ConnectionString = databaseBuilder.ConnectionString;
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionString);
        Environment.SetEnvironmentVariable("Testing__RunId", RunId);
        var databaseRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Database"));
        await SqlScriptRunner.ExecuteFileAsync(ConnectionString, Path.Combine(databaseRoot, "Migrations", "001_InitialSchema.sql"), DatabaseName);
        await SqlScriptRunner.ExecuteFileAsync(ConnectionString, Path.Combine(databaseRoot, "Migrations", "002_SecurityAuditAndIndexes.sql"), DatabaseName);
        await SqlScriptRunner.ExecuteFileAsync(ConnectionString, Path.Combine(databaseRoot, "ReferenceData", "ActivityCategories.sql"), DatabaseName);
        await SqlScriptRunner.ExecuteFileAsync(ConnectionString, Path.Combine(databaseRoot, "VerifyDatabase.sql"), DatabaseName);
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return;
            var builder = new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" };
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();
            await new SqlCommand($"ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{DatabaseName}]", connection)
                .ExecuteNonQueryAsync();
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", null);
            Environment.SetEnvironmentVariable("Testing__RunId", null);
        }
    }
}

[CollectionDefinition("Marketplace database", DisableParallelization = true)]
public sealed class MarketplaceDatabaseDefinition : ICollectionFixture<MarketplaceDatabaseFixture>;
