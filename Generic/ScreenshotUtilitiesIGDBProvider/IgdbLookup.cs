using KNARZhelper;
using KNARZhelper.MetadataCommon;
using KNARZhelper.ScreenshotsCommon.Models;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ScreenshotUtilitiesIGDBProvider
{
    /// <summary>
    /// Finds a game on IGDB: by saved id, by IGDB link or by a strict name, platform and year match.
    /// </summary>
    internal static class IgdbLookup
    {
        private const string FullSize = "1080p";
        private const string IdFields = "fields id,screenshots.image_id;";
        private const long MaxUnixSeconds = 253402300799;
        private const string ManualSearchFields = "fields id,name,first_release_date,platforms.name,platforms.abbreviation; where version_parent = null; limit 50;";
        private const string ThumbnailSize = "logo_med";
        private const string SearchFields = "fields id,name,first_release_date,alternative_names.name,platforms.slug,platforms.name,platforms.abbreviation,release_dates.y,release_dates.platform,screenshots.image_id; where version_parent = null; limit 50;";

        private static readonly Regex IgdbLinkRegex = new Regex(@"^https?://(www\.)?igdb\.com/games/(?<slug>[a-z0-9-]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex InWordPunctuationRegex = new Regex("['’ʼ.]", RegexOptions.Compiled);

        internal static string Describe(IgdbGame game)
        {
            var platforms = string.Join(", ", (game.Platforms ?? [])
                .Select(p => string.IsNullOrEmpty(p?.Abbreviation) ? p?.Name : p.Abbreviation)
                .Where(s => !string.IsNullOrEmpty(s)));

            return string.Join(" · ", new[] { ReleaseYear(game)?.ToString(CultureInfo.InvariantCulture), platforms, $"ID {game.Id}" }
                .Where(s => !string.IsNullOrEmpty(s)));
        }

        internal static string EscapeApicalypse(string value) => value
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Replace('\t', ' ');

        internal static async Task<IgdbGame> FindGameAsync(IgdbClient client, Game game, IReadOnlyCollection<Platform> platforms, string savedId, CancellationToken cancellationToken)
        {
            if (long.TryParse(savedId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0)
            {
                var byId = await client.QueryGamesAsync($"{IdFields} where id = {id};", cancellationToken);

                // An id IGDB no longer knows still counts as found, so the saved group is kept.
                return byId.FirstOrDefault() ?? new IgdbGame { Id = id };
            }

            var slug = TryGetSlug(game);

            if (slug != null)
            {
                var bySlug = (await client.QueryGamesAsync($"{IdFields} where slug = \"{EscapeApicalypse(slug)}\";", cancellationToken)).FirstOrDefault();

                if (bySlug != null)
                {
                    return bySlug;
                }
            }

            if (Normalize(game.Name) == null)
            {
                return null;
            }

            var candidates = await client.QueryGamesAsync($"search \"{EscapeApicalypse(game.Name)}\"; {SearchFields}", cancellationToken);

            return FindStrictMatch(game.Name, platforms, game.ReleaseDate?.Year, candidates);
        }

        internal static IgdbGame FindStrictMatch(string name, IReadOnlyCollection<Platform> platforms, int? year, IEnumerable<IgdbGame> candidates)
        {
            var accepted = candidates
                .Where(c => IsMatch(name, platforms, year, c))
                .GroupBy(c => c.Id)
                .Take(2)
                .ToList();

            return accepted.Count == 1 ? accepted[0].First() : null;
        }

        internal static bool IsMatch(string name, IReadOnlyCollection<Platform> platforms, int? year, IgdbGame candidate)
        {
            var normalizedName = Normalize(name);

            if (normalizedName == null
                || candidate == null
                || (Normalize(candidate.Name) != normalizedName
                    && !(candidate.AlternativeNames?.Any(a => Normalize(a?.Name) == normalizedName) ?? false)))
            {
                return false;
            }

            var sharedPlatformIds = new HashSet<long>();

            if (platforms?.Count > 0)
            {
                sharedPlatformIds.UnionWith((candidate.Platforms ?? [])
                    .Where(ip => platforms.Any(p => IgdbPlatforms.Matches(p, ip)))
                    .Select(ip => ip.Id));

                if (sharedPlatformIds.Count == 0)
                {
                    return false;
                }
            }

            if (year == null)
            {
                return true;
            }

            var igdbYears = new HashSet<int>((candidate.ReleaseDates ?? [])
                .Where(r => r?.Y != null && r.Platform != null && sharedPlatformIds.Contains(r.Platform.Value))
                .Select(r => r.Y.Value));

            if (ReleaseYear(candidate) is int firstYear)
            {
                igdbYears.Add(firstYear);
            }

            return igdbYears.Count == 0 || igdbYears.Contains(year.Value);
        }

        internal static string ImageUrl(string imageId, string size) => $"https://images.igdb.com/igdb/image/upload/t_{size}/{imageId}.jpg";

        internal static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var normalized = InWordPunctuationRegex.Replace(value.RemoveDiacritics(), string.Empty)
                .RemoveSpecialChars(" ", onlyLatinCharacters: false)
                .Replace("-", " ")
                .CollapseWhitespaces()
                .ToLowerInvariant();

            return normalized.Length == 0 ? null : normalized;
        }

        internal static async Task<List<ScreenshotSearchResult>> SearchResultsAsync(IgdbClient client, string term, CancellationToken cancellationToken)
        {
            var games = await client.QueryGamesAsync($"search \"{EscapeApicalypse(term)}\"; {ManualSearchFields}", cancellationToken);

            return games.Select(g => new ScreenshotSearchResult
            {
                Name = g.Name,
                Description = Describe(g),
                Identifier = g.Id.ToString(CultureInfo.InvariantCulture)
            }).ToList();
        }

        // Both sizes keep the original aspect ratio; IGDB's screenshot_* sizes crop to 16:9.
        internal static List<Screenshot> ToScreenshots(IgdbGame game) => (game?.Screenshots ?? [])
            .Select((s, index) => new { s?.ImageId, index })
            .Where(s => !string.IsNullOrEmpty(s.ImageId))
            .Select(s => new Screenshot(ImageUrl(s.ImageId, FullSize))
            {
                ThumbnailPath = ImageUrl(s.ImageId, ThumbnailSize),
                SortOrder = s.index,
                Type = MediaType.Promoshot
            })
            .ToList();

        internal static string TryGetSlug(Game game)
        {
            var link = MetadataHelper.GetLink(game, IgdbLinkRegex);

            return link == null ? null : IgdbLinkRegex.Match(link.Url).Groups["slug"].Value.ToLowerInvariant();
        }

        // Beyond the end of year 9999 FromUnixTimeSeconds throws; such a date counts as unknown.
        private static int? ReleaseYear(IgdbGame game) => game.FirstReleaseDate > 0 && game.FirstReleaseDate <= MaxUnixSeconds
            ? DateTimeOffset.FromUnixTimeSeconds(game.FirstReleaseDate.Value).UtcDateTime.Year
            : null;
    }
}
