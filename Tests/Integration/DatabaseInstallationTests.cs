using Dapper;
using Microsoft.Data.SqlClient;

namespace DiveMarketplace.Tests.Integration;

[Collection("Marketplace database")]
public sealed class DatabaseInstallationTests(MarketplaceDatabaseFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task InstallationContainsOnlySchemaHistoryAndApprovedReferenceData()
    {
        await using var connection = new SqlConnection(Fixture.ConnectionString);
        var migrations = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.SchemaMigrations");
        var categories = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.ActivityCategories");
        var operationalRecords = await connection.ExecuteScalarAsync<int>("""
            SELECT (SELECT COUNT(*) FROM dbo.AppUsers)
                 + (SELECT COUNT(*) FROM dbo.DiveCenters)
                 + (SELECT COUNT(*) FROM dbo.DiveCenterUsers)
                 + (SELECT COUNT(*) FROM dbo.Instructors)
                 + (SELECT COUNT(*) FROM dbo.Activities)
                 + (SELECT COUNT(*) FROM dbo.Reservations)
                 + (SELECT COUNT(*) FROM dbo.DiveCenterApplications)
                 + (SELECT COUNT(*) FROM dbo.Notifications)
                 + (SELECT COUNT(*) FROM dbo.Photos)
                 + (SELECT COUNT(*) FROM dbo.SecurityAuditEvents)
            """);
        Assert.Equal(2, migrations);
        Assert.Equal(14, categories);
        Assert.Equal(0, operationalRecords);
    }

    [Fact]
    public async Task InstallationContainsReleaseCriticalConstraintsAndIndexes()
    {
        await using var connection = new SqlConnection(Fixture.ConnectionString);
        var constraints = await connection.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM sys.objects
            WHERE name IN ('CK_AppUsers_Role','CK_Reservations_TotalPrice','CK_Reservations_ContactMethod','CK_Photos_OneParent')
              AND type IN ('C','UQ')
            """);
        var indexes = await connection.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM sys.indexes
            WHERE name IN ('IX_Activities_PublicSearch','IX_Reservations_Customer','IX_Reservations_Center','UX_Photos_CenterCover','UX_Photos_ActivityCover')
            """);
        Assert.Equal(4, constraints);
        Assert.Equal(5, indexes);
    }

    [Fact]
    public async Task MigrationAndReferenceScriptsAreIdempotent()
    {
        var databaseRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Database"));
        await SqlScriptRunner.ExecuteFileAsync(Fixture.ConnectionString, Path.Combine(databaseRoot, "Migrations", "001_InitialSchema.sql"), Fixture.DatabaseName);
        await SqlScriptRunner.ExecuteFileAsync(Fixture.ConnectionString, Path.Combine(databaseRoot, "Migrations", "002_SecurityAuditAndIndexes.sql"), Fixture.DatabaseName);
        await SqlScriptRunner.ExecuteFileAsync(Fixture.ConnectionString, Path.Combine(databaseRoot, "ReferenceData", "ActivityCategories.sql"), Fixture.DatabaseName);

        await using var connection = new SqlConnection(Fixture.ConnectionString);
        Assert.Equal(2, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.SchemaMigrations"));
        Assert.Equal(14, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.ActivityCategories"));
    }
}
