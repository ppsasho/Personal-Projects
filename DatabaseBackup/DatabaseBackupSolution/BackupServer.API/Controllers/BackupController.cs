using Backup.Shared.DTOs.BackupDTO;
using Microsoft.AspNetCore.Mvc;

namespace BackupServer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BackupController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<BackupController> _logger;

        public BackupController(IConfiguration configuration, ILogger<BackupController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("upload")]
        
        [RequestSizeLimit(524_288_000)]  // Set Limit for file size (currently 500MB)

        [RequestFormLimits(MultipartBodyLengthLimit = 524_288_000)]
        public async Task<IActionResult> Upload([FromForm] UploadBackupDto uploadBackupDto, CancellationToken cancellationToken)
        {
            if (uploadBackupDto?.BackupFile == null || uploadBackupDto.BackupFile.Length == 0)
            {
                return BadRequest("No backup file was provided.");
            }

            if (!Path.GetExtension(uploadBackupDto.BackupFile.FileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Only .zip files are supported.");
            }

            var rootPath = _configuration["BackupStorage:RootPath"] ?? @"C:\Backups\Uploaded";
            var safeFileName = Path.GetFileName(uploadBackupDto.BackupFile.FileName);

            var targetFolder = rootPath;
            if (!string.IsNullOrWhiteSpace(uploadBackupDto.ClientName))
            {
                var safeClient = string.Concat(uploadBackupDto.ClientName.Split(Path.GetInvalidFileNameChars())).Trim();
                if (!string.IsNullOrWhiteSpace(safeClient))
                {
                    targetFolder = Path.Combine(targetFolder, safeClient);
                }
            }

            if (!string.IsNullOrWhiteSpace(uploadBackupDto.BackupDateFolder))
            {
                var safeDate = string.Concat(uploadBackupDto.BackupDateFolder.Split(Path.GetInvalidFileNameChars())).Trim();
                if (!string.IsNullOrWhiteSpace(safeDate))
                {
                    targetFolder = Path.Combine(targetFolder, safeDate);
                }
            }

            Directory.CreateDirectory(targetFolder);
            var destinationPath = Path.Combine(targetFolder, safeFileName);

            await using var targetStream = new FileStream(
                destinationPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);

            await uploadBackupDto.BackupFile.CopyToAsync(targetStream, cancellationToken);

            _logger.LogInformation(
                "Saved backup '{FileName}' ({SizeBytes} bytes) to '{DestinationPath}'",
                safeFileName,
                uploadBackupDto.BackupFile.Length,
                destinationPath);

            return Ok(new
            {
                Message = "Backup uploaded successfully.",
                FileName = safeFileName,
                SizeBytes = uploadBackupDto.BackupFile.Length,
                SavedPath = destinationPath,
                UploadedAtUtc = DateTime.UtcNow
            });
        }
    }
}