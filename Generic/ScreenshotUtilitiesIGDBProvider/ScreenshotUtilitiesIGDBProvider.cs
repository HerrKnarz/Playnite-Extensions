using KNARZhelper;
using KNARZhelper.ScreenshotsCommon;
using Playnite.SDK;
using Playnite.SDK.Data;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace ScreenshotUtilitiesIGDBProvider
{
    public class ScreenshotUtilitiesIGDBProvider : GenericPlugin, IScreenshotProviderPlugin
    {
        private readonly IgdbClient _client;
        private int _noCredentialsLogged;

        public ScreenshotUtilitiesIGDBProvider(IPlayniteAPI api) : base(api)
        {
            Settings = new ScreenshotUtilitiesIGDBProviderSettingsViewModel(this);
            Properties = new GenericPluginProperties
            {
                HasSettings = false
            };
            _client = new IgdbClient(() => Settings.Settings.ClientId?.Trim(), () => Settings.Settings.ClientSecret?.Trim());
        }

        public override Guid Id { get; } = Guid.Parse("1e4c2ca4-b98a-4bea-8abe-a14c1d5dcaa8");
        public bool IsLocalProvider { get; set; } = false;
        public string ProviderName { get; set; } = "IGDB";
        public bool SupportsAutomaticScreenshots { get; set; } = true;
        public bool SupportsScreenshotSearch { get; set; } = true;
        private ScreenshotUtilitiesIGDBProviderSettingsViewModel Settings { get; set; }

        public async Task<bool> CleanUpAsync(Game game) => await ScreenshotHelper.DeleteOrphanedJsonFiles(game.Id, Id);

        public override void Dispose()
        {
            _client.Dispose();
            base.Dispose();
        }

        public async Task<bool> GetScreenshotsAsync(Game game, int daysSinceLastUpdate, bool forceUpdate) => await FetchScreenshotsAsync(game, daysSinceLastUpdate, forceUpdate, null);

        public string GetScreenshotSearchResult(Game game, string searchTerm)
        {
            if (!HasCredentials())
            {
                return null;
            }

            var term = string.IsNullOrWhiteSpace(searchTerm) ? game?.Name : searchTerm;

            try
            {
                // The interface method is synchronous and dialog-driven, so nothing cancels it.
                var results = AsyncHelper.RunSync(() => IgdbLookup.SearchResultsAsync(_client, term ?? string.Empty, CancellationToken.None));

                return results.Count == 0 ? null : Serialization.ToJson(results);
            }
            catch (IgdbCredentialsRejectedException ex)
            {
                LogRejected(ex);
                return null;
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Error searching IGDB for {term}");
                return null;
            }
        }

        public async Task<bool> GetScreenshotsManualAsync(Game game, string gameIdentifier) => await FetchScreenshotsAsync(game, 0, true, gameIdentifier);

        public override ISettings GetSettings(bool firstRunSettings) => Settings;

        // No own settings page: Screenshot Utilities shows GetProviderSettingsView on its provider page.
        public override UserControl GetSettingsView(bool firstRunSettings) => null;

        public UserControl GetProviderSettingsView() => new ScreenshotUtilitiesIGDBProviderSettingsView { DataContext = Settings };

        public async Task<bool> HandleGameStoppedAsync(Game game) => false;

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            if (!ScreenshotHelper.IsScreenshotUtilitiesInstalled)
            {
                var notificationMessage = new NotificationMessage("Screenshot Utilities IGDB Provider", "Screenshot Utilities has to be installed for this addon to work!", NotificationType.Error);

                PlayniteApi.Notifications.Add(notificationMessage);
            }
        }

        private async Task<bool> FetchScreenshotsAsync(Game game, int daysSinceLastUpdate, bool forceUpdate, string igdbId)
        {
            try
            {
                // return when the main addon isn't installed or IGDB is off.
                if (!ScreenshotHelper.IsScreenshotUtilitiesInstalled || game == null || !HasCredentials())
                {
                    return false;
                }

                var (_, screenshotGroup) = ScreenshotHelper.LoadGroup(game, ProviderName, Id);

                // return if we don't want to force an update and the last update was inside the
                // days configured.
                if (!forceUpdate
                    && screenshotGroup.LastUpdate != null
                    && (screenshotGroup.LastUpdate > DateTime.Now.AddDays(daysSinceLastUpdate * -1)))
                {
                    return false;
                }

                // Return if a game was searched and it's the one we already have.
                if (igdbId != default && igdbId.Equals(screenshotGroup.GameIdentifier))
                {
                    return false;
                }

                var found = await IgdbLookup.FindGameAsync(_client, game, game.Platforms, igdbId ?? screenshotGroup.GameIdentifier, CancellationToken.None);

                var updated = false;

                if (found != null)
                {
                    var foundId = found.Id.ToString(CultureInfo.InvariantCulture);

                    // Another IGDB game (manual pick) replaces the earlier group.
                    if (foundId != screenshotGroup.GameIdentifier)
                    {
                        screenshotGroup.GameIdentifier = foundId;
                        updated = screenshotGroup.Screenshots.Count > 0;
                        screenshotGroup.Screenshots.Clear();
                    }

                    foreach (var screenshot in IgdbLookup.ToScreenshots(found).Where(s => !screenshotGroup.Screenshots.Any(es => es.Path == s.Path)))
                    {
                        screenshotGroup.Screenshots.Add(screenshot);
                        updated = true;
                    }
                }

                ScreenshotHelper.SaveScreenshotGroupJson(game, screenshotGroup);

                return updated;
            }
            catch (IgdbCredentialsRejectedException ex)
            {
                LogRejected(ex);
                return false;
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Error fetching IGDB screenshots for {game?.Name}");
                return false;
            }
        }

        private static void LogRejected(IgdbCredentialsRejectedException ex)
        {
            if (ex.FirstReport)
            {
                Log.Error(ex, "IGDB rejected the Client ID or Client Secret; IGDB is skipped until they change.");
            }
        }

        // Empty credentials mean "IGDB off": no request, logged once per session.
        private bool HasCredentials()
        {
            if (!string.IsNullOrWhiteSpace(Settings.Settings.ClientId) && !string.IsNullOrWhiteSpace(Settings.Settings.ClientSecret))
            {
                return true;
            }

            if (Interlocked.Exchange(ref _noCredentialsLogged, 1) == 0)
            {
                Log.Info("IGDB: no Client ID or Client Secret set, skipping IGDB screenshots.");
            }

            return false;
        }
    }
}
