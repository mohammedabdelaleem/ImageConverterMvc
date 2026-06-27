namespace ImageConverterMvc.Models;

public sealed record RecognizedDocument(
    ImageMetadata Source,
    IReadOnlyList<RecognizedRow> Rows,
    string PlainText,
    double AverageConfidence)
{
    public bool HasTable => Rows.Count > 0 && Rows.Any(row => row.Cells.Count > 1);
}
