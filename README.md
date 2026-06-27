# Image Converter MVC

ASP.NET Core MVC application that uploads an image, runs OCR, reconstructs detected rows/cells, and exports editable Word, Excel, and PDF files.

## Architecture

- `HomeController` handles MVC requests and file responses.
- `IImageConversionService` coordinates validation, OCR, export services, and ZIP bundling.
- `IImageInspector` validates supported image types and reads dimensions.
- `IOcrService` uses Tesseract OCR with English and Arabic language data.
- `IImageExportService` has independent implementations for Word, Excel, and PDF.
- Services are registered with dependency injection in `Program.cs`.

## Supported Inputs

- JPG / JPEG
- PNG
- GIF
- BMP
- Maximum upload size: 15 MB

## Export Behavior

- Word export creates an editable `.docx` table/text from OCR output.
- Excel export creates editable worksheet cells from OCR output.
- PDF export creates selectable text from OCR output.

OCR quality depends on image clarity, resolution, skew, table borders, and language. Clear scans or screenshots work best.

## Run

```powershell
dotnet run
```

Then open the displayed local URL in a browser.
