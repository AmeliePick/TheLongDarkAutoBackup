using System.Text.Json;
using TheLongDarkAutoBackup.Models;

namespace TheLongDarkAutoBackup
{
    public static class SettingsService
    {
        private static readonly string SettingsPath = "Settings.json";

        public static Settings GetSettingsFile()
        {
            try
            {
                Settings? settings;
                if (File.Exists(SettingsPath))
                {
                    settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsPath));

                    if (settings != null)
                        return settings;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }

            return CreateNewSettingsFile();
        }

        private static Settings CreateNewSettingsFile()
        {
            var backupPath = AskWithDefault("Backups folder path", "Backups");
            var backupsAmount = AskIntWithDefault("How many backup files do you want before they are deleted?", 5);
            var autoBackupTimer = AskIntWithDefault("How often do you want the backup to be made (minutes)", 5);

            Settings settings = new Settings
            {
                AutoBackupMinutes = autoBackupTimer,
                BackupsPath = backupPath,
                BackupsAmount = backupsAmount,
            };

            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions
            {
                WriteIndented = true
            }));

            return settings;
        }

        private static string AskWithDefault(string message, string defaultValue)
        {
            Console.Write($"{message} (default: {defaultValue}): ");
            string input = (Console.ReadLine() ?? "").Trim();

            return string.IsNullOrWhiteSpace(input) ? defaultValue : input;
        }

        private static int AskIntWithDefault(string message, int defaultValue)
        {
            while (true)
            {
                Console.Write($"{message} (default: {defaultValue}): ");
                string input = (Console.ReadLine() ?? "").Trim();

                if (string.IsNullOrWhiteSpace(input))
                    return defaultValue;

                if (int.TryParse(input, out int value) && value > 0)
                    return value;

                Console.WriteLine("Please enter a valid number.");
            }
        }
    }
}
