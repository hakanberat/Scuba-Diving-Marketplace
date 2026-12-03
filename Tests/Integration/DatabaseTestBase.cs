using Dapper;
using Microsoft.Data.SqlClient;

namespace DiveMarketplace.Tests.Integration;

public abstract class DatabaseTestBase(MarketplaceDatabaseFixture fixture) : IAsyncLifetime
{
    protected MarketplaceDatabaseFixture Fixture { get; } = fixture;

    public async Task InitializeAsync()
    {
        await using var connection = new SqlConnection(Fixture.ConnectionString);
        await connection.ExecuteAsync("""
            DELETE FROM dbo.SecurityAuditEvents;
            DELETE FROM dbo.Notifications;
            DELETE FROM dbo.Photos;
            DELETE FROM dbo.Reservations;
            DELETE FROM dbo.Instructors;
            DELETE FROM dbo.Activities;
            DELETE FROM dbo.DiveCenterApplications;
            DELETE FROM dbo.DiveCenterUsers;
            DELETE FROM dbo.DiveCenters;
            DELETE FROM dbo.AppUsers;
            """);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}
