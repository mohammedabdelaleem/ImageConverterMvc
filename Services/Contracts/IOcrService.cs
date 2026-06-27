using ImageConverterMvc.Models;

namespace ImageConverterMvc.Services.Contracts;

public interface IOcrService
{
    Task<RecognizedDocument> RecognizeAsync(
        ImageMetadata metadata,
        byte[] imageBytes,
        CancellationToken cancellationToken);
}
