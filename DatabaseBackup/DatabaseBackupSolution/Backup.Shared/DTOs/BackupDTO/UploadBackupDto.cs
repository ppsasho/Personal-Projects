using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Backup.Shared.DTOs.BackupDTO
{
    public class UploadBackupDto
    {
        [Required]
        public IFormFile BackupFile { get; set; } = default!;
        public string? ClientName { get; set; }
        public string? BackupDateFolder { get; set; } // `261127` (YYMMDD)
    }
}