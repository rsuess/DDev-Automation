using System.Configuration;
using System.Data;
using System.Windows;

namespace DDev_Automation
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private static readonly string LastWslInstanceKey = "LastWslInstance";
        private static readonly string LastWslFolderKey = "LastWslFolder";

        public static string LastWslInstance
        {
            get => Current.Properties[LastWslInstanceKey] as string;
            set
            {
                Current.Properties[LastWslInstanceKey] = value;
                SaveSettings();
            }
        }

        public static string LastWslFolder
        {
            get => Current.Properties[LastWslFolderKey] as string;
            set
            {
                Current.Properties[LastWslFolderKey] = value;
                SaveSettings();
            }
        }

        private static void SaveSettings()
        {
            try
            {
                var settings = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                
                // Save WSL Instance
                if (!settings.AppSettings.Settings.AllKeys.Contains(LastWslInstanceKey))
                    settings.AppSettings.Settings.Add(LastWslInstanceKey, LastWslInstance);
                else
                    settings.AppSettings.Settings[LastWslInstanceKey].Value = LastWslInstance;

                // Save WSL Folder
                if (!settings.AppSettings.Settings.AllKeys.Contains(LastWslFolderKey))
                    settings.AppSettings.Settings.Add(LastWslFolderKey, LastWslFolder);
                else
                    settings.AppSettings.Settings[LastWslFolderKey].Value = LastWslFolder;

                settings.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (ConfigurationErrorsException ex)
            {
                MessageBox.Show($"Error saving settings: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Load saved settings into Application.Properties
            try
            {
                var settings = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                if (settings.AppSettings.Settings[LastWslInstanceKey] != null)
                {
                    Properties[LastWslInstanceKey] = settings.AppSettings.Settings[LastWslInstanceKey].Value;
                }
                if (settings.AppSettings.Settings[LastWslFolderKey] != null)
                {
                    Properties[LastWslFolderKey] = settings.AppSettings.Settings[LastWslFolderKey].Value;
                }
            }
            catch (ConfigurationErrorsException ex)
            {
                MessageBox.Show($"Error loading settings: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SaveSettings();
            base.OnExit(e);
        }
    }
}
