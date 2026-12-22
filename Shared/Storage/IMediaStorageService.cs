namespace Api.Shared.Storage;

public sealed record MediaUploadResult(string Url, string PublicId);

public interface IMediaStorageService
{
    Task<MediaUploadResult> UploadImageAsync(
        Stream fileStream,
        string fileName,
        string subfolder,
        CancellationToken cancellationToken = default);

    Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default);
}