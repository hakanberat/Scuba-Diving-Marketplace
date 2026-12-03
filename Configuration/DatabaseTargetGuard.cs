using Microsoft.Data.SqlClient;

namespace DiveMarketplace.Configuration;

public static class DatabaseTargetGuard
{
    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection must be configured for the active environment.");

        SqlConnectionStringBuilder builder;
        try
        {
            builder = new SqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection is invalid.", ex);
        }

        if (string.IsNullOrWhiteSpace(builder.DataSource) || string.IsNullOrWhiteSpace(builder.InitialCatalog))
            throw new InvalidOperationException("The database server and database name must be explicit.");

        if (environment.IsEnvironment("Testing"))
        {
            var runId = configuration["Testing:RunId"];
            if (string.IsNullOrWhiteSpace(runId) || !runId.All(char.IsAsciiLetterOrDigit))
                throw new InvalidOperationException("Testing:RunId must contain only letters and digits.");
            if (!string.Equals(builder.InitialCatalog, $"DiveMarketplaceTest_{runId}", StringComparison.Ordinal))
                throw new InvalidOperationException("Testing may connect only to the isolated database matching Testing:RunId.");
            if (string.Equals(builder.InitialCatalog, "DiveMarketplaceDb", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Testing must never connect to DiveMarketplaceDb.");
        }

        if (environment.IsProduction())
        {
            if (builder.TrustServerCertificate)
                throw new InvalidOperationException("Production must validate the SQL Server certificate.");
            var encrypt = Convert.ToString(builder["Encrypt"], System.Globalization.CultureInfo.InvariantCulture);
            if (string.Equals(encrypt, "False", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(encrypt, "Optional", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Production requires encrypted SQL Server transport.");

            var allowedHosts = configuration["AllowedHosts"];
            if (string.IsNullOrWhiteSpace(allowedHosts) || allowedHosts == "*")
                throw new InvalidOperationException("Production AllowedHosts must be explicitly configured.");
            if (string.IsNullOrWhiteSpace(configuration["DataProtection:KeysPath"]))
                throw new InvalidOperationException("Production DataProtection:KeysPath must be configured.");
        }
    }
}
