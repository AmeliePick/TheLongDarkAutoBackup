namespace TheLongDarkAutoBackup.Models
{
    public class Settings
    {
        public string BackupsPath { get; set; } = string.Empty;
        public int BackupsAmount { get; set; }
        public int AutoBackupMinutes { get; set; }
    }
}
