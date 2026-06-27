namespace ImageConverterMvc.Models;

public sealed record ExportedFile(
    string FileName,
    string ContentType,
    byte[] Content);
