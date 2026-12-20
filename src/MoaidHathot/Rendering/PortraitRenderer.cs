using System.IO.Compression;

namespace MoaidHathot.Rendering;

internal sealed class PortraitRenderer
{
    private static readonly Lazy<RgbImage> Image = new(PortraitImage.Load);
    public void Draw(Canvas c, int x, int y, int columns, int rows, Theme theme, double time, bool ascii, Rgb paper)
    {
        c.Box(new Rect(x - 1, y - 1, columns + 2, rows + 2), Rgb.Lerp(paper, theme.Primary, 0.5), paper);
        // Keep native placement stable during theme fades. Block corners blend into the current card.
        var matte = c.NativeImages && !ascii ? Rgb.Hex(0x080C18) : paper;
        c.Image(new Rect(x, y, columns, rows), Image.Value, ImageFit.Contain, matte, columns * 0.13f);
        for (var col = 0; col < columns; col++)
        {
            var pulse = Math.Pow((Math.Sin(col * 0.15 - time * 0.55) + 1) * 0.5, 3);
            var color = Rgb.Lerp(theme.Primary, theme.Secondary, col / (double)columns);
            c.Set(x + col, y - 1, ascii ? '-' : '─', Rgb.Lerp(paper, color, 0.3 + pulse * 0.6));
        }
    }
}

internal static class PortraitImage
{
    public static RgbImage Load()
    {
        using var resource = typeof(PortraitImage).Assembly.GetManifestResourceStream("MoaidHathot.Portrait")
            ?? throw new InvalidOperationException("The embedded portrait is missing.");
        using var gzip = new GZipStream(resource, CompressionMode.Decompress);
        using var reader = new BinaryReader(gzip);
        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        if (width is < 1 or > 2048 || height is < 1 or > 2048) throw new InvalidDataException("Invalid portrait dimensions.");
        return new RgbImage(width, height, reader.ReadBytes(width * height * 3));
    }
}
