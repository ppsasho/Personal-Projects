namespace BackupAgent.Worker.Options
{
    public class BackupJobOptions
    {
        public string SourceFilePath { get; set; } = string.Empty;
        public string LocalBackupRoot { get; set; } = string.Empty;
        public string UploadUrl { get; set; } = string.Empty;
        public string? ClientName { get; set; }
        public int FridayHour { get; set; } = 18;
        public int FridayMinute { get; set; } = 0;
    }
}