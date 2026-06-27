using System.Globalization;
using System.Text;
using ImageConverterMvc.Models;
using ImageConverterMvc.Services.Contracts;

namespace ImageConverterMvc.Services;

public sealed class PdfImageExportService : IImageExportService
{
    public ExportFormat Format => ExportFormat.Pdf;

    public Task<ExportedFile> ExportAsync(RecognizedDocument document, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ExportedFile(
            $"{SafeStem(document.Source.OriginalFileName)}-editable.pdf",
            "application/pdf",
            BuildTextPdf(document)));
    }

    private static byte[] BuildTextPdf(RecognizedDocument document)
    {
        var lines = document.Rows
            .Select(row => string.Join(" | ", row.Cells.Select(cell => cell.Text)))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Take(38)
            .ToList();

        var body = new StringBuilder();
        body.AppendLine("BT");
        body.AppendLine("/F1 16 Tf");
        body.AppendLine("54 738 Td");
        body.AppendLine("(Editable OCR Export) Tj");
        body.AppendLine("/F1 9 Tf");
        body.AppendLine("0 -20 Td");
        body.AppendLine($"(Source: {EscapePdf(ToPdfAscii(document.Source.OriginalFileName))}) Tj");
        body.AppendLine("0 -14 Td");
        body.AppendLine($"(OCR confidence: {document.AverageConfidence.ToString("P1", CultureInfo.InvariantCulture)}) Tj");
        body.AppendLine("0 -22 Td");

        foreach (var line in lines)
        {
            body.AppendLine($"({EscapePdf(ToPdfAscii(line))}) Tj");
            body.AppendLine("0 -14 Td");
        }

        body.AppendLine("ET");

        var objects = new List<byte[]>
        {
            Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"),
            Encoding.ASCII.GetBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
            Encoding.ASCII.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>"),
            Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"),
            WrapStream($"<< /Length {Encoding.ASCII.GetByteCount(body.ToString())} >>", Encoding.ASCII.GetBytes(body.ToString()))
        };

        return WritePdf(objects);
    }

    private static byte[] WritePdf(IReadOnlyList<byte[]> objects)
    {
        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output, Encoding.ASCII, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n%\u00E2\u00E3\u00CF\u00D3\n"));
        var offsets = new List<long> { 0 };

        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            writer.Write(Encoding.ASCII.GetBytes($"{i + 1} 0 obj\n"));
            writer.Write(objects[i]);
            writer.Write(Encoding.ASCII.GetBytes("\nendobj\n"));
        }

        var xrefOffset = output.Position;
        writer.Write(Encoding.ASCII.GetBytes($"xref\n0 {objects.Count + 1}\n"));
        writer.Write(Encoding.ASCII.GetBytes("0000000000 65535 f \n"));
        foreach (var offset in offsets.Skip(1))
        {
            writer.Write(Encoding.ASCII.GetBytes($"{offset:0000000000} 00000 n \n"));
        }

        writer.Write(Encoding.ASCII.GetBytes($"""
            trailer
            << /Size {objects.Count + 1} /Root 1 0 R >>
            startxref
            {xrefOffset}
            %%EOF
            """));
        writer.Flush();
        return output.ToArray();
    }

    private static byte[] WrapStream(string dictionary, byte[] stream)
    {
        using var output = new MemoryStream();
        output.Write(Encoding.ASCII.GetBytes(dictionary));
        output.Write(Encoding.ASCII.GetBytes("\nstream\n"));
        output.Write(stream);
        output.Write(Encoding.ASCII.GetBytes("\nendstream"));
        return output.ToArray();
    }

    private static string ToPdfAscii(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            builder.Append(ch <= 127 ? ch : '?');
        }

        return builder.ToString();
    }

    private static string EscapePdf(string value) =>
        value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    private static string SafeStem(string fileName) =>
        string.Join("_", Path.GetFileNameWithoutExtension(fileName).Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
}
