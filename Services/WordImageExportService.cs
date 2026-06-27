using System.Globalization;
using System.IO.Compression;
using System.Text;
using ImageConverterMvc.Models;
using ImageConverterMvc.Services.Contracts;

namespace ImageConverterMvc.Services;

public sealed class WordImageExportService : IImageExportService
{
    public ExportFormat Format => ExportFormat.Word;

    public Task<ExportedFile> ExportAsync(RecognizedDocument document, CancellationToken cancellationToken)
    {
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            OpenXmlPackageWriter.AddTextEntry(archive, "[Content_Types].xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
                </Types>
                """);

            OpenXmlPackageWriter.AddTextEntry(archive, "_rels/.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
                </Relationships>
                """);

            OpenXmlPackageWriter.AddTextEntry(archive, "word/document.xml", BuildDocumentXml(document));
        }

        return Task.FromResult(new ExportedFile(
            $"{SafeStem(document.Source.OriginalFileName)}-editable.docx",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            output.ToArray()));
    }

    private static string BuildDocumentXml(RecognizedDocument document)
    {
        var body = new StringBuilder();
        body.AppendLine("""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
              <w:body>
                <w:p>
                  <w:pPr><w:jc w:val="center"/></w:pPr>
                  <w:r><w:rPr><w:b/><w:sz w:val="32"/></w:rPr><w:t>Editable OCR Export</w:t></w:r>
                </w:p>
            """);

        AddParagraph(body, $"Source: {document.Source.OriginalFileName}");
        AddParagraph(body, $"OCR confidence: {document.AverageConfidence.ToString("P1", CultureInfo.InvariantCulture)}");

        if (document.HasTable)
        {
            AddTable(body, document.Rows);
        }
        else
        {
            foreach (var row in document.Rows)
            {
                AddParagraph(body, row.Cells.FirstOrDefault()?.Text ?? string.Empty);
            }
        }

        body.AppendLine("""
                <w:sectPr>
                  <w:pgSz w:w="12240" w:h="15840"/>
                  <w:pgMar w:top="720" w:right="720" w:bottom="720" w:left="720" w:header="360" w:footer="360" w:gutter="0"/>
                </w:sectPr>
              </w:body>
            </w:document>
            """);
        return body.ToString();
    }

    private static void AddParagraph(StringBuilder body, string text)
    {
        body.Append("<w:p><w:r><w:t xml:space=\"preserve\">");
        body.Append(OpenXmlPackageWriter.Xml(text));
        body.AppendLine("</w:t></w:r></w:p>");
    }

    private static void AddTable(StringBuilder body, IReadOnlyList<RecognizedRow> rows)
    {
        var columnCount = rows.Max(row => row.Cells.Count);
        var columnWidth = Math.Max(900, 9360 / Math.Max(1, columnCount));
        body.AppendLine("""
            <w:tbl>
              <w:tblPr>
                <w:tblW w:w="9360" w:type="dxa"/>
                <w:tblBorders>
                  <w:top w:val="single" w:sz="8" w:space="0" w:color="000000"/>
                  <w:left w:val="single" w:sz="8" w:space="0" w:color="000000"/>
                  <w:bottom w:val="single" w:sz="8" w:space="0" w:color="000000"/>
                  <w:right w:val="single" w:sz="8" w:space="0" w:color="000000"/>
                  <w:insideH w:val="single" w:sz="8" w:space="0" w:color="000000"/>
                  <w:insideV w:val="single" w:sz="8" w:space="0" w:color="000000"/>
                </w:tblBorders>
              </w:tblPr>
            """);
        body.AppendLine("<w:tblGrid>");
        for (var index = 0; index < columnCount; index++)
        {
            body.AppendLine($"""<w:gridCol w:w="{columnWidth}"/>""");
        }
        body.AppendLine("</w:tblGrid>");

        foreach (var row in rows)
        {
            body.AppendLine("<w:tr>");
            foreach (var cell in row.Cells)
            {
                body.Append($"""
                    <w:tc>
                      <w:tcPr><w:tcW w:w="{columnWidth}" w:type="dxa"/><w:vAlign w:val="center"/></w:tcPr>
                      <w:p><w:r><w:t xml:space="preserve">
                    """);
                body.Append(OpenXmlPackageWriter.Xml(cell.Text));
                body.AppendLine("</w:t></w:r></w:p></w:tc>");
            }
            body.AppendLine("</w:tr>");
        }

        body.AppendLine("</w:tbl>");
    }

    private static string SafeStem(string fileName) =>
        string.Join("_", Path.GetFileNameWithoutExtension(fileName).Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
}
