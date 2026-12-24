using Api.Shared.Domain;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Options;

namespace Api.Shared.Storage;

public sealed class CloudinaryOptions
{
    public const string SectionName = "Cloudinary";
    public string CloudName { get; set; } = string.Empty;
    public string ApiKey    { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;
    public string Folder    { get; set; } = "paradise";
}

internal sealed class CloudinaryMediaStorageService : IMediaStorageService
{
    private readonly Cloudinary _cloudinary;
    private readonly string _rootFolder;

    public CloudinaryMediaStorageService(
        IOptions<CloudinaryOptions> options,
        ILogger<CloudinaryMediaStorageService> logger)
    {
        var cfg = options.Value;
        if (string.IsNullOrWhiteSpace(cfg.CloudName) ||
            string.IsNullOrWhiteSpace(cfg.ApiKey) ||
            string.IsNullOrWhiteSpace(cfg.ApiSecret))
        {
            logger.LogWarning(
                "Cloudinary credentials are not fully configured (CloudName/ApiKey/ApiSecret). Media uploads will fail until configured.");
        }

        var account = new Account(cfg.CloudName, cfg.ApiKey, cfg.ApiSecret);
        _cloudinary = new Cloudinary(account) { Api = { Secure = true } };
        _rootFolder = cfg.Folder;
    }

    public async Task<MediaUploadResult> UploadImageAsync(
        Stream fileStream,
        string fileName,
        string subfolder,
        CancellationToken cancellationToken = default)
    {
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, fileStream),
            Folder = $"{_rootFolder}/{subfolder}",
            Transformation = new Transformation().Quality("auto").FetchFormat("auto")
        };

        var result = await _cloudinary.UploadAsync(uploadParams, cancellationToken);

        if (result.Error is not null)
        {
            throw new BusinessRuleException(
                $"Cloudinary upload failed: {result.Error.Message}",
                "media_upload_failed");
        }

        return new MediaUploadResult(result.SecureUrl.ToString(), result.PublicId);
    }

    public async Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default)
    {
        var deleteParams = new DeletionParams(publicId);
        await _cloudinary.DestroyAsync(deleteParams);
    }
}
