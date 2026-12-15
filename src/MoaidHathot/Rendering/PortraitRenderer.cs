using System.IO.Compression;
using System.Numerics;

namespace MoaidHathot.Rendering;

internal sealed class PortraitRenderer
{
    private static readonly Lazy<PortraitImage> Image = new(PortraitImage.Load);
    private (int Columns, int Rows, bool Ascii, Rgb Paper) cacheKey;
    private Cell[]? cached;

    public void Draw(Canvas canvas, int x, int y, int columns, int rows, Theme theme, double time, bool ascii, Rgb paper)
    {
        if (canvas.NativePortrait && !ascii)
        {
            canvas.Box(x - 1, y - 1, columns + 2, rows + 2,
                Rgb.Lerp(paper, theme.Primary, 0.5), paper, ascii);
            // A stable neutral matte avoids retransmitting the photograph during
            // palette fades. The native image is composited after the cell diff.
            canvas.Fill(x, y, columns, rows, NativeMatte);
            canvas.Portrait = new PortraitPlacement(x, y, columns, rows);
            DrawFrame(canvas, x, y, columns, theme, time, ascii, paper);
            return;
        }
        var key = (columns, rows, ascii, paper);
        if (cached is null || key != cacheKey)
        {
            var surface = new PixelSurface(columns, rows);
            var backdrop = PixelSurface.Color(paper);
            for (var py = 0; py < surface.Height; py++)
            for (var px = 0; px < surface.Width; px++)
            {
                var u = (px + 0.5f) / surface.Width;
                var v = (py + 0.5f) / surface.Height;
                // A softly rounded rectangular crop keeps the face and shoulders readable.
                var qx = MathF.Max(0, MathF.Abs(u - 0.5f) - 0.37f);
                var qy = MathF.Max(0, MathF.Abs(v - 0.5f) - 0.37f);
                var coverage = Math.Clamp((0.13f - MathF.Sqrt(qx * qx + qy * qy)) * surface.Width + 0.5f, 0, 1);
                surface.Pixels[py * surface.Width + px] = Vector3.Lerp(backdrop, Image.Value.Sample(u, v), coverage);
            }
            var sprite = new Canvas(columns, rows);
            sprite.Clear(paper);
            surface.Present(sprite, 0, 0, ascii, paper);
            cached = sprite.Cells.ToArray();
            cacheKey = key;
        }
        canvas.Box(x - 1, y - 1, columns + 2, rows + 2,
            Rgb.Lerp(paper, theme.Primary, 0.5), paper, ascii);
        for (var row = 0; row < rows; row++)
        for (var col = 0; col < columns; col++)
        {
            var cell = cached[row * columns + col];
            // Image cells must not be hyperlinks: some terminals underline OSC 8
            // links, which would draw dotted stripes across the photograph.
            canvas.Set(x + col, y + row, cell.Glyph, cell.Foreground, cell.Background);
        }
        DrawFrame(canvas, x, y, columns, theme, time, ascii, paper);
    }

    internal static readonly Rgb NativeMatte = Rgb.Hex(0x080C18);

    private static void DrawFrame(Canvas canvas, int x, int y, int columns, Theme theme, double time, bool ascii, Rgb paper)
    {
        // Only the frame moves; the actual photo stays still and retains its natural colors.
        for (var col = 0; col < columns; col++)
        {
            var pulse = Math.Pow((Math.Sin(col * 0.15 - time * 0.55) + 1) * 0.5, 3);
            var color = Rgb.Lerp(theme.Primary, theme.Secondary, col / (double)columns);
            canvas.Set(x + col, y - 1, ascii ? '-' : '─', Rgb.Lerp(paper, color, 0.3 + pulse * 0.6));
        }
    }
}

internal sealed class PortraitImage(int width, int height, byte[] pixels)
{
    public int Width { get; } = width;
    public int Height { get; } = height;

    public static PortraitImage Load()
    {
        using var resource = typeof(PortraitImage).Assembly.GetManifestResourceStream("MoaidHathot.Portrait")
            ?? throw new InvalidOperationException("The embedded portrait is missing.");
        using var gzip = new GZipStream(resource, CompressionMode.Decompress);
        using var reader = new BinaryReader(gzip);
        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        if (width is < 1 or > 2048 || height is < 1 or > 2048)
            throw new InvalidDataException("Invalid embedded portrait dimensions.");
        var pixels = reader.ReadBytes(checked(width * height * 3));
        if (pixels.Length != width * height * 3)
            throw new InvalidDataException("The embedded portrait is incomplete.");
        return new PortraitImage(width, height, pixels);
    }

    public Vector3 Sample(float u, float v)
    {
        var x = Math.Clamp(u * (Width - 1), 0, Width - 1);
        var y = Math.Clamp(v * (Height - 1), 0, Height - 1);
        var left = (int)x;
        var top = (int)y;
        var right = Math.Min(Width - 1, left + 1);
        var bottom = Math.Min(Height - 1, top + 1);
        return Vector3.Lerp(Vector3.Lerp(Pixel(left, top), Pixel(right, top), x - left),
            Vector3.Lerp(Pixel(left, bottom), Pixel(right, bottom), x - left), y - top);
    }

    private Vector3 Pixel(int x, int y)
    {
        var offset = (y * Width + x) * 3;
        return new Vector3(pixels[offset], pixels[offset + 1], pixels[offset + 2]) / 255f;
    }

    internal Rgb GetPixel(int x, int y)
    {
        var offset = (y * Width + x) * 3;
        return new Rgb(pixels[offset], pixels[offset + 1], pixels[offset + 2]);
    }
}
