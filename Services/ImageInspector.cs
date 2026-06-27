using ImageConverterMvc.Models;
using ImageConverterMvc.Services.Contracts;

namespace ImageConverterMvc.Services;

public sealed class ImageInspector : IImageInspector
{
    private const long MaxBytes = 15 * 1024 * 1024;
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".gif",
        ".bmp"
    };

    public async Task<ImageMetadata> InspectAsync(IFormFile image, CancellationToken cancellationToken)
    {
        if (image.Length == 0)
        {
            throw new InvalidOperationException("Please choose an image file.");
        }

        if (image.Length > MaxBytes)
        {
            throw new InvalidOperationException("The image is too large. The current limit is 15 MB.");
        }

        var extension = Path.GetExtension(image.FileName);
        if (!SupportedExtensions.Contains(extension))
        {
            throw new InvalidOperationException("Supported images: JPG, PNG, GIF, and BMP.");
        }

        await using var stream = image.OpenReadStream();
        var header = new byte[Math.Min(image.Length, 4096)];
        var read = await stream.ReadAsync(header, cancellationToken);
        var dimensions = TryReadDimensions(header.AsSpan(0, read), out var width, out var height);
        if (!dimensions)
        {
            throw new InvalidOperationException("The file extension looks valid, but the image header could not be read.");
        }

        return new ImageMetadata(
            Path.GetFileName(image.FileName),
            NormalizeContentType(extension),
            extension.ToLowerInvariant(),
            image.Length,
            width,
            height);
    }

    private static string NormalizeContentType(string extension) => extension.ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".bmp" => "image/bmp",
        _ => "application/octet-stream"
    };

    private static bool TryReadDimensions(ReadOnlySpan<byte> bytes, out int width, out int height)
    {
        width = 0;
        height = 0;

        ReadOnlySpan<byte> pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (bytes.Length >= 24 && bytes[..8].SequenceEqual(pngSignature))
        {
            width = ReadBigEndianInt32(bytes[16..20]);
            height = ReadBigEndianInt32(bytes[20..24]);
            return width > 0 && height > 0;
        }

        if (bytes.Length >= 10 && bytes[..3].SequenceEqual("GIF"u8))
        {
            width = bytes[6] | (bytes[7] << 8);
            height = bytes[8] | (bytes[9] << 8);
            return width > 0 && height > 0;
        }

        if (bytes.Length >= 26 && bytes[0] == 'B' && bytes[1] == 'M')
        {
            width = BitConverter.ToInt32(bytes[18..22]);
            height = Math.Abs(BitConverter.ToInt32(bytes[22..26]));
            return width > 0 && height > 0;
        }

        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xD8)
        {
            var offset = 2;
            while (offset + 9 < bytes.Length)
            {
                if (bytes[offset] != 0xFF)
                {
                    offset++;
                    continue;
                }

                var marker = bytes[offset + 1];
                if (marker is >= 0xC0 and <= 0xC3 or >= 0xC5 and <= 0xC7 or >= 0xC9 and <= 0xCB or >= 0xCD and <= 0xCF)
                {
                    height = (bytes[offset + 5] << 8) + bytes[offset + 6];
                    width = (bytes[offset + 7] << 8) + bytes[offset + 8];
                    return width > 0 && height > 0;
                }

                if (offset + 3 >= bytes.Length)
                {
                    break;
                }

                var length = (bytes[offset + 2] << 8) + bytes[offset + 3];
                if (length < 2)
                {
                    break;
                }

                offset += 2 + length;
            }
        }

        return false;
    }

    private static int ReadBigEndianInt32(ReadOnlySpan<byte> bytes) =>
        (bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3];
}
