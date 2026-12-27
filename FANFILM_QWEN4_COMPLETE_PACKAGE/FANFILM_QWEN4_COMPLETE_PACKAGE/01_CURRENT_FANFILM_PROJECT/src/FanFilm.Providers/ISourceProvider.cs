using FanFilm.Core.Models;

namespace FanFilm.Providers;

public sealed record SourceSearchRequest(
    string Title,
    MediaType MediaType,
    int? Year = null,
    int? Season = null,
    int? Episode = null,
    string? OriginalTitle = null,
    ExternalIds? ExternalIds = null);

public interface ISourceResolver
{
    Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default);
}

public interface IProviderHealthCheck
{
    Task<ProviderHealthReport> CheckHealthAsync(CancellationToken ct = default);
}

public interface ISourceProvider : ISourceResolver
{
    ProviderDescriptor Descriptor { get; }
    bool IsEnabled();
    Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default);
}
