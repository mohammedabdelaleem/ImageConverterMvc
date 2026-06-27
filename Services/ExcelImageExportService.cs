using System.IO.Compression;
using System.Text;
using ImageConverterMvc.Models;
using ImageConverterMvc.Services.Contracts;

namespace ImageConverterMvc.Services;

public sealed class ExcelImageExportService : IImageExportService
{
    public ExportFormat Format => ExportFormat.Excel;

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
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """);

            OpenXmlPackageWriter.AddTextEntry(archive, "_rels/.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);

            OpenXmlPackageWriter.AddTextEntry(archive, "xl/_rels/workbook.xml.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                </Relationships>
                """);

            OpenXmlPackageWriter.AddTextEntry(archive, "xl/workbook.xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets><sheet name="Editable OCR" sheetId="1" r:id="rId1"/></sheets>
                </workbook>
                """);

            OpenXmlPackageWriter.AddTextEntry(archive, "xl/worksheets/sheet1.xml", BuildSheetXml(document));
        }

        return Task.FromResult(new ExportedFile(
            $"{SafeStem(document.Source.OriginalFileName)}-editable.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            output.ToArray()));
    }

    private static string BuildSheetXml(RecognizedDocument document)
    {
        var sheet = new StringBuilder();
        sheet.AppendLine("""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
              <cols>
            """);

        var columnCount = Math.Max(1, document.Rows.Max(row => row.Cells.Count));
        for (var column = 1; column <= columnCount; column++)
        {
            sheet.AppendLine($"""<col min="{column}" max="{column}" width="24" customWidth="1"/>""");
        }

        sheet.AppendLine("</cols><sheetData>");
        var rowIndex = 1;
        foreach (var row in document.Rows)
        {
            sheet.Append($"""<row r="{rowIndex}">""");
            for (var columnIndex = 0; columnIndex < row.Cells.Count; columnIndex++)
            {
                var reference = $"{ColumnName(columnIndex + 1)}{rowIndex}";
                sheet.Append($"""<c r="{reference}" t="inlineStr"><is><t xml:space="preserve">{OpenXmlPackageWriter.Xml(row.Cells[columnIndex].Text)}</t></is></c>""");
            }

            sheet.AppendLine("</row>");
            rowIndex++;
        }

        sheet.AppendLine("</sheetData></worksheet>");
        return sheet.ToString();
    }

    private static string ColumnName(int index)
    {
        var name = string.Empty;
        while (index > 0)
        {
            index--;
            name = (char)('A' + (index % 26)) + name;
            index /= 26;
        }

        return name;
    }

    private static string SafeStem(string fileName) =>
        string.Join("_", Path.GetFileNameWithoutExtension(fileName).Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
}
