using System.Text.Json;
using System.Text.Json.Serialization;

namespace FanFilm.Providers;

public sealed class CanonicalInventoryEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("language")]
    public string Language { get; set; } = string.Empty;

    [JsonPropertyName("originalFiles")]
    public List<string> OriginalFiles { get; set; } = [];

    [JsonPropertyName("capabilities")]
    public List<string> Capabilities { get; set; } = [];

    [JsonPropertyName("domains")]
    public List<string> Domains { get; set; } = [];

    [JsonPropertyName("baseLink")]
    public string? BaseLink { get; set; }

    [JsonPropertyName("requiresAuthOrKey")]
    public bool RequiresAuthOrKey { get; set; }

    [JsonPropertyName("migrationStatus")]
    public string MigrationStatus { get; set; } = string.Empty;

    [JsonPropertyName("jellyfinTarget")]
    public string JellyfinTarget { get; set; } = string.Empty;

    [JsonPropertyName("tests")]
    public string Tests { get; set; } = string.Empty;

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;
}

public sealed record CanonicalCoverageSummary(
    int TotalUniqueEntries,
    Dictionary<string, int> StatusCounts,
    Dictionary<string, int> CategoryCounts);

/// <summary>
/// Loads the complete 420-entry canonical inventory generated directly from
/// all three original FanFilm source trees and embedded in FanFilm.Providers.dll.
/// </summary>
public static class CanonicalInventoryLoader
{
    private static readonly Lazy<IReadOnlyList<CanonicalInventoryEntry>> CachedEntries = new(LoadFromEmbeddedResource);

    public static IReadOnlyList<CanonicalInventoryEntry> GetAll() => CachedEntries.Value;

    public static CanonicalCoverageSummary GetCoverage()
    {
        var entries = GetAll();
        var statusCounts = entries
            .GroupBy(e => e.MigrationStatus)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());
        var categoryCounts = entries
            .GroupBy(e => e.Category)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());
        return new CanonicalCoverageSummary(entries.Count, statusCounts, categoryCounts);
    }

    private static IReadOnlyList<CanonicalInventoryEntry> LoadFromEmbeddedResource()
    {
        var asm = typeof(CanonicalInventoryLoader).Assembly;
        const string resourceName = "FanFilm.Providers.CanonicalInventoryData.json";
        using var stream = asm.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found.");
        return JsonSerializer.Deserialize<List<CanonicalInventoryEntry>>(stream) ?? [];
    }
}
