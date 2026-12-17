using Playnite.SDK;
using Playnite.SDK.Data;
using System.Collections.Generic;

namespace ScreenshotUtilitiesIGDBProvider
{
    public class ScreenshotUtilitiesIGDBProviderSettings : ObservableObject
    {
        private string _clientId = string.Empty;
        private string _clientSecret = string.Empty;

        public string ClientId { get => _clientId; set => SetValue(ref _clientId, value); }
        public string ClientSecret { get => _clientSecret; set => SetValue(ref _clientSecret, value); }
    }

    public class ScreenshotUtilitiesIGDBProviderSettingsViewModel : ObservableObject, ISettings
    {
        private readonly ScreenshotUtilitiesIGDBProvider _plugin;
        private ScreenshotUtilitiesIGDBProviderSettings _editingClone;
        private ScreenshotUtilitiesIGDBProviderSettings _settings;

        public ScreenshotUtilitiesIGDBProviderSettingsViewModel(ScreenshotUtilitiesIGDBProvider plugin)
        {
            _plugin = plugin;
            Settings = plugin.LoadPluginSettings<ScreenshotUtilitiesIGDBProviderSettings>() ?? new ScreenshotUtilitiesIGDBProviderSettings();
        }

        public ScreenshotUtilitiesIGDBProviderSettings Settings
        {
            get => _settings;
            set
            {
                _settings = value;
                OnPropertyChanged();
            }
        }

        public void BeginEdit() => _editingClone = Serialization.GetClone(Settings);

        public void CancelEdit() => Settings = _editingClone;

        public void EndEdit() => _plugin.SavePluginSettings(Settings);

        // Empty values are valid: they turn IGDB off.
        public bool VerifySettings(out List<string> errors)
        {
            errors = [];
            return true;
        }
    }
}
