using System.IO.Compression;
using ImageConverterMvc.Models;
using ImageConverterMvc.Services.Contracts;

namespace ImageConverterMvc.Services;

public sealed class ImageConversionService : IImageConversionService
{
    private readonly IImageInspector _inspector;
    private readonly IOcrService _ocrService;
    private readonly IReadOnlyDictionary<ExportFormat, IImageExportService> _exporters;

    public ImageConversionService(
        IImageInspector inspector,
        IOcrService ocrService,
        IEnumerable<IImageExportService> exporters)
    {
        _inspector = inspector;
        _ocrService = ocrService;
        _exporters = exporters.ToDictionary(exporter => exporter.Format);
    }

    public async Task<ExportedFile> ConvertAsync(
        IFormFile image,
        IReadOnlyCollection<ExportFormat> requestedFormats,
        CancellationToken cancellationToken)
    {
        if (requestedFormats.Count == 0)
        {
            throw new InvalidOperationException("Choose at least one export format.");
        }

        var metadata = await _inspector.InspectAsync(image, cancellationToken);
        byte[] imageBytes;
        await using (var input = image.OpenReadStream())
        await using (var memory = new MemoryStream())
        {
            await input.CopyToAsync(memory, cancellationToken);
            imageBytes = memory.ToArray();
        }
        var document = await _ocrService.RecognizeAsync(metadata, imageBytes, cancellationToken);

        var files = new List<ExportedFile>();
        foreach (var format in requestedFormats.Distinct())
        {
            if (!_exporters.TryGetValue(format, out var exporter))
            {
                continue;
            }

            files.Add(await exporter.ExportAsync(document, cancellationToken));
        }

        return files.Count == 1 ? files[0] : Bundle(metadata, files);
    }

    private static ExportedFile Bundle(ImageMetadata metadata, IReadOnlyCollection<ExportedFile> files)
    {
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                var entry = archive.CreateEntry(file.FileName, CompressionLevel.Optimal);
                using var stream = entry.Open();
                stream.Write(file.Content);
            }
        }

        return new ExportedFile(
            $"{SafeStem(metadata.OriginalFileName)}-exports.zip",
            "application/zip",
            output.ToArray());
    }

    private static string SafeStem(string fileName) =>
        string.Join("_", Path.GetFileNameWithoutExtension(fileName).Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
}
