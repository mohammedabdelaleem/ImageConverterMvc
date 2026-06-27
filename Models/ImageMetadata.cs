namespace ImageConverterMvc.Models;

public sealed record ImageMetadata(
    string OriginalFileName,
    string ContentType,
    string Extension,
    long SizeInBytes,
    int Width,
    int Height);
