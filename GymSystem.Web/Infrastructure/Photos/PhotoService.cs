using Microsoft.Extensions.Logging;

namespace GymSystem.Web.Infrastructure.Photos
{
    public class PhotoService : IPhotoService
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<PhotoService> _logger;

        private const long MaxFileSizeBytes = 2 * 1024 * 1024;

        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

        public PhotoService(IWebHostEnvironment env, ILogger<PhotoService> logger)
        {
            _env = env;
            _logger = logger;
        }

        public async Task<string> SaveAsync(IFormFile file, string folder)
        {
            string extension;
            try
            {
                ValidateFile(file);
                extension = await DetectImageExtensionAsync(file);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    "Photo upload rejected: {Reason} (FileName: {FileName}, ContentType: {ContentType}, SizeBytes: {SizeBytes})",
                    ex.Message,
                    file.FileName,
                    file.ContentType,
                    file.Length);
                throw;
            }

            var uploadFolder = Path.Combine(_env.WebRootPath, folder);
            Directory.CreateDirectory(uploadFolder);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var fullPath = Path.Combine(uploadFolder, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"{folder}/{fileName}";
        }

        public void Delete(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            var webRoot = Path.GetFullPath(_env.WebRootPath);
            var fullPath = Path.GetFullPath(Path.Combine(webRoot, relativePath));

            // Never delete anything outside of wwwroot (guards against path traversal).
            var webRootWithSeparator = webRoot.EndsWith(Path.DirectorySeparatorChar)
                ? webRoot
                : webRoot + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(webRootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Blocked photo deletion outside wwwroot for path {RelativePath}", relativePath);
                return;
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        private static void ValidateFile(IFormFile file)
        {
            if (file.Length <= 0)
            {
                throw new InvalidOperationException("The uploaded file is empty.");
            }

            if (file.Length > MaxFileSizeBytes)
            {
                throw new InvalidOperationException("Photo must be under 2 MB.");
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException("Only .jpg, .jpeg, .png, and .webp files are allowed.");
            }
        }

        /// <summary>
        /// Verifies the real file signature (magic bytes) instead of trusting the file extension
        /// and returns the canonical extension for the detected image type.
        /// </summary>
        private static async Task<string> DetectImageExtensionAsync(IFormFile file)
        {
            var header = new byte[12];
            await using (var stream = file.OpenReadStream())
            {
                var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));
                if (bytesRead < header.Length)
                {
                    throw new InvalidOperationException("The uploaded file is not a valid image.");
                }
            }

            // JPEG: FF D8 FF
            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                return ".jpg";
            }

            // PNG: 89 50 4E 47 0D 0A 1A 0A
            if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            {
                return ".png";
            }

            // WebP: "RIFF" .... "WEBP"
            if (header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
                header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P')
            {
                return ".webp";
            }

            throw new InvalidOperationException("The uploaded file is not a valid JPG, PNG, or WebP image.");
        }
    }
}
