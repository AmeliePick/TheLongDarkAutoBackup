using System.Diagnostics;
using System.Globalization;
using TheLongDarkAutoBackup.Models;

namespace TheLongDarkAutoBackup
{
    public class Saver
    {
        private const string BackupFormat = "yyyyMMdd_HHmmss";

        private readonly Settings _settings;
        private Process? _gameProcess;

        public Saver()
        {
            _settings = SettingsService.GetSettingsFile();

            if (!Directory.Exists(_settings.BackupsPath))
                Directory.CreateDirectory(_settings.BackupsPath);
        }

        public async Task Start()
        {
            while (true)
            {
                Console.WriteLine("Waiting for the game to start...");

                while (true)
                {
                    try
                    {
                        _gameProcess = Process.GetProcessesByName("tld")[0];
                        break;
                    }
                    catch
                    {
                        await Task.Delay(2000);
                    }
                }

                PeriodicTimer? timer = null;

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"Auto backup was hooked to the game, save files will be backed up every {_settings.AutoBackupMinutes} minute(s).");
                Console.ResetColor();

                timer = new PeriodicTimer(TimeSpan.FromMinutes(_settings.AutoBackupMinutes));

                _gameProcess.EnableRaisingEvents = true;
                _gameProcess.Exited += (sender, e) =>
                {
                    Backup();
                    _gameProcess = null;
                    timer.Dispose();

                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("Game was exited.");
                    Console.ResetColor();
                };

                while (await timer.WaitForNextTickAsync())
                    Backup();

                await Task.Delay(1000);
            }
        }

        private void Backup()
        {
            string[]? saveFilePaths = null;
            try
            {
                string userProfilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                saveFilePaths = Directory.GetFiles(userProfilePath + @"\AppData\Local\Hinterland\TheLongDark\Survival");
            }
            catch
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Could not find saves at " + Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + @"\AppData\Local\Hinterland\TheLongDark\Survival");
                Console.ResetColor();
                Console.WriteLine("Trying another path...");
            }

            if (saveFilePaths == null)
            {
                try
                {
                    string userNamePath = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Hinterland\TheLongDark\Survival";
                    saveFilePaths = Directory.GetFiles(userNamePath);
                }
                catch
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Could not find saves at " + @"C:\Users\" + Environment.UserName + @"\AppData\Local\Hinterland\TheLongDark\Survival");
                    Console.WriteLine("Create a survival save file and try again.");
                    Console.ResetColor();

                    Environment.Exit(1);
                    return;
                }
            }

            saveFilePaths = Array.FindAll(saveFilePaths, p => Path.GetFileName(p).StartsWith("sandbox", StringComparison.Ordinal));

            if (saveFilePaths.Length == 0)
            {
                Console.WriteLine($"[{DateTime.Now.ToString("u")}] No survival save files found; nothing to back up.");
                return;
            }

            bool anyBackedUp = false;

            foreach (string saveFilePath in saveFilePaths)
            {
                string fileName = Path.GetFileName(saveFilePath);

                string saveRoot = _settings.BackupsPath + @"\" + fileName;
                string? newestBackupPath = GetNewestBackupPath(saveRoot);

                if (newestBackupPath != null && SaveMatchesBackup(saveFilePath, newestBackupPath, fileName))
                    continue;

                string stamp = DateTime.UtcNow.ToString(BackupFormat, CultureInfo.InvariantCulture);

                string destinationPath = saveRoot + @"\" + stamp;
                Directory.CreateDirectory(destinationPath);

                string destinationFilePath = destinationPath + @"\" + fileName;

                CopyFile(saveFilePath, destinationFilePath);
                PruneBackups(saveRoot);

                Console.WriteLine($"[{DateTime.Now.ToString("u")}] Backup: " + destinationFilePath);
                anyBackedUp = true;
            }

            if (!anyBackedUp)
                Console.WriteLine($"[{DateTime.Now.ToString("u")}] No save changes; skipped backup.");
        }

        private static bool SaveMatchesBackup(string saveFilePath, string newestBackupPath, string fileName)
        {
            string backupFilePath = newestBackupPath + @"\" + fileName;

            if (!File.Exists(backupFilePath))
                return false;

            var source = new FileInfo(saveFilePath);
            var backup = new FileInfo(backupFilePath);
            return source.Length == backup.Length && source.LastWriteTimeUtc == backup.LastWriteTimeUtc;
        }

        private void PruneBackups(string saveRoot)
        {
            int max = Math.Max(1, _settings.BackupsAmount);

            var paths = GetPathsWithTimestamps(saveRoot);

            paths.Sort((a, b) => a.Utc.CompareTo(b.Utc));

            while (paths.Count > max)
            {
                string oldest = paths[0].Path;
                try
                {
                    Directory.Delete(oldest, true);
                }
                catch
                {
                }

                paths.RemoveAt(0);
            }
        }

        private static bool TryParseBackupDirectoryName(string name, out DateTime utc)
        {
            return DateTime.TryParseExact(
                name,
                BackupFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out utc);
        }

        private static string? GetNewestBackupPath(string saveRoot)
        {
            var paths = GetPathsWithTimestamps(saveRoot);

            if (paths.Count == 0)
                return null;

            return paths.OrderByDescending(d => d.Utc).ThenByDescending(d => d.Path, StringComparer.Ordinal).First().Path;
        }

        private static void CopyFile(string sourceFilePath, string destinationFilePath)
        {
            DateTime sourceWriteUtc = File.GetLastWriteTimeUtc(sourceFilePath);

            using (FileStream fileStream = File.Open(destinationFilePath, FileMode.Create))
            {
                byte[] array = File.ReadAllBytes(sourceFilePath);
                fileStream.Write(array, 0, array.Length);
            }

            File.SetLastWriteTimeUtc(destinationFilePath, sourceWriteUtc);
        }

        private static List<(string Path, DateTime Utc)> GetPathsWithTimestamps(string saveRoot)
        {
            var list = new List<(string Path, DateTime Utc)>();

            if (!Directory.Exists(saveRoot))
                return list;

            foreach (string dir in Directory.GetDirectories(saveRoot))
            {
                string name = Path.GetFileName(dir);
                if (TryParseBackupDirectoryName(name, out DateTime utc))
                    list.Add((dir, utc));
            }

            return list;
        }
    }
}
