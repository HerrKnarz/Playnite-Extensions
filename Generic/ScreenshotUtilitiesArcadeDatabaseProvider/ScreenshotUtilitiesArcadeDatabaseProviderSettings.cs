using Playnite.SDK;
using Playnite.SDK.Data;
using System.Collections.Generic;

namespace ScreenshotUtilitiesArcadeDatabaseProvider
{
    public class ScreenshotUtilitiesArcadeDatabaseProviderSettings
    {
        public bool LoadCabinet { get; set; } = true;
        public bool LoadCircuitBoards { get; set; } = true;
        public bool LoadOther { get; set; } = true;
        public bool LoadScreenshots { get; set; } = true;

        public bool Loads(ArcadeDatabaseCategory category)
        {
            switch (category)
            {
                case ArcadeDatabaseCategory.Screenshots: return LoadScreenshots;
                case ArcadeDatabaseCategory.Cabinet: return LoadCabinet;
                case ArcadeDatabaseCategory.CircuitBoards: return LoadCircuitBoards;
                case ArcadeDatabaseCategory.Excluded: return false;
                default: return LoadOther;
            }
        }
    }

    public class ScreenshotUtilitiesArcadeDatabaseProviderSettingsViewModel : ObservableObject, ISettings
    {
        private readonly ScreenshotUtilitiesArcadeDatabaseProvider _plugin;
        private ScreenshotUtilitiesArcadeDatabaseProviderSettings _editingClone;
        private ScreenshotUtilitiesArcadeDatabaseProviderSettings _settings;

        public ScreenshotUtilitiesArcadeDatabaseProviderSettingsViewModel(ScreenshotUtilitiesArcadeDatabaseProvider plugin)
        {
            _plugin = plugin;
            Settings = plugin.LoadPluginSettings<ScreenshotUtilitiesArcadeDatabaseProviderSettings>() ?? new ScreenshotUtilitiesArcadeDatabaseProviderSettings();
        }

        public ScreenshotUtilitiesArcadeDatabaseProviderSettings Settings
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

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            return true;
        }
    }
}
