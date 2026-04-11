namespace TheLongDarkAutoBackup.Models
{
    public class Settings
    {
        public bool IsEPGSOfficialGame { get; set; }
        public string GamePath { get; set; } = string.Empty;
        public string BackupsPath = string.Empty;
        public int BackupsAmount;
        public int AutoBackupTimer;
    }
}
