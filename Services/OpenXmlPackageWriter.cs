using System.IO.Compression;
using System.Security;
using System.Text;

namespace ImageConverterMvc.Services;

internal static class OpenXmlPackageWriter
{
    public static void AddTextEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    public static void AddBinaryEntry(ZipArchive archive, string path, byte[] content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        stream.Write(content);
    }

    public static string Xml(string value) => SecurityElement.Escape(value) ?? string.Empty;
}
