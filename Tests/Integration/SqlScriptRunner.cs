using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace DiveMarketplace.Tests.Integration;

internal static partial class SqlScriptRunner
{
    internal static async Task ExecuteFileAsync(string connectionString, string path, string databaseName)
    {
        var script = await File.ReadAllTextAsync(path);
        script = script.Replace("$(DatabaseName)", databaseName, StringComparison.Ordinal)
            .Replace(":on error exit", string.Empty, StringComparison.OrdinalIgnoreCase);
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var batch in GoBatch().Split(script).Where(batch => !string.IsNullOrWhiteSpace(batch)))
            await new SqlCommand(batch, connection) { CommandTimeout = 120 }.ExecuteNonQueryAsync();
    }

    [GeneratedRegex(@"^\s*GO\s*(?:--.*)?$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoBatch();
}
