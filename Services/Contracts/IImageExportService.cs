using ImageConverterMvc.Models;

namespace ImageConverterMvc.Services.Contracts;

public interface IImageExportService
{
    ExportFormat Format { get; }

    Task<ExportedFile> ExportAsync(RecognizedDocument document, CancellationToken cancellationToken);
}
