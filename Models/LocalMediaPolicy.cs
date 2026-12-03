namespace DiveMarketplace.Models;

public static class LocalMediaPolicy
{
    public static string? GetSafePath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value[0] != '/' ||
            value.StartsWith("//", StringComparison.Ordinal) || value.Contains('\\'))
            return null;
        return Uri.TryCreate(value, UriKind.Relative, out _) ? value : null;
    }
}
