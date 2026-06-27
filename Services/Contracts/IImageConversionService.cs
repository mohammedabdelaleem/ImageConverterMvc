using ImageConverterMvc.Models;

namespace ImageConverterMvc.Services.Contracts;

public interface IImageConversionService
{
    Task<ExportedFile> ConvertAsync(
        IFormFile image,
        IReadOnlyCollection<ExportFormat> requestedFormats,
        CancellationToken cancellationToken);
}
