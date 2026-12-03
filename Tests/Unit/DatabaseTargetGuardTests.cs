using DiveMarketplace.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace DiveMarketplace.Tests.Unit;

public sealed class DatabaseTargetGuardTests
{
    [Fact]
    public void ValidateRejectsOperationalDatabaseInTesting()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=DiveMarketplaceDb;Integrated Security=True;TrustServerCertificate=True",
            ["Testing:RunId"] = "abc123"
        });

        Assert.Throws<InvalidOperationException>(() =>
            DatabaseTargetGuard.Validate(configuration, new TestEnvironment("Testing")));
    }

    [Fact]
    public void ValidateAcceptsMatchingIsolatedDatabase()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=DiveMarketplaceTest_abc123;Integrated Security=True;TrustServerCertificate=True",
            ["Testing:RunId"] = "abc123"
        });

        DatabaseTargetGuard.Validate(configuration, new TestEnvironment("Testing"));
    }

    [Fact]
    public void ValidateRejectsUnsafeProductionSettings()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=sql;Database=Marketplace;Encrypt=True;TrustServerCertificate=True;Integrated Security=True",
            ["AllowedHosts"] = "*",
            ["DataProtection:KeysPath"] = "/app/keys"
        });

        Assert.Throws<InvalidOperationException>(() =>
            DatabaseTargetGuard.Validate(configuration, new TestEnvironment("Production")));
    }

    [Fact]
    public void ValidateAcceptsExplicitTlsValidatedProductionSettings()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=sql.example.internal;Database=DiveMarketplaceDb;User ID=app;Password=placeholder;Encrypt=True;TrustServerCertificate=False",
            ["AllowedHosts"] = "marketplace.example.test",
            ["DataProtection:KeysPath"] = "/app/keys"
        });

        DatabaseTargetGuard.Validate(configuration, new TestEnvironment("Production"));
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private sealed class TestEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "DiveMarketplace.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
