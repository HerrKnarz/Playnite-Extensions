using System.Windows;
using System.Windows.Controls;

namespace ScreenshotUtilitiesIGDBProvider
{
    public partial class ScreenshotUtilitiesIGDBProviderSettingsView : UserControl
    {
        public ScreenshotUtilitiesIGDBProviderSettingsView() => InitializeComponent();

        private ScreenshotUtilitiesIGDBProviderSettings Settings => (DataContext as ScreenshotUtilitiesIGDBProviderSettingsViewModel)?.Settings;

        // PasswordBox.Password can't be bound, so it's copied by hand.
        private void ClientSecretBox_Loaded(object sender, RoutedEventArgs e) => ClientSecretBox.Password = Settings?.ClientSecret ?? string.Empty;

        private void ClientSecretBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (Settings != null)
            {
                Settings.ClientSecret = ClientSecretBox.Password;
            }
        }
    }
}
