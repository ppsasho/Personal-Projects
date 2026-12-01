
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using BackupAgent.Worker.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace BackupAgent.Worker.Services
{
    public interface IBackupService
    {
        Task ExecuteBackupAsync(CancellationToken cancellationToken = default);
    }

    public class BackupService : IBackupService
    {
        private readonly BackupJobOptions _options;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<BackupService> _logger;

        public BackupService(
            IOptions<BackupJobOptions> options,
            IHttpClientFactory httpClientFactory,
            IHostEnvironment environment,
            ILogger<BackupService> logger)
        {
            _options = options.Value;
            _httpClientFactory = httpClientFactory;
            _environment = environment;
            _logger = logger;
        }

        public async Task ExecuteBackupAsync(CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.SourceFilePath))
            {
                throw new InvalidOperationException("SourceFilePath is not configured.");
            }

            if (!File.Exists(_options.SourceFilePath))
            {
                if (_environment.IsDevelopment())
                {
                    var sourceDir = Path.GetDirectoryName(_options.SourceFilePath);

                    if (!string.IsNullOrWhiteSpace(sourceDir))
                    {
                        Directory.CreateDirectory(sourceDir);
                    }

                    await File.WriteAllTextAsync(
                        _options.SourceFilePath,
                        "Sample backup test data",
                        cancellationToken);

                    _logger.LogWarning(
                        "Created development placeholder source file at '{SourceFilePath}'",
                        _options.SourceFilePath);
                }
                else
                {
                    throw new FileNotFoundException(
                        "Source database file not found.",
                        _options.SourceFilePath);
                }
            }

            if (string.IsNullOrWhiteSpace(_options.LocalBackupRoot))
            {
                throw new InvalidOperationException("LocalBackupRoot is not configured.");
            }

            if (string.IsNullOrWhiteSpace(_options.UploadUrl))
            {
                throw new InvalidOperationException("UploadUrl is not configured.");
            }

            DateTime now = DateTime.Now;
            string yearFolder = now.ToString("yyyy");
            string dateFolder = now.ToString("yyMMdd");

            string targetDirectory = Path.Combine(_options.LocalBackupRoot, yearFolder, dateFolder);
            Directory.CreateDirectory(targetDirectory);

            string fileName = Path.GetFileName(_options.SourceFilePath);
            string baseNameWithoutExt = Path.GetFileNameWithoutExtension(fileName);

            string copiedFilePath = Path.Combine(targetDirectory, fileName);
            string zipFilePath = Path.Combine(targetDirectory, $"{baseNameWithoutExt}_{dateFolder}.zip");

            await CopyFileSharedAsync(_options.SourceFilePath, copiedFilePath, cancellationToken);
            _logger.LogInformation("Copied source file to '{CopiedFilePath}'", copiedFilePath);

            if (File.Exists(zipFilePath))
            {
                File.Delete(zipFilePath);
            }

            using (ZipArchive archive = ZipFile.Open(zipFilePath, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(copiedFilePath, fileName);
            }

            _logger.LogInformation("Created backup archive '{ZipFilePath}'", zipFilePath);

            using HttpClient httpClient = _httpClientFactory.CreateClient();
            using var multipartContent = new MultipartFormDataContent();

            await using var zipStream = new FileStream(
                zipFilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);

            using var fileContent = new StreamContent(zipStream);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/zip");

            multipartContent.Add(fileContent, name: "BackupFile", fileName: Path.GetFileName(zipFilePath));
            multipartContent.Add(new StringContent(dateFolder), name: "BackupDateFolder");

            if (!string.IsNullOrWhiteSpace(_options.ClientName))
            {
                multipartContent.Add(new StringContent(_options.ClientName), name: "ClientName");
            }

            HttpResponseMessage response = await httpClient.PostAsync(
                _options.UploadUrl,
                multipartContent,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            _logger.LogInformation(
                "Uploaded '{ZipFileName}' to '{UploadUrl}' (Status: {StatusCode})",
                Path.GetFileName(zipFilePath),
                _options.UploadUrl,
                (int)response.StatusCode);
        }

        private static async Task CopyFileSharedAsync(
            string sourcePath,
            string destinationPath,
            CancellationToken cancellationToken)
        {
            await using var sourceStream = new FileStream(
                sourcePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                bufferSize: 81920,
                useAsync: true);

            await using var destinationStream = new FileStream(
                destinationPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);

            await sourceStream.CopyToAsync(destinationStream, cancellationToken);
        }
    }
}
