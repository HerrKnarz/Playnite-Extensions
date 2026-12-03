using KNARZhelper;
using KNARZhelper.MetadataCommon;
using KNARZhelper.MetadataCommon.DatabaseObjectTypes;
using KNARZhelper.MetadataCommon.Enum;
using KNARZhelper.MetadataCommon.ViewModels;
using Playnite.SDK;
using Playnite.SDK.Data;
using ScreenshotUtilities.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Controls;

namespace ScreenshotUtilities
{
    public class ScreenshotUtilitiesSettingsViewModel : ObservableObject, ISettings
    {
        private readonly ScreenshotUtilities plugin;
        private List<KeyValuePair<ScreenshotProviderPlugin, ISettings>> providerSettings = new List<KeyValuePair<ScreenshotProviderPlugin, ISettings>>();
        private Dictionary<string, UserControl> providerSettingsViews = new Dictionary<string, UserControl>();
        private object selectedProviderSetting;
        private Settings settings;

        public ScreenshotUtilitiesSettingsViewModel(ScreenshotUtilities plugin)
        {
            // Injecting your plugin instance is required for Save/Load method because Playnite
            // saves data to a location based on what plugin requested the operation.
            this.plugin = plugin;

            // Load saved settings.
            var savedSettings = plugin.LoadPluginSettings<Settings>();

            // LoadPluginSettings returns null if no saved data is available.
            Settings = savedSettings ?? new Settings();
        }

        public RelayCommand AddCategoryCommand => new RelayCommand(() => SelectMetadata(FieldType.Category));
        public RelayCommand AddTagCommand => new RelayCommand(() => SelectMetadata(FieldType.Tag));

        public RelayCommand<IList<object>> RemoveFromListCommand => new RelayCommand<IList<object>>(items =>
            {
                if (items == null || items.Count == 0)
                {
                    return;
                }

                foreach (var item in items.ToList().Cast<MetadataObject>())
                {
                    Settings.DownloadFilter.Remove(item);
                }
            }, items => items?.Count != 0);

        public object SelectedProviderSetting
        {
            get => selectedProviderSetting;
            set
            {
                SetValue(ref selectedProviderSetting, value);
                OnPropertyChanged(nameof(SelectedProviderSettingsView));
            }
        }

        /// <summary>
        /// The selected provider's own settings view, looked up by provider name, so it doesn't
        /// depend on which settings instance the list shows; null if it has none.
        /// </summary>
        public UserControl SelectedProviderSettingsView
            => selectedProviderSetting is KeyValuePair<string, ProviderSettings> selected
                && providerSettingsViews.TryGetValue(selected.Key, out var view) ? view : null;

        public Settings Settings
        {
            get => settings;
            set
            {
                settings = value;
                OnPropertyChanged();
            }
        }

        private Settings EditingClone { get; set; }

        public void BeginEdit()
        {
            // Code executed when settings view is opened and user starts editing values.
            EditingClone = Serialization.GetClone(Settings);

            if (!plugin.ProvidersInitialized)
            {
                ScreenshotActions.InitializeProviders(plugin);
            }

            // Captured once, so every later call reaches the object the view is bound to.
            providerSettings = CaptureProviderSettings(plugin.ScreenshotProviders);
            providerSettingsViews = new Dictionary<string, UserControl>();

            foreach (var captured in providerSettings)
            {
                var view = CreateProviderSettingsView(captured.Key);

                if (view != null)
                {
                    providerSettingsViews[captured.Key.ProviderName] = view;
                }
            }

            ForEachProviderSettings(providerSettings, s => s.BeginEdit(), nameof(BeginEdit));

            if (Settings.ProviderSettings.Count == 0)
            {
                return;
            }

            Settings.ProviderSettings.ForEach(ps => ps.Value.IsLocal = plugin.ScreenshotProviders.Any(sp => sp.ProviderName == ps.Key && sp.IsLocalProvider));

            Settings.ProviderSettings = Settings.ProviderSettings.OrderBy(p => p.Value.SortOrder).ThenBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value);

            SelectedProviderSetting = Settings.ProviderSettings.First();
        }

        public void CancelEdit()
        {
            // Code executed when user decides to cancel any changes made since BeginEdit was
            // called.
            Settings = EditingClone;
            ForEachProviderSettings(providerSettings, s => s.CancelEdit(), nameof(CancelEdit));
        }

