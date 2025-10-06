using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace DDev_Automation
{
    public static class AppSettings
    {
        private static readonly string SettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DDev_Automation",
            "settings.json"
        );

        public static string LastWslInstance { get; set; }
        public static string LastWslFolder { get; set; }

        static AppSettings()
        {
            LoadSettings();
        }

        public static void SaveSettings()
        {
            try
            {
                var settings = new
                {
                    LastWslInstance,
                    LastWslFolder
                };

                var directory = Path.GetDirectoryName(SettingsFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error saving settings: {ex.Message}");
            }
        }

        private static void LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    var json = File.ReadAllText(SettingsFilePath);
                    var settings = JsonSerializer.Deserialize<dynamic>(json);

                    LastWslInstance = settings.GetProperty("LastWslInstance").GetString();
                    LastWslFolder = settings.GetProperty("LastWslFolder").GetString();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading settings: {ex.Message}");
            }
        }
    }
}