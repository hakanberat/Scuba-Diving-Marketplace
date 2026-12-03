using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DiveMarketplace.Tests.Integration;

[Collection("Marketplace database")]
public sealed partial class ApplicationSmokeTests(MarketplaceDatabaseFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task AnonymousPagesAndCustomerRegistrationWorkAgainstIsolatedDatabase()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);

        var registerPage = await client.GetAsync("/Account/Register");
        var html = await registerPage.Content.ReadAsStringAsync();
        var token = AntiforgeryToken().Match(html).Groups[1].Value;
        Assert.False(string.IsNullOrWhiteSpace(token));
        var response = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token),
            ["FirstName"] = "Synthetic",
            ["LastName"] = "Customer",
            ["Email"] = $"customer-{Fixture.RunId}@example.test",
            ["Password"] = "Safe-Test-Password-123!",
            ["ConfirmPassword"] = "Safe-Test-Password-123!"
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/RegistrationSuccess", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SecurityHeadersAntiforgeryAuthorizationAndLocalAssetsAreEnforced()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Contains("\"database\",\"status\":\"Healthy\"", await ready.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var home = await client.GetAsync("/");
        Assert.Equal("nosniff", home.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", home.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'self'", home.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
        var html = await home.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<script src=\"http", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<link rel=\"stylesheet\" href=\"http", html, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/lib/bootstrap/dist/css/bootstrap.min.css")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/js/site.js")).StatusCode);

        var admin = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, admin.StatusCode);
        Assert.NotNull(admin.Headers.Location);
        Assert.True(admin.Headers.Location.IsAbsoluteUri);
        Assert.Equal("/Account/Login", admin.Headers.Location.AbsolutePath);
        Assert.Equal("?ReturnUrl=%2FAdmin", admin.Headers.Location.Query);

        var missingToken = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["FirstName"] = "Missing",
            ["LastName"] = "Token",
            ["Email"] = $"missing-token-{Fixture.RunId}@example.test",
            ["Password"] = "Safe-Test-Password-123!",
            ["ConfirmPassword"] = "Safe-Test-Password-123!"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}