        public void EndEdit()
        {
            // Code executed when user decides to confirm changes made since BeginEdit was called.
            plugin.SavePluginSettings(Settings);
            ForEachProviderSettings(providerSettings, s => s.EndEdit(), nameof(EndEdit));
        }

        public void SelectMetadata(FieldType type)
        {
            if (type != FieldType.Category && type != FieldType.Tag)
            {
                Debug.WriteLine("ScreenshotUtilitiesSettingsViewModel.SelectMetadata: Invalid field type");
                return;
            }

            BaseListType typeManager = new TypeTag();

            if (type == FieldType.Category)
            {
                typeManager = new TypeCategory();
            }
            else if (type == FieldType.Tag)
            {
                typeManager = new TypeTag();
            }

            var label = typeManager.LabelPlural;

            var items = new ObservableCollection<BaseMetadataObject>();

            typeManager.LoadAllMetadata(new HashSet<System.Guid>()).ForEach(item => items.Add(
                            new BaseMetadataObject(typeManager, typeManager.Type, item.Name)
                            {
                                Id = item.Id
                            }));

            items.Sort(i => i.Name);

            SelectMetadataViewModel.GetWindow(items, label)?.ShowDialog();

            if (items.Count == 0)
            {
                return;
            }

            foreach (var item in items.Where(item => item.Selected && Settings.DownloadFilter.All(x => x.TypeAndName != item.TypeAndName)))
            {
                Settings.DownloadFilter.Add(new MetadataObject(item.Type, item.Name));
            }

            Settings.DownloadFilter.Sort(x => x.TypeAndName);
        }

        public bool VerifySettings(out List<string> errors)
        {
            // Executed before EndEdit is called and EndEdit is not called if false is returned.
            // List of errors is presented to user if verification fails.
            errors = new List<string>();
            return VerifyProviderSettings(providerSettings, errors);
        }

        /// <returns>
        /// The settings of every provider with a view, fetched once; providers without settings are
        /// left out with a warning.
        /// </returns>
        private static List<KeyValuePair<ScreenshotProviderPlugin, ISettings>> CaptureProviderSettings(IEnumerable<ScreenshotProviderPlugin> providers)
        {
            var result = new List<KeyValuePair<ScreenshotProviderPlugin, ISettings>>();

            foreach (var provider in providers.Where(p => p.HasSettingsView))
            {
                try
                {
                    var providerSettings = provider.GetProviderSettings();

                    if (providerSettings == null)
                    {
                        Log.Info($"Provider {provider.ProviderName} has a settings view but no settings, so the view isn't shown.");
                        continue;
                    }

                    result.Add(new KeyValuePair<ScreenshotProviderPlugin, ISettings>(provider, providerSettings));
                }
                catch (Exception ex)
                {
                    Log.Error(ex, $"Couldn't get the settings of provider {provider.ProviderName}");
                }
            }

            return result;
        }

        /// <summary>
        /// Runs an edit call on the captured settings of every provider shown on this page.
        /// Each provider is isolated: a failure is logged and the others still get the call.
        /// </summary>
        private static void ForEachProviderSettings(IEnumerable<KeyValuePair<ScreenshotProviderPlugin, ISettings>> providerSettings, Action<ISettings> action, string actionName)
        {
            foreach (var captured in providerSettings)
            {
                try
                {
                    action(captured.Value);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, $"{actionName} failed for the settings of provider {captured.Key.ProviderName}");
                }
            }
        }

        /// <returns>False if any provider's settings are invalid; their errors are added to <paramref name="errors"/>.</returns>
        private static bool VerifyProviderSettings(IEnumerable<KeyValuePair<ScreenshotProviderPlugin, ISettings>> providerSettings, List<string> errors)
        {
            var valid = true;

            ForEachProviderSettings(providerSettings, s =>
            {
                if (!s.VerifySettings(out var providerErrors))
                {
                    valid = false;
                    errors.AddRange(providerErrors ?? new List<string>());
                }
            }, nameof(VerifySettings));

            return valid;
        }

        private static UserControl CreateProviderSettingsView(ScreenshotProviderPlugin provider)
        {
            try
            {
                return provider.GetProviderSettingsView();
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Couldn't create the settings view of provider {provider.ProviderName}");
                return null;
            }
        }
    }
}
