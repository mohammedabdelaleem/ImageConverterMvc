namespace ImageConverterMvc.Models;

public sealed class ConversionViewModel
{
    public string[] SelectedFormats { get; set; } = ["Word", "Excel", "Pdf"];

    public string? ErrorMessage { get; set; }

    public string? SuccessMessage { get; set; }
}
