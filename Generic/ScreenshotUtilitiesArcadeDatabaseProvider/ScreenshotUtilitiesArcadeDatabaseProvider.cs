using HtmlAgilityPack;
using KNARZhelper;
using KNARZhelper.ScreenshotsCommon;
using KNARZhelper.ScreenshotsCommon.Models;
using KNARZhelper.WebCommon;
using Playnite.SDK;
using Playnite.SDK.Data;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace ScreenshotUtilitiesArcadeDatabaseProvider
{
    public class ScreenshotUtilitiesArcadeDatabaseProvider : GenericPlugin, IScreenshotProviderPlugin
    {
        private const string _websiteName = "Arcade Database";
        private const string _websiteUrl = "http://adb.arcadeitalia.net/";
        private readonly string _pageUrl = $"{_websiteUrl}dettaglio_mame.php?lang=en&game_name=";
        private readonly string _searchUrl = $"{_websiteUrl}lista_mame.php?lang=en&ricerca=";

        private Game _game;
        private ScreenshotGroup _screenshotGroup;

        public ScreenshotUtilitiesArcadeDatabaseProvider(IPlayniteAPI api) : base(api)
        {
            Settings = new ScreenshotUtilitiesArcadeDatabaseProviderSettingsViewModel(this);
            Properties = new GenericPluginProperties
            {
                HasSettings = false
            };
        }

        public override Guid Id { get; } = Guid.Parse("f2109af2-b240-4700-a61d-c316f47b8cf4");
        public bool IsLocalProvider { get; set; } = false;
        public string ProviderName { get; set; } = _websiteName;
        public bool SupportsAutomaticScreenshots { get; set; } = true;
        public bool SupportsScreenshotSearch { get; set; } = true;
        private ScreenshotUtilitiesArcadeDatabaseProviderSettingsViewModel Settings { get; set; }

        public override ISettings GetSettings(bool firstRunSettings) => Settings;

        // No own settings page: Screenshot Utilities shows GetProviderSettingsView on its provider page.
        public override UserControl GetSettingsView(bool firstRunSettings) => null;

        public UserControl GetProviderSettingsView() => new ScreenshotUtilitiesArcadeDatabaseProviderSettingsView { DataContext = Settings };

        public async Task<bool> CleanUpAsync(Game game) => await ScreenshotHelper.DeleteOrphanedJsonFiles(game.Id, Id);

        /// <summary>
        /// Applies a changed media choice to every saved group: switched-off kinds are removed, and
        /// the next load fetches again, so switched-on kinds don't wait for the refresh interval.
        /// </summary>
        internal void ApplyMediaChoiceToSavedGroups(Func<ArcadeDatabaseCategory, bool> loads)
        {
            try
            {
                var basePath = ScreenshotHelper.IsScreenshotUtilitiesInstalled ? ScreenshotHelper.GetDownloadPath(createDir: false) : null;

                if (basePath is null || !basePath.Exists)
                {
                    return;
                }

                foreach (var file in basePath.EnumerateDirectories()
                    .Select(gameFolder => new DirectoryInfo(Path.Combine(gameFolder.FullName, Id.ToString())))
                    .Where(providerFolder => providerFolder.Exists)
                    .SelectMany(providerFolder => providerFolder.EnumerateFiles("*.json")))
                {
                    try
                    {
                        var screenshotGroup = ScreenshotGroup.CreateFromFile(file);

                        if (screenshotGroup == null)
                        {
                            continue;
                        }

                        ArcadeDatabaseMedia.RemoveSwitchedOff(screenshotGroup.Screenshots, loads);
                        // Setting LastUpdate clears IgnoreGame when items remain; the user's choice must survive.
                        var ignoreGame = screenshotGroup.IgnoreGame;
                        screenshotGroup.LastUpdate = DateTime.MinValue;
                        screenshotGroup.IgnoreGame = ignoreGame;
                        screenshotGroup.Save();
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, $"Couldn't apply the media choice to {file.FullName}");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Couldn't apply the media choice to the saved Arcade Database media");
            }
        }

        public async Task<bool> FetchScreenshotsAsync(Game game, int daysSinceLastUpdate, bool forceUpdate, string romName = default)
        {
            try
            {
                // return when the main addon isn't installed.
                if (!ScreenshotHelper.IsScreenshotUtilitiesInstalled || game == null)
                {
                    return false;
                }

                // set game and load the file.
                _game = game;

                var fileExists = false;

                (fileExists, _screenshotGroup) = ScreenshotHelper.LoadGroup(game, _websiteName, Id);

                // return if we don't want to force an update and the last update was inside the
                // days configured.
                if (!forceUpdate
                    && _screenshotGroup.LastUpdate != null
                    && (_screenshotGroup.LastUpdate > DateTime.Now.AddDays(daysSinceLastUpdate * -1)))
                {
                    return false;
                }

                // Return if a game was searched and it's the one we already have.
                if (romName != default && romName.Equals(_screenshotGroup.GameIdentifier))
                {
                    return false;
                }

                // Get the right name to search for.
                var searchName = GetRomName(romName);

                if (string.IsNullOrEmpty(searchName))
                {
                    return false;
                }

                // We need to reset the file if we got a new romName from the method call and it's
                // not the same we already got.
                if (!fileExists || (romName != default && !searchName.Equals(_screenshotGroup.GameIdentifier)))
                {
                    _screenshotGroup.GameIdentifier = searchName;

                    _screenshotGroup.Screenshots.Clear();
                }

                var updated = await LoadScreenshotsFromSourceAsync();

                ScreenshotHelper.SaveScreenshotGroupJson(game, _screenshotGroup);

                return updated;
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Error fetching screenshots for {game.Name}");
                return false;
            }
        }

        public string GetRomName(string romName = default)
        {
            var searchRomName = romName;

            if (searchRomName == default)
            {
                searchRomName = _screenshotGroup.GameIdentifier;
            }

            if (searchRomName == default)
            {
                searchRomName = _game.IsInstalled && (_game.Roms?.Any() ?? false)
                        ? Path.GetFileNameWithoutExtension(_game.Roms[0].Path)
                        : string.Empty;
            }

            return searchRomName;
        }

        public async Task<bool> GetScreenshotsAsync(Game game, int daysSinceLastUpdate, bool forceUpdate) => await FetchScreenshotsAsync(game, daysSinceLastUpdate, forceUpdate);

        public string GetScreenshotSearchResult(Game game, string searchTerm)
        {
            try
            {
                var urlLoadResult = WebHelperAgility.LoadHtmlDocument($"{_searchUrl}{searchTerm.UrlEncode()}");

                if (urlLoadResult.ErrorDetails.Length > 0 || urlLoadResult.PageText.IsNullOrEmpty())
                {
                    return null;
                }

                var document = new HtmlDocument();
                document.LoadHtml(urlLoadResult.PageText);

                var htmlNodes = document.DocumentNode.SelectNodes("//li[@class='elenco_galleria']");

                if (htmlNodes?.Any() ?? false)
                {
                    var result = new List<ScreenshotSearchResult>(htmlNodes.Select(n => new ScreenshotSearchResult()
                    {
                        Name = WebUtility.HtmlDecode(n.SelectSingleNode("./a/div[@class='titolo_galleria']").InnerText),
                        Description =
                            $"{WebUtility.HtmlDecode(n.SelectSingleNode("./a/div[@class='romset_galleria']").InnerText)} - {WebUtility.HtmlDecode(n.SelectSingleNode("./a/div[@class='produttore_galleria']").InnerText)}",
                        Identifier = WebUtility.HtmlDecode(n.SelectSingleNode("./a/div[@class='romset_galleria']").InnerText)
                    }));

                    return Serialization.ToJson(result);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Error loading data for game {game.Name}");
            }

            return null;
        }

        public async Task<bool> GetScreenshotsManualAsync(Game game, string gameIdentifier) => await FetchScreenshotsAsync(game, 0, true, gameIdentifier);

        public async Task<bool> HandleGameStoppedAsync(Game game) => false;

        public async Task<bool> LoadScreenshotsFromSourceAsync()
        {
            var url = $"{_pageUrl}{_screenshotGroup.GameIdentifier}";

            // Switched-off kinds are dropped from earlier fetches, even if the page fails.
            var updated = ArcadeDatabaseMedia.RemoveSwitchedOff(_screenshotGroup.Screenshots, Settings.Settings.Loads);

            try
            {
                var urlLoadResult = await WebHelperAgility.LoadHtmlDocumentAsync(url);

                if (urlLoadResult.StatusCode != HttpStatusCode.OK || urlLoadResult.PageText.IsNullOrEmpty())
                {
                    return updated;
                }

                var document = new HtmlDocument();
                document.LoadHtml(urlLoadResult.PageText);

                var htmlNodes = document.DocumentNode.SelectNodes("//ul[@class='elenco_immagini']/li");

                if (htmlNodes == null || (htmlNodes.Count == 0))
                {
                    return updated;
                }

                foreach (var node in htmlNodes.Where(n => n.SelectSingleNode("./div/img") != null))
                {
                    var imageUrl = node.SelectSingleNode("./div/img").GetAttributeValue("data-custom-src_full", "");
                    var name = node.SelectSingleNode("./span").InnerText;
                    var (mediaType, category) = ArcadeDatabaseMedia.Classify(imageUrl);

                    if (!Settings.Settings.Loads(category))
                    {
                        continue;
                    }

                    var screenshot = _screenshotGroup.Screenshots.FirstOrDefault(es => string.Equals(es.Path, imageUrl, StringComparison.Ordinal));

                    if (screenshot == default)
                    {
                        _screenshotGroup.Screenshots.Add(new Screenshot(imageUrl)
                        {
                            ThumbnailPath = imageUrl,
                            Name = name,
                            SortOrder = htmlNodes.IndexOf(node),
                            Type = mediaType
                        });
                    }
                    else
                    {
                        screenshot.ThumbnailPath = imageUrl;
                        screenshot.Name = name;
                        screenshot.SortOrder = htmlNodes.IndexOf(node);
                        screenshot.Type = mediaType;
                    }
                }

                updated = true;
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            return updated;
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            if (!ScreenshotHelper.IsScreenshotUtilitiesInstalled)
            {
                var notificationMessage = new NotificationMessage("Screenshot Utilities Arcade Database Provider", "Screenshot Utilities has to be installed for this addon to work!", NotificationType.Error);

                PlayniteApi.Notifications.Add(notificationMessage);
            }
        }
    }
}
