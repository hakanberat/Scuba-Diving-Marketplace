using System.Net;
using System.Text.RegularExpressions;
using Dapper;
using DiveMarketplace.Models;
using DiveMarketplace.Services;
using DiveMarketplace.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace DiveMarketplace.Tests.Integration;

[Collection("Marketplace database")]
public sealed partial class AuthorizationAndBusinessRuleRegressionTests(MarketplaceDatabaseFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task CrossTenantResourcesAndPhotoMutationsRequireOwnership()
    {
        var scenario = await SeedScenarioAsync();
        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var access = scope.ServiceProvider.GetRequiredService<CenterAccessService>();
        var activities = scope.ServiceProvider.GetRequiredService<ActivityService>();
        var photos = scope.ServiceProvider.GetRequiredService<PhotoService>();

        Assert.True(await access.CanManageAsync(scenario.CenterA, scenario.OwnerA, false));
        Assert.False(await access.CanManageAsync(scenario.CenterA, scenario.OwnerB, false));
        Assert.True(await access.CanManageAsync(scenario.CenterA, scenario.Admin, true));
        Assert.Null(await activities.GetEditAsync(scenario.ActivityA, scenario.OwnerB, false));
        Assert.False(await activities.SetActiveAsync(scenario.ActivityA, false, scenario.OwnerB, false));

        var input = new PhotoInputViewModel { Target = PhotoTarget.Center, ResourceId = scenario.CenterA };
        PhotoContent[] upload = [new() { ImageData = [137, 80, 78, 71], ContentType = "image/png" }];
        Assert.False(await photos.AddManyAsync(input, upload, scenario.OwnerB, false));
        Assert.True(await photos.AddManyAsync(input, upload, scenario.OwnerA, false));

        await using var connection = new SqlConnection(Fixture.ConnectionString);
        var photoId = await connection.ExecuteScalarAsync<int>("SELECT TOP(1) Id FROM dbo.Photos WHERE DiveCenterId=@centerId", new { centerId = scenario.CenterA });
        Assert.False(await photos.DeleteAsync(PhotoTarget.Center, scenario.CenterA, photoId, scenario.OwnerB, false));
        Assert.True(await photos.DeleteAsync(PhotoTarget.Center, scenario.CenterA, photoId, scenario.OwnerA, false));
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Photos WHERE Id=@photoId", new { photoId }));
    }

    [Fact]
    public async Task ReservationsNotificationsTransitionsAndCancellationStayTenantScoped()
    {
        var scenario = await SeedScenarioAsync();
        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var reservations = scope.ServiceProvider.GetRequiredService<ReservationService>();
        var notifications = scope.ServiceProvider.GetRequiredService<NotificationService>();
        var clock = scope.ServiceProvider.GetRequiredService<BusinessClock>();
        var reservationId = await reservations.CreateAsync(ReservationInput(scenario.ActivityA, clock, 2), scenario.CustomerA);
        Assert.NotNull(reservationId);

        Assert.NotNull(await reservations.GetAsync(reservationId.Value, scenario.CustomerA, false, false));
        Assert.Null(await reservations.GetAsync(reservationId.Value, scenario.CustomerB, false, false));
        Assert.NotNull(await reservations.GetAsync(reservationId.Value, scenario.OwnerA, false, true));
        Assert.Null(await reservations.GetAsync(reservationId.Value, scenario.OwnerB, false, true));
        Assert.Single(await notifications.GetAsync(scenario.OwnerA));
        Assert.Empty(await notifications.GetAsync(scenario.OwnerB));

        Assert.False(await reservations.ChangeStatusAsync(reservationId.Value, "Confirmed", "foreign", scenario.OwnerB, false, true));
        Assert.True(await reservations.ChangeStatusAsync(reservationId.Value, "Confirmed", "center-confirmed", scenario.OwnerA, false, true));
        Assert.Single(await notifications.GetAsync(scenario.CustomerA));
        Assert.Empty(await notifications.GetAsync(scenario.CustomerB));
        Assert.False(await reservations.ChangeStatusAsync(reservationId.Value, "Rejected", null, scenario.OwnerA, false, true));
        Assert.False(await reservations.ChangeStatusAsync(reservationId.Value, "Cancelled", null, scenario.CustomerB, false, false));
        Assert.True(await reservations.ChangeStatusAsync(reservationId.Value, "Cancelled", "customer-note-must-not-replace", scenario.CustomerA, false, false));

        await using var connection = new SqlConnection(Fixture.ConnectionString);
        var state = await connection.QuerySingleAsync<(string Status, string DiveCenterNotes, DateTime? CancelledAt)>(
            "SELECT Status,DiveCenterNotes,CancelledAt FROM dbo.Reservations WHERE Id=@reservationId", new { reservationId });
        Assert.Equal("Cancelled", state.Status);
        Assert.Equal("center-confirmed", state.DiveCenterNotes);
        Assert.NotNull(state.CancelledAt);
    }

    [Fact]
    public async Task ConcurrentReservationRequestsCannotBypassPerReservationCapacity()
    {
        var scenario = await SeedScenarioAsync();
        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var reservations = scope.ServiceProvider.GetRequiredService<ReservationService>();
        var clock = scope.ServiceProvider.GetRequiredService<BusinessClock>();
        var requests = Enumerable.Range(0, 12)
            .Select(index => reservations.CreateAsync(ReservationInput(scenario.ActivityA, clock, index == 0 ? 3 : 4), scenario.CustomerA))
            .ToArray();
        var results = await Task.WhenAll(requests);

        Assert.Single(results, id => id.HasValue);
        Assert.Equal(11, results.Count(id => !id.HasValue));
        await using var connection = new SqlConnection(Fixture.ConnectionString);
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Reservations"));
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Reservations WHERE Participants>3"));
    }

    [Fact]
    public async Task RevenueIsTenantScopedAndNeverCombinesCurrenciesOrRejectedAmounts()
    {
        var scenario = await SeedScenarioAsync();
        await using var connection = new SqlConnection(Fixture.ConnectionString);
        var usdActivity = await InsertActivityAsync(connection, scenario.CenterA, "USD Activity", 70m, "USD", 5);
        var foreignActivity = await InsertActivityAsync(connection, scenario.CenterB, "Foreign Activity", 444.44m, "EUR", 5);
        await InsertReservationAsync(connection, "REV-EUR-C", scenario.ActivityA, scenario.CenterA, scenario.CustomerA, 100m, "EUR", "Confirmed");
        await InsertReservationAsync(connection, "REV-EUR-P", scenario.ActivityA, scenario.CenterA, scenario.CustomerA, 40m, "EUR", "Pending");
        await InsertReservationAsync(connection, "REV-USD-C", usdActivity, scenario.CenterA, scenario.CustomerA, 70m, "USD", "Confirmed");
        await InsertReservationAsync(connection, "REV-EUR-X", scenario.ActivityA, scenario.CenterA, scenario.CustomerA, 999m, "EUR", "Cancelled");
        await InsertReservationAsync(connection, "REV-OTHER", foreignActivity, scenario.CenterB, scenario.CustomerB, 444.44m, "EUR", "Confirmed");

        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var reservations = scope.ServiceProvider.GetRequiredService<ReservationService>();
        var ownerRows = await reservations.GetRevenueAsync(scenario.OwnerA, false);
        Assert.Equal(2, ownerRows.Count);
        var eur = Assert.Single(ownerRows, row => row.CurrencyCode == "EUR");
        var usd = Assert.Single(ownerRows, row => row.CurrencyCode == "USD");
        Assert.Equal(scenario.CenterA, eur.DiveCenterId);
        Assert.Equal(100m, eur.ConfirmedAmount);
        Assert.Equal(40m, eur.PendingAmount);
        Assert.Equal(70m, usd.ConfirmedAmount);
        Assert.Equal(0m, usd.PendingAmount);
        Assert.DoesNotContain(ownerRows, row => row.DiveCenterId == scenario.CenterB || row.ConfirmedAmount is 999m or 444.44m);

        var adminRows = await reservations.GetRevenueAsync(scenario.Admin, true);
        Assert.Contains(adminRows, row => row.DiveCenterId == scenario.CenterB && row.ConfirmedAmount == 444.44m);
    }

    [Fact]
    public async Task CustomerCannotUseAdminAreaAndDeactivationInvalidatesExistingCookie()
    {
        await using var factory = CreateFactory();
        using var customerClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var customerEmail = $"http-customer-{Fixture.RunId}@example.test";
        await RegisterAsync(customerClient, customerEmail, "Safe-Test-Password-123!");

        var adminDenied = await customerClient.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, adminDenied.StatusCode);
        Assert.NotNull(adminDenied.Headers.Location);
        Assert.Equal("/Account/AccessDenied", adminDenied.Headers.Location.AbsolutePath);

        await using (var connection = new SqlConnection(Fixture.ConnectionString))
            await connection.ExecuteAsync("UPDATE dbo.AppUsers SET IsActive=0 WHERE Email=@customerEmail", new { customerEmail });
        var afterDeactivation = await customerClient.GetAsync("/Account/Profile");
        Assert.Equal(HttpStatusCode.Redirect, afterDeactivation.StatusCode);
        Assert.NotNull(afterDeactivation.Headers.Location);
        Assert.Equal("/Account/Login", afterDeactivation.Headers.Location.AbsolutePath);

        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<AppUserService>();
        var adminEmail = $"http-admin-{Fixture.RunId}@example.test";
        var password = "Safe-Test-Password-456!";
        var admin = await users.RegisterAsync(new RegisterViewModel { FirstName = "HTTP", LastName = "Admin", Email = adminEmail, Password = password, ConfirmPassword = password });
        Assert.NotNull(admin);
        await using (var connection = new SqlConnection(Fixture.ConnectionString))
            await connection.ExecuteAsync("UPDATE dbo.AppUsers SET Role=N'Admin' WHERE Id=@id", new { admin.Id });

        using var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        await LoginAsync(adminClient, adminEmail, password);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/Admin")).StatusCode);
    }

    [Fact]
    public async Task AuthenticationEndpointReturns429AfterConfiguredLimit()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var loginPage = await client.GetAsync("/Account/Login");
        var token = AntiforgeryToken().Match(await loginPage.Content.ReadAsStringAsync()).Groups[1].Value;
        Assert.False(string.IsNullOrWhiteSpace(token));

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var response = await client.PostAsync("/Account/Login", Form(token, new()
            {
                ["Email"] = $"rate-limit-{Fixture.RunId}@example.test",
                ["Password"] = "Wrong-Test-Password-123!"
            }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var limited = await client.PostAsync("/Account/Login", Form(token, new()
        {
            ["Email"] = $"rate-limit-{Fixture.RunId}@example.test",
            ["Password"] = "Wrong-Test-Password-123!"
        }));
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Contains("Too many requests", await limited.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    private async Task<Scenario> SeedScenarioAsync()
    {
        await using var connection = new SqlConnection(Fixture.ConnectionString);
        await connection.OpenAsync();
        var ownerA = await InsertUserAsync(connection, "owner-a", "DiveCenter");
        var ownerB = await InsertUserAsync(connection, "owner-b", "DiveCenter");
        var customerA = await InsertUserAsync(connection, "customer-a", "Customer");
        var customerB = await InsertUserAsync(connection, "customer-b", "Customer");
        var admin = await InsertUserAsync(connection, "admin", "Admin");
        var centerA = await connection.ExecuteScalarAsync<int>("INSERT dbo.DiveCenters(Name,IsActive) OUTPUT INSERTED.Id VALUES(N'Center A',1)");
        var centerB = await connection.ExecuteScalarAsync<int>("INSERT dbo.DiveCenters(Name,IsActive) OUTPUT INSERTED.Id VALUES(N'Center B',1)");
        await connection.ExecuteAsync("INSERT dbo.DiveCenterUsers(DiveCenterId,AppUserId,IsOwner) VALUES(@centerA,@ownerA,1),(@centerB,@ownerB,1)", new { centerA, ownerA, centerB, ownerB });
        var activityA = await InsertActivityAsync(connection, centerA, "Center A Activity", 100m, "EUR", 3);
        var activityB = await InsertActivityAsync(connection, centerB, "Center B Activity", 200m, "EUR", 3);
        return new(ownerA, ownerB, customerA, customerB, admin, centerA, centerB, activityA, activityB);
    }

    private async Task<int> InsertUserAsync(SqlConnection connection, string name, string role) =>
        await connection.ExecuteScalarAsync<int>("""
            INSERT dbo.AppUsers(FirstName,LastName,Email,PasswordHash,Role,IsActive)
            OUTPUT INSERTED.Id VALUES(@name,N'Test',@email,N'test-only-hash',@role,1)
            """, new { name, email = $"{name}-{Fixture.RunId}@example.test", role });

    private static async Task<int> InsertActivityAsync(SqlConnection connection, int centerId, string name, decimal price, string currency, int maximum) =>
        await connection.ExecuteScalarAsync<int>("""
            INSERT dbo.Activities(DiveCenterId,ActivityCategoryId,Name,Price,CurrencyCode,MaxParticipants,IsActive)
            OUTPUT INSERTED.Id
            SELECT @centerId,MIN(Id),@name,@price,@currency,@maximum,1 FROM dbo.ActivityCategories
            """, new { centerId, name, price, currency, maximum });

    private static Task<int> InsertReservationAsync(SqlConnection connection, string number, int activityId, int centerId, int customerId, decimal amount, string currency, string status) =>
        connection.ExecuteAsync("""
            INSERT dbo.Reservations(ReservationNumber,ActivityId,DiveCenterId,CustomerUserId,ReservationDate,Participants,UnitPrice,CurrencyCode,TotalPrice,Status,ContactByEmail)
            VALUES(@number,@activityId,@centerId,@customerId,DATEADD(day,2,CONVERT(date,SYSUTCDATETIME())),1,@amount,@currency,@amount,@status,1)
            """, new { number, activityId, centerId, customerId, amount, currency, status });

    private static ReservationCreateViewModel ReservationInput(int activityId, BusinessClock clock, int participants) => new()
    {
        ActivityId = activityId,
        ReservationDate = clock.Today.AddDays(2).ToDateTime(TimeOnly.MinValue),
        Participants = participants,
        ContactEmail = "reservation@example.test",
        ContactPhone = "+90 555 000 0000",
        ContactByEmail = true
    };

    private static async Task RegisterAsync(HttpClient client, string email, string password)
    {
        var page = await client.GetAsync("/Account/Register");
        var token = AntiforgeryToken().Match(await page.Content.ReadAsStringAsync()).Groups[1].Value;
        var response = await client.PostAsync("/Account/Register", Form(token, new()
        {
            ["FirstName"] = "HTTP", ["LastName"] = "Customer", ["Email"] = email,
            ["Password"] = password, ["ConfirmPassword"] = password
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task LoginAsync(HttpClient client, string email, string password)
    {
        var page = await client.GetAsync("/Account/Login");
        var token = AntiforgeryToken().Match(await page.Content.ReadAsStringAsync()).Groups[1].Value;
        var response = await client.PostAsync("/Account/Login", Form(token, new() { ["Email"] = email, ["Password"] = password }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static FormUrlEncodedContent Form(string token, Dictionary<string, string> values)
    {
        values["__RequestVerificationToken"] = WebUtility.HtmlDecode(token);
        return new(values);
    }

    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();

    private sealed record Scenario(int OwnerA, int OwnerB, int CustomerA, int CustomerB, int Admin, int CenterA, int CenterB, int ActivityA, int ActivityB);
}
