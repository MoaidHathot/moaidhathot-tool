namespace MoaidHathot.Rendering;

internal static class PixelFont
{
    // Original 5x7 letterforms; two vertical pixels share one terminal cell.
    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['M'] = ["10001", "11011", "10101", "10101", "10001", "10001", "10001"],
        ['O'] = ["01110", "11011", "10001", "10001", "10001", "11011", "01110"],
        ['A'] = ["01110", "11011", "10001", "11111", "10001", "10001", "10001"],
        ['I'] = ["11111", "00100", "00100", "00100", "00100", "00100", "11111"],
        ['D'] = ["11110", "10011", "10001", "10001", "10001", "10011", "11110"],
        ['H'] = ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
        ['T'] = ["11111", "00100", "00100", "00100", "00100", "00100", "00100"]
    };

    public static void Draw(Canvas canvas, int x, int y, string text, Theme theme, double time, bool ascii)
    {
        var width = text.Length * 6 - 1;
        for (var letter = 0; letter < text.Length; letter++)
        {
            if (!Glyphs.TryGetValue(text[letter], out var glyph))
                continue;
            for (var row = 0; row < 4; row++)
            for (var col = 0; col < 5; col++)
            {
                var upper = row * 2 < 7 && glyph[row * 2][col] == '1';
                var lower = row * 2 + 1 < 7 && glyph[row * 2 + 1][col] == '1';
                if (!upper && !lower)
                    continue;
                var column = letter * 6 + col;
                var color = theme.Spectrum(column / (double)width * 0.55 + row * 0.045 + time * 0.018);
                // A slow highlight moves across the lettering, without hiding the name.
                var shimmer = Math.Max(0, 1 - Math.Abs(column - (time * 9 % (width + 30) - 15)) / 5);
                color = Rgb.Lerp(color, theme.Text, shimmer * 0.6);
                var character = ascii ? '#' : upper && lower ? '█' : upper ? '▀' : '▄';
                canvas.Set(x + column, y + row, character, color);
            }
        }
    }
}
