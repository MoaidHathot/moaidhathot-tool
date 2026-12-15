using System.Text;

namespace MoaidHathot.Rendering;

// All drawing glyphs are a single terminal cell. No emoji, private-use icons,
// combining characters, or font-specific ligatures are needed.
internal readonly record struct Cell(char Glyph, Rgb Foreground, Rgb Background, bool Bold = false,
    string? Link = null);

internal readonly record struct PortraitPlacement(int X, int Y, int Columns, int Rows)
{
    public bool Contains(int x, int y) => x >= X && x < X + Columns && y >= Y && y < Y + Rows;
}

internal sealed class Canvas(int width, int height)
{
    public int Width { get; } = Math.Max(1, width);
    public int Height { get; } = Math.Max(1, height);
    public Cell[] Cells { get; } = new Cell[Math.Max(1, width) * Math.Max(1, height)];
    public bool NativePortrait { get; set; }
    public PortraitPlacement? Portrait { get; set; }

    public Cell this[int x, int y] => Cells[y * Width + x];

    public void Clear(Rgb background)
    {
        Array.Fill(Cells, new Cell(' ', default, background));
        Portrait = null;
    }

    public void Set(int x, int y, char glyph, Rgb foreground, Rgb? background = null,
        bool bold = false, string? link = null)
    {
        if ((uint)x >= Width || (uint)y >= Height)
            return;
        var index = y * Width + x;
        Cells[index] = new Cell(glyph, foreground, background ?? Cells[index].Background, bold, link);
    }

    public void Fill(int x, int y, int width, int height, Rgb background)
    {
        for (var row = Math.Max(y, 0); row < Math.Min(y + height, Height); row++)
        for (var col = Math.Max(x, 0); col < Math.Min(x + width, Width); col++)
            Set(col, row, ' ', default, background);
    }

    public void Text(int x, int y, string text, Rgb color, bool bold = false, int maxWidth = int.MaxValue,
        Rgb? background = null, string? link = null)
    {
        for (var i = 0; i < text.Length && i < maxWidth; i++)
            Set(x + i, y, text[i], color, background, bold, link);
    }

    public void GradientText(int x, int y, string text, Theme theme, double phase = 0, bool bold = true)
    {
        for (var i = 0; i < text.Length; i++)
            Set(x + i, y, text[i], theme.Spectrum(i / (double)Math.Max(1, text.Length) * 0.7 + phase), bold: bold);
    }

    public void Box(int x, int y, int width, int height, Rgb border, Rgb background, bool ascii)
    {
        if (width < 2 || height < 2)
            return;
        Fill(x, y, width, height, background);
        for (var col = 1; col < width - 1; col++)
        {
            Set(x + col, y, ascii ? '-' : '─', border);
            Set(x + col, y + height - 1, ascii ? '-' : '─', border);
        }
        for (var row = 1; row < height - 1; row++)
        {
            Set(x, y + row, ascii ? '|' : '│', border);
            Set(x + width - 1, y + row, ascii ? '|' : '│', border);
        }
        Set(x, y, ascii ? '+' : '╭', border);
        Set(x + width - 1, y, ascii ? '+' : '╮', border);
        Set(x, y + height - 1, ascii ? '+' : '╰', border);
        Set(x + width - 1, y + height - 1, ascii ? '+' : '╯', border);
    }

    public string ToPlainText()
    {
        var builder = new StringBuilder();
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
                builder.Append(this[x, y].Glyph);
            builder.Append('\n');
        }
        return builder.ToString();
    }
}
