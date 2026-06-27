using ImageConverterMvc.Models;
using ImageConverterMvc.Services.Contracts;
using Tesseract;

namespace ImageConverterMvc.Services;

public sealed class TesseractOcrService : IOcrService
{
    private readonly IWebHostEnvironment _environment;

    public TesseractOcrService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public Task<RecognizedDocument> RecognizeAsync(
        ImageMetadata metadata,
        byte[] imageBytes,
        CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tessDataPath = Path.Combine(_environment.ContentRootPath, "tessdata");
            using var engine = new TesseractEngine(tessDataPath, "eng+ara", EngineMode.Default);
            using var image = Pix.LoadFromMemory(imageBytes);
            using var page = engine.Process(image, PageSegMode.Auto);

            var plainText = page.GetText()?.Trim() ?? string.Empty;
            var words = ExtractWords(page);
            var rows = BuildRows(words);
            var confidence = words.Count == 0 ? page.GetMeanConfidence() : words.Average(word => word.Confidence) / 100d;

            if (rows.Count == 0 && !string.IsNullOrWhiteSpace(plainText))
            {
                rows = plainText
                    .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => new RecognizedRow([new RecognizedCell(line.Trim())]))
                    .ToList();
            }

            if (rows.Count == 0)
            {
                throw new InvalidOperationException("OCR did not find editable text in this image. Try a clearer, higher-resolution table image.");
            }

            return new RecognizedDocument(metadata, rows, plainText, confidence);
        }, cancellationToken);
    }

    private static List<RecognizedWord> ExtractWords(Page page)
    {
        var words = new List<RecognizedWord>();
        using var iterator = page.GetIterator();
        iterator.Begin();

        do
        {
            var text = iterator.GetText(PageIteratorLevel.Word)?.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            if (!iterator.TryGetBoundingBox(PageIteratorLevel.Word, out var bounds))
            {
                continue;
            }

            words.Add(new RecognizedWord(
                text,
                bounds.X1,
                bounds.Y1,
                bounds.X2,
                bounds.Y2,
                iterator.GetConfidence(PageIteratorLevel.Word)));
        }
        while (iterator.Next(PageIteratorLevel.Word));

        return words;
    }

    private static List<RecognizedRow> BuildRows(IReadOnlyList<RecognizedWord> words)
    {
        if (words.Count == 0)
        {
            return [];
        }

        var medianHeight = words
            .Select(word => word.Height)
            .Where(height => height > 0)
            .Order()
            .ElementAt(Math.Max(0, words.Count / 2));
        var rowTolerance = Math.Max(10, medianHeight);
        var groupedRows = new List<List<RecognizedWord>>();

        foreach (var word in words.OrderBy(word => word.CenterY).ThenBy(word => word.Left))
        {
            var row = groupedRows.FirstOrDefault(existing => Math.Abs(existing.Average(item => item.CenterY) - word.CenterY) <= rowTolerance);
            if (row is null)
            {
                row = [];
                groupedRows.Add(row);
            }

            row.Add(word);
        }

        var globalMedianGap = GetMedianGap(words.OrderBy(word => word.Left).ToList());
        var rows = new List<RecognizedRow>();
        foreach (var rowWords in groupedRows.OrderBy(row => row.Average(word => word.CenterY)))
        {
            var ordered = rowWords.OrderBy(word => word.Left).ToList();
            var gapThreshold = Math.Max(globalMedianGap * 2.4, medianHeight * 1.8);
            var cells = new List<List<RecognizedWord>> { new() };
            RecognizedWord? previous = null;

            foreach (var word in ordered)
            {
                if (previous is not null)
                {
                    var gap = word.Left - previous.Right;
                    if (gap > gapThreshold)
                    {
                        cells.Add(new List<RecognizedWord>());
                    }
                }

                cells[^1].Add(word);
                previous = word;
            }

            var recognizedCells = cells
                .Where(cellWords => cellWords.Count > 0)
                .Select(cellWords => new RecognizedCell(string.Join(" ", cellWords.Select(word => word.Text))))
                .ToList();

            if (recognizedCells.Count > 0)
            {
                rows.Add(new RecognizedRow(recognizedCells));
            }
        }

        return NormalizeColumns(rows);
    }

    private static double GetMedianGap(IReadOnlyList<RecognizedWord> orderedWords)
    {
        var gaps = new List<int>();
        RecognizedWord? previous = null;
        foreach (var word in orderedWords)
        {
            if (previous is not null)
            {
                var gap = word.Left - previous.Right;
                if (gap > 0)
                {
                    gaps.Add(gap);
                }
            }

            previous = word;
        }

        if (gaps.Count == 0)
        {
            return 20;
        }

        gaps.Sort();
        return gaps[gaps.Count / 2];
    }

    private static List<RecognizedRow> NormalizeColumns(List<RecognizedRow> rows)
    {
        var columnCount = rows.Count == 0 ? 0 : rows.Max(row => row.Cells.Count);
        if (columnCount <= 1)
        {
            return rows;
        }

        return rows
            .Select(row =>
            {
                if (row.Cells.Count == columnCount)
                {
                    return row;
                }

                var cells = row.Cells.ToList();
                while (cells.Count < columnCount)
                {
                    cells.Add(new RecognizedCell(string.Empty));
                }

                return new RecognizedRow(cells);
            })
            .ToList();
    }
}
