using KNARZhelper.ScreenshotsCommon.Models;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ScreenshotUtilitiesArcadeDatabaseProvider
{
    /// <summary>
    /// Groups of Arcade Database media the user can switch on or off.
    /// </summary>
    public enum ArcadeDatabaseCategory
    {
        Screenshots,
        Cabinet,
        CircuitBoards,
        Other,

        /// <summary>Never loaded: shows nothing of the game itself.</summary>
        Excluded
    }

    public static class ArcadeDatabaseMedia
    {
        // Keyed by the media folder in the image URL (…/media/mame.current/pcbs/sf2.png), which is
        // stable where the shown labels aren't ("How to", "Game over").
        private static readonly Dictionary<string, (MediaType Type, ArcadeDatabaseCategory Category)> _folders =
            new Dictionary<string, (MediaType, ArcadeDatabaseCategory)>(StringComparer.OrdinalIgnoreCase)
            {
                { "ingames", (MediaType.Screenshot, ArcadeDatabaseCategory.Screenshots) },
                { "titles", (MediaType.Screenshot, ArcadeDatabaseCategory.Screenshots) },
                { "selects", (MediaType.Screenshot, ArcadeDatabaseCategory.Screenshots) },
                { "versus", (MediaType.Screenshot, ArcadeDatabaseCategory.Screenshots) },
                { "bosses", (MediaType.Screenshot, ArcadeDatabaseCategory.Screenshots) },
                { "ends", (MediaType.Screenshot, ArcadeDatabaseCategory.Screenshots) },
                { "gameovers", (MediaType.Screenshot, ArcadeDatabaseCategory.Screenshots) },
                { "scores", (MediaType.Screenshot, ArcadeDatabaseCategory.Screenshots) },
                { "warnings", (MediaType.Screenshot, ArcadeDatabaseCategory.Excluded) },
                { "logos", (MediaType.Screenshot, ArcadeDatabaseCategory.Excluded) },
                { "howtos", (MediaType.ArcadeControlsInfo, ArcadeDatabaseCategory.Screenshots) },
                { "cabinets", (MediaType.ArcadeCabinet, ArcadeDatabaseCategory.Cabinet) },
                { "cpanels", (MediaType.ArcadeControlPanel, ArcadeDatabaseCategory.Cabinet) },
                { "marquees", (MediaType.ArcadeMarquee, ArcadeDatabaseCategory.Cabinet) },
                { "decals", (MediaType.Decal, ArcadeDatabaseCategory.Cabinet) },
                { "artworks_previews", (MediaType.Artwork, ArcadeDatabaseCategory.Cabinet) },
                { "pcbs", (MediaType.ArcadeCircuit, ArcadeDatabaseCategory.CircuitBoards) },
                { "flyers", (MediaType.Advertisement, ArcadeDatabaseCategory.Other) }
            };

        private static readonly Regex _folderRegex = new Regex("/media/[^/]+/([^/]+)/", RegexOptions.Compiled);

        /// <returns>The media type and category of an Arcade Database image URL; unknown folders are "other".</returns>
        public static (MediaType Type, ArcadeDatabaseCategory Category) Classify(string imageUrl)
        {
            var match = _folderRegex.Match(imageUrl ?? string.Empty);

            return match.Success && _folders.TryGetValue(match.Groups[1].Value, out var result)
                ? result
                : (MediaType.Unknown, ArcadeDatabaseCategory.Other);
        }
    }
}
