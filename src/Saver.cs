using System.Diagnostics;
using TheLongDarkAutoBackup.Models;

namespace TheLongDarkAutoBackup
{
    public class Saver
    {
        private Settings _settings;
        private Process? _gameProcess;

        public Saver()
        {
            _settings = SettingsService.GetSettingsFile();

            if (!Directory.Exists(_settings.BackupsPath))
                Directory.CreateDirectory(_settings.BackupsPath);
        }

        public async void Start()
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

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Auto backup was hooked to the game, save files will be backed up every {_settings.AutoBackupTimer} minutes.");
            Console.ResetColor();

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(_settings.AutoBackupTimer));

            while (await timer.WaitForNextTickAsync())
                BackupFile();
        }

        /* public void Main()
         {
             Process gameProcess = new Process();
             ConsoleColor bgColor = Console.BackgroundColor;

             gameProcess.Exited += (object sender, EventArgs e) =>
             {
                 BackupFile();
             };


             while (!gameProcess.HasExited)
             {
                 BackupFile();

                 int wakeUpTime = (DateTime.Now.Minute + _settings.AutoBackupTimer) % 60;
                 while (DateTime.Now.Minute < wakeUpTime && !gameProcess.HasExited)
                 {
                     System.Threading.Thread.Sleep(1000);
                 }
             }
         }
 */
        private void FileCopy(string pathToSourceFile, string pathToDestinationFile)
        {
            FileStream fileStream = File.Open(pathToDestinationFile, FileMode.Create);

            byte[] array = File.ReadAllBytes(pathToSourceFile);
            fileStream.Write(array, 0, array.Length);
            fileStream.Close();
        }

        private string GetBackupFilePathBy(string sourceFilePath)
        {
            string backupFileName = "";
            for (int i = sourceFilePath.Length - 1; ; --i)
            {
                backupFileName += sourceFilePath[i];

                if (i - 1 >= 0 && sourceFilePath[i - 1] == '\\')
                    break;
            }

            char[] charArray = backupFileName.ToCharArray();
            Array.Reverse(charArray);
            backupFileName = _settings.BackupsPath + @"/" + new string(charArray);

            return backupFileName;
        }

        private void BackupFile()
        {
            string[]? savesFiles = null;
            try
            {
                string userProfilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                savesFiles = Directory.GetFiles(userProfilePath + @"\AppData\Local\Hinterland\TheLongDark");
            }
            catch
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Could not find saves at " + Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                Console.ResetColor();
                Console.WriteLine("Trying another path...");
            }

            if (savesFiles == null)
            {
                try
                {
                    string userNamePath = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Hinterland\TheLongDark";
                    savesFiles = Directory.GetFiles(userNamePath);
                }
                catch
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Could not find saves at " + Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                    Console.WriteLine("Start the game first and try again");
                    Console.ResetColor();
                    Environment.Exit(1);
                }
            }
        }
    }
}
