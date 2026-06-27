namespace ImageConverterMvc.Models;

public sealed record RecognizedWord(
    string Text,
    int Left,
    int Top,
    int Right,
    int Bottom,
    float Confidence)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public int CenterY => Top + (Height / 2);
}
