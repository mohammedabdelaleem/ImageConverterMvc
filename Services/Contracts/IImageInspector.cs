using ImageConverterMvc.Models;

namespace ImageConverterMvc.Services.Contracts;

public interface IImageInspector
{
    Task<ImageMetadata> InspectAsync(IFormFile image, CancellationToken cancellationToken);
}
