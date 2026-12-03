using Dapper;
using DiveMarketplace.Services;
using DiveMarketplace.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace DiveMarketplace.Tests.Integration;

[Collection("Marketplace database")]
public sealed class AuthenticationAndReservationRegressionTests(MarketplaceDatabaseFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task FiveFailedPasswordsLockTheAccountAndRejectTheCorrectPassword()
    {
        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<AppUserService>();
        var email = $"lockout-{Fixture.RunId}@example.test";
        var password = "Safe-Test-Password-123!";
        var registered = await users.RegisterAsync(new RegisterViewModel
        {
            FirstName = "Lockout",
            LastName = "Customer",
            Email = email,
            Password = password,
            ConfirmPassword = password
        });
        Assert.NotNull(registered);

        for (var attempt = 0; attempt < 5; attempt++)
            Assert.Null(await users.AuthenticateAsync(email, "Wrong-Test-Password-123!"));
        Assert.Null(await users.AuthenticateAsync(email, password));

        await using var connection = new SqlConnection(Fixture.ConnectionString);
        var state = await connection.QuerySingleAsync<(int FailedLoginCount, DateTime? LockoutEndUtc)>(
            "SELECT FailedLoginCount,LockoutEndUtc FROM dbo.AppUsers WHERE Email=@email", new { email });
        Assert.Equal(5, state.FailedLoginCount);
        Assert.True(state.LockoutEndUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task ReservationUsesAuthoritativePriceAndRejectsCapacityOverflow()
    {
        await using var connection = new SqlConnection(Fixture.ConnectionString);
        await connection.OpenAsync();
        var centerId = await connection.ExecuteScalarAsync<int>("""
            INSERT dbo.DiveCenters(Name,Country,City,IsActive) OUTPUT INSERTED.Id
            VALUES(@name,N'Türkiye',N'Kaş',1)
            """, new { name = $"Regression Center {Fixture.RunId}" });
        var categoryId = await connection.ExecuteScalarAsync<int>("SELECT TOP(1) Id FROM dbo.ActivityCategories ORDER BY Id");
        var customerId = await connection.ExecuteScalarAsync<int>("""
            INSERT dbo.AppUsers(FirstName,LastName,Email,PasswordHash,Role,IsActive) OUTPUT INSERTED.Id
            VALUES(N'Reservation',N'Customer',@email,N'test-only-hash',N'Customer',1)
            """, new { email = $"reservation-{Fixture.RunId}@example.test" });
        var activityId = await connection.ExecuteScalarAsync<int>("""
            INSERT dbo.Activities(DiveCenterId,ActivityCategoryId,Name,Price,CurrencyCode,MaxParticipants,IsActive)
            OUTPUT INSERTED.Id VALUES(@centerId,@categoryId,@name,125.50,'EUR',3,1)
            """, new { centerId, categoryId, name = $"Regression Activity {Fixture.RunId}" });

        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var reservations = scope.ServiceProvider.GetRequiredService<ReservationService>();
        var clock = scope.ServiceProvider.GetRequiredService<BusinessClock>();
        var input = new ReservationCreateViewModel
        {
            ActivityId = activityId,
            ReservationDate = clock.Today.AddDays(2).ToDateTime(TimeOnly.MinValue),
            Participants = 2,
            ContactEmail = "reservation@example.test",
            ContactPhone = "+90 555 000 0000",
            ContactByEmail = true
        };
        var reservationId = await reservations.CreateAsync(input, customerId);
        Assert.NotNull(reservationId);
        var snapshot = await connection.QuerySingleAsync<(decimal UnitPrice, decimal TotalPrice, string CurrencyCode)>(
            "SELECT UnitPrice,TotalPrice,CurrencyCode FROM dbo.Reservations WHERE Id=@reservationId", new { reservationId });
        Assert.Equal(125.50m, snapshot.UnitPrice);
        Assert.Equal(251.00m, snapshot.TotalPrice);
        Assert.Equal("EUR", snapshot.CurrencyCode);

        input.Participants = 4;
        Assert.Null(await reservations.CreateAsync(input, customerId));
    }

    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
}
