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

namespace ScreenshotUtilities
{
    public class ScreenshotUtilitiesSettingsViewModel : ObservableObject, ISettings
    {
        private readonly ScreenshotUtilities plugin;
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
            set => SetValue(ref selectedProviderSetting, value);
        }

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

            ForEachProviderSettings(plugin.ScreenshotProviders, s => s.BeginEdit(), nameof(BeginEdit));

            if (Settings.ProviderSettings.Count == 0)
            {
                return;
            }

            Settings.ProviderSettings.ForEach(ps => ps.Value.IsLocal = plugin.ScreenshotProviders.Any(sp => sp.ProviderName == ps.Key && sp.IsLocalProvider));
            Settings.ProviderSettings.ForEach(ps => ps.Value.ProviderSettingsView = CreateProviderSettingsView(ps.Key));

            Settings.ProviderSettings = Settings.ProviderSettings.OrderBy(p => p.Value.SortOrder).ThenBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value);

            SelectedProviderSetting = Settings.ProviderSettings.First();
        }

        public void CancelEdit()
        {
            // Code executed when user decides to cancel any changes made since BeginEdit was
            // called.
            Settings = EditingClone;
            ForEachProviderSettings(plugin.ScreenshotProviders, s => s.CancelEdit(), nameof(CancelEdit));
        }

        public void EndEdit()
        {
            // Code executed when user decides to confirm changes made since BeginEdit was called.
            plugin.SavePluginSettings(Settings);
            ForEachProviderSettings(plugin.ScreenshotProviders, s => s.EndEdit(), nameof(EndEdit));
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
            return VerifyProviderSettings(plugin.ScreenshotProviders, errors);
        }

        /// <summary>
        /// Runs an edit call on the settings of every provider whose view is shown on this page.
        /// Each provider is isolated: a failure is logged and the others still get the call.
        /// </summary>
        private static void ForEachProviderSettings(IEnumerable<ScreenshotProviderPlugin> providers, Action<ISettings> action, string actionName)
        {
            foreach (var provider in providers.Where(p => p.HasSettingsView))
            {
                try
                {
                    var providerSettings = provider.GetProviderSettings();

                    if (providerSettings != null)
                    {
                        action(providerSettings);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, $"{actionName} failed for the settings of provider {provider.ProviderName}");
                }
            }
        }

        /// <returns>False if any provider's settings are invalid; their errors are added to <paramref name="errors"/>.</returns>
        private static bool VerifyProviderSettings(IEnumerable<ScreenshotProviderPlugin> providers, List<string> errors)
        {
            var valid = true;

            ForEachProviderSettings(providers, s =>
            {
                if (!s.VerifySettings(out var providerErrors))
                {
                    valid = false;
                    errors.AddRange(providerErrors ?? new List<string>());
                }
            }, nameof(VerifySettings));

            return valid;
        }

        private System.Windows.Controls.UserControl CreateProviderSettingsView(string providerName)
        {
            var provider = plugin.ScreenshotProviders.FirstOrDefault(sp => sp.ProviderName == providerName && sp.HasSettingsView);

            try
            {
                return provider?.GetProviderSettingsView();
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Couldn't create the settings view of provider {providerName}");
                return null;
            }
        }
    }
}
