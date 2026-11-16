
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace CST8359_Assignment1.Services
{
    public class BlobStorageService
    {
        private readonly BlobContainerClient _container;

        public BlobStorageService(IConfiguration configuration)
        {
            string connectionString =
                configuration.GetConnectionString("AzureStorage")
                ?? throw new InvalidOperationException(
                    "Azure Storage connection string is missing.");

            _container = new BlobContainerClient(
                connectionString, "event-images");
        }

        public async Task<string> UploadAsync(IFormFile file)
        {
            if (file.Length == 0 || file.Length > 5 * 1024 * 1024)
                throw new ArgumentException(
                    "Image must be between 1 byte and 5 MB.");

            string extension =
                Path.GetExtension(file.FileName).ToLowerInvariant();

            string[] allowed = { ".jpg", ".jpeg", ".png", ".webp" };

            if (!allowed.Contains(extension))
                throw new ArgumentException(
                    "Only JPG, PNG and WebP images are allowed.");

            var signatures = new Dictionary<string, byte[][]>
            {
                [".jpg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
                [".jpeg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
                [".png"] = new[] {
                    new byte[] { 0x89, 0x50, 0x4E, 0x47,
                                 0x0D, 0x0A, 0x1A, 0x0A }
                },
                [".webp"] = new[] {
                    System.Text.Encoding.ASCII.GetBytes("RIFF")
                }
            };

            await using var stream = file.OpenReadStream();

            byte[] header = new byte[12];
            int read = await stream.ReadAsync(header);

            bool valid = signatures[extension].Any(
                signature => read >= signature.Length &&
                header.Take(signature.Length).SequenceEqual(signature));

            if (extension == ".webp")
            {
                valid = valid && read >= 12 &&
                    System.Text.Encoding.ASCII.GetString(
                        header, 8, 4) == "WEBP";
            }

            if (!valid)
                throw new ArgumentException("Invalid image file.");

            stream.Position = 0;

            await _container.CreateIfNotExistsAsync();

            string blobName = Guid.NewGuid() + extension;
            BlobClient blob = _container.GetBlobClient(blobName);

            string contentType = extension switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };

            await blob.UploadAsync(stream, new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = contentType
                }
            });

            return blob.Uri.ToString();
        }
    }
}
