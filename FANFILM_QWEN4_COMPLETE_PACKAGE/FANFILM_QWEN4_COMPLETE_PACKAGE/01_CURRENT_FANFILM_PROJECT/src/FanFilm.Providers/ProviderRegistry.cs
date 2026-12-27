using FanFilm.Core.Models;

namespace FanFilm.Providers;

/// <summary>
/// Maintains both active authorized providers and the complete honest audit registry
/// of all legacy PL/EN scrapers discovered in plugin.video.fanfilm-2023.13.01.0.
/// </summary>
public sealed class ProviderRegistry
{
    private readonly List<ISourceProvider> _activeProviders;

    private static readonly IReadOnlyList<ProviderDescriptor> LegacyAuditCatalog =
    [
        // Polish legacy scrapers (resources/lib/sources/pl/)
        Legacy("pl-animezone", "AnimeZone", "pl", "legacy-pl", false, true, true, "resources/lib/sources/pl/animezone.py"),
        Legacy("pl-cdahd", "CDA-HD", "pl", "legacy-pl", true, false, true, "resources/lib/sources/pl/cdahd.py"),
        Legacy("pl-cdapl", "CDA.pl", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/cdapl.py"),
        Legacy("pl-cdapremium", "CDA Premium", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/cdapremium.py"),
        Legacy("pl-ekinotv", "Ekino-TV", "pl", "legacy-pl", true, true, false, "resources/lib/sources/pl/ekinotv.py"),
        Legacy("pl-filman", "Filman", "pl", "legacy-pl", true, true, false, "resources/lib/sources/pl/filman.py"),
        Legacy("pl-filmowo", "Filmowo", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/filmowo.py"),
        Legacy("pl-filser", "Filser", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/filser.py"),
        Legacy("pl-hdseans", "HDSeans", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/hdseans.py"),
        Legacy("pl-iitv", "iiTV", "pl", "legacy-pl", false, true, true, "resources/lib/sources/pl/iitv.py"),
        Legacy("pl-nopremium", "NoPremium", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/nopremium.py"),
        Legacy("pl-plex", "Plex Bridge", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/plex.py", ProviderMigrationStatus.BlockedByExternalDependency, "Superseded by direct Jellyfin library / Plex server access."),
        Legacy("pl-rapideo", "Rapideo", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/rapideo.py"),
        Legacy("pl-shinden", "Shinden", "pl", "legacy-pl", false, true, true, "resources/lib/sources/pl/shinden.py"),
        Legacy("pl-tb7", "TB7", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/tb7.py"),
        Legacy("pl-twojlimit", "TwojLimit", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/twojlimit.py"),
        Legacy("pl-vizjer", "Vizjer", "pl", "legacy-pl", true, false, true, "resources/lib/sources/pl/vizjer.py"),
        Legacy("pl-xt7", "XT7", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/xt7.py"),
        Legacy("pl-zaluknijcc", "Zaluknij.cc", "pl", "legacy-pl", true, true, true, "resources/lib/sources/pl/zaluknijcc.py"),

        // English legacy scrapers (resources/lib/sources/en/)
        Legacy("en-123movies", "123Movies", "en", "legacy-en", true, true, false, "resources/lib/sources/en/123movies.py"),
        Legacy("en-2embed", "2Embed", "en", "legacy-en", true, true, true, "resources/lib/sources/en/2embed.py"),
        Legacy("en-300mbfilms", "300MBFilms", "en", "legacy-en", true, true, true, "resources/lib/sources/en/300mbfilms.py"),
        Legacy("en-anymovies", "AnyMovies", "en", "legacy-en", true, false, true, "resources/lib/sources/en/anymovies.py"),
        Legacy("en-apimdb", "APIMDb", "en", "legacy-en", true, true, false, "resources/lib/sources/en/apimdb.py"),
        Legacy("en-bnwmovies", "BNWMovies", "en", "legacy-en", true, false, false, "resources/lib/sources/en/bnwmovies.py"),
        Legacy("en-cmovieshd", "CMoviesHD", "en", "legacy-en", true, true, false, "resources/lib/sources/en/cmovieshd.py"),
        Legacy("en-filepursuit", "FilePursuit", "en", "legacy-en", true, true, true, "resources/lib/sources/en/filepursuit.py"),
        Legacy("en-filmxy", "FilmXY", "en", "legacy-en", true, false, false, "resources/lib/sources/en/filmxy.py"),
        Legacy("en-fsapi", "FSAPI", "en", "legacy-en", true, true, true, "resources/lib/sources/en/fsapi.py"),
        Legacy("en-furk", "Furk", "en", "legacy-en", true, true, true, "resources/lib/sources/en/furk.py"),
        Legacy("en-gowatchseries", "GoWatchSeries", "en", "legacy-en", true, true, false, "resources/lib/sources/en/gowatchseries.py"),
        Legacy("en-hdmovie8", "HDMovie8", "en", "legacy-en", true, true, false, "resources/lib/sources/en/hdmovie8.py"),
        Legacy("en-imdbbox", "IMDbBox", "en", "legacy-en", true, false, false, "resources/lib/sources/en/imdbbox.py"),
        Legacy("en-iwaatch", "iWaatch", "en", "legacy-en", true, false, true, "resources/lib/sources/en/iwaatch.py"),
        Legacy("en-maxrls", "MaxRLS", "en", "legacy-en", true, true, true, "resources/lib/sources/en/maxrls.py"),
        Legacy("en-myflixer", "MyFlixer", "en", "legacy-en", true, true, true, "resources/lib/sources/en/myflixer.py"),
        Legacy("en-myvideolink", "MyVideoLink", "en", "legacy-en", true, true, false, "resources/lib/sources/en/myvideolink.py"),
        Legacy("en-ororo", "Ororo.tv", "en", "legacy-en", true, true, true, "resources/lib/sources/en/ororo.py"),
        Legacy("en-plockers", "Putlockers FM", "en", "legacy-en", true, true, true, "resources/lib/sources/en/plockers.py"),
        Legacy("en-projectfree", "ProjectFreeTV", "en", "legacy-en", false, true, false, "resources/lib/sources/en/projectfree.py"),
        Legacy("en-putlockersnet", "Putlockers Net", "en", "legacy-en", true, true, true, "resources/lib/sources/en/putlockersnet.py"),
        Legacy("en-rapidmoviez", "RapidMoviez", "en", "legacy-en", true, true, true, "resources/lib/sources/en/rapidmoviez.py"),
        Legacy("en-rlsbb", "RLSBB", "en", "legacy-en", true, true, false, "resources/lib/sources/en/rlsbb.py"),
        Legacy("en-scenerls", "SceneRLS", "en", "legacy-en", true, true, false, "resources/lib/sources/en/scenerls.py"),
        Legacy("en-streamlord", "StreamLord", "en", "legacy-en", true, true, true, "resources/lib/sources/en/streamlord.py"),
        Legacy("en-telepisodes", "Telepisodes", "en", "legacy-en", false, true, true, "resources/lib/sources/en/telepisodes.py"),
        Legacy("en-tunemovie", "TuneMovie", "en", "legacy-en", true, true, true, "resources/lib/sources/en/tunemovie.py"),
        Legacy("en-ultrahdindir", "UltraHDIndir", "en", "legacy-en", true, false, false, "resources/lib/sources/en/ultrahdindir.py"),
        Legacy("en-vidsrc", "VidSrc", "en", "legacy-en", true, true, true, "resources/lib/sources/en/vidsrc.py"),
        Legacy("en-watchseriess", "WatchSeriess", "en", "legacy-en", false, true, true, "resources/lib/sources/en/watchseriess.py"),
    ];

    public ProviderRegistry(IEnumerable<ISourceProvider> activeProviders)
    {
        _activeProviders = activeProviders.ToList();
    }

    public IReadOnlyList<ISourceProvider> GetActiveProviders() => _activeProviders;

    public ISourceProvider? GetActiveById(string providerId) =>
        _activeProviders.FirstOrDefault(p => string.Equals(p.Descriptor.Id, providerId, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<ProviderDescriptor> GetAllDescriptors(bool includeLegacy = true)
    {
        var list = _activeProviders.Select(p => p.Descriptor).ToList();
        if (includeLegacy)
        {
            list.AddRange(LegacyAuditCatalog);
        }

        return list;
    }

    private static ProviderDescriptor Legacy(
        string id,
        string name,
        string lang,
        string category,
        bool movies,
        bool series,
        bool auth,
        string origFile,
        ProviderMigrationStatus status = ProviderMigrationStatus.NotLegallyReusable,
        string notes = "Not migrated as an active scraper due to unauthorized scraping, paywall, or anti-bot restrictions.") =>
        new()
        {
            Id = id,
            Name = name,
            Language = lang,
            Category = category,
            EnabledByDefault = false,
            IsActiveImplementation = false,
            SupportsMovies = movies,
            SupportsSeries = series,
            RequiresAuth = auth,
            OriginalSourceFile = origFile,
            MigrationStatus = status,
            Notes = notes
        };
}
