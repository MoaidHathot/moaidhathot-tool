using System.Text;
using MoaidHathot.Rendering;

namespace MoaidHathot.Terminal;

internal sealed class AnsiWriter(ColorMode colors, bool hyperlinks = false, bool synchronizedUpdates = false)
{
    internal const string BeginFrame = "\x1b[?2026h";
    internal const string EndFrame = "\x1b[?2026l";
    private readonly StringBuilder builder = new(32_768);
    private Cell[] previous = [];
    private int previousWidth;
    private Cell? style;
    private string? link;
    private PortraitPlacement? previousPortrait;
    private CellPixels previousImagePixels;
    private bool? previousSixelMode;
    private SixelEncoder? sixel;
    public CellPixels ImagePixels { get; set; } = new(10, 20);
    public bool? SixelDisplayMode { get; set; }
    public bool EmittedNativeImage { get; private set; }
    public string RestoreSixelMode => SixelDisplayMode switch
    {
        true => "\x1b[?80h", false => "\x1b[?80l", _ => "\x1b[?80r"
    };

    public string Render(Canvas canvas)
    {
        builder.Clear();
        style = null;
        link = null;
        var resized = previous.Length != canvas.Cells.Length || previousWidth != canvas.Width;
        var portrait = canvas.Portrait;
        var imageChanged = resized || portrait != previousPortrait || ImagePixels != previousImagePixels
            || SixelDisplayMode != previousSixelMode;
        bool Changed(int x, int y, int index)
        {
            // Text writes would erase native image pixels, even if they only
            // repaint an identical blank backing cell. Keep this region intact.
            if (!imageChanged && portrait is { } current && current.Contains(x, y)) return false;
            return resized || (imageChanged && ((previousPortrait is { } old && old.Contains(x, y))
                || (portrait is { } next && next.Contains(x, y)))) || canvas.Cells[index] != previous[index];
        }
        if (resized)
        {
            previous = new Cell[canvas.Cells.Length];
            previousWidth = canvas.Width;
            builder.Append("\x1b[0m\x1b[2J");
        }
        for (var y = 0; y < canvas.Height; y++)
        {
            var x = 0;
            while (x < canvas.Width)
            {
                var index = y * canvas.Width + x;
                if (!Changed(x, y, index))
                {
                    x++;
                    continue;
                }
                CloseLink();
                builder.Append("\x1b[").Append(y + 1).Append(';').Append(x + 1).Append('H');
                do
                {
                    WriteCell(canvas.Cells[index]);
                    x++;
                    index++;
                } while (x < canvas.Width && Changed(x, y, index));
            }
        }
        CloseLink();
        if (imageChanged && portrait is { } image)
        {
            sixel ??= new SixelEncoder(PortraitImage.Load());
            var encoded = sixel.Encode(image.Columns * ImagePixels.Width, image.Rows * ImagePixels.Height);
            builder.Append("\u001b7");
            if (!SixelDisplayMode.HasValue) builder.Append("\x1b[?80s");
            // DECSDM reset = graphics start at the current cursor, not page 0,0.
            builder.Append("\x1b[?80l\x1b[").Append(image.Y + 1).Append(';').Append(image.X + 1).Append('H');
            builder.Append(encoded).Append(RestoreSixelMode).Append("\u001b8");
            EmittedNativeImage = true;
        }
        previousPortrait = portrait;
        previousImagePixels = ImagePixels;
        previousSixelMode = SixelDisplayMode;
        canvas.Cells.CopyTo(previous, 0);
        if (synchronizedUpdates && builder.Length > 0)
        {
            builder.Insert(0, BeginFrame);
            builder.Append(EndFrame);
        }
        return builder.ToString();
    }

    public string Snapshot(Canvas canvas)
    {
        builder.Clear();
        style = null;
        link = null;
        for (var y = 0; y < canvas.Height; y++)
        {
            for (var x = 0; x < canvas.Width; x++)
                WriteCell(canvas[x, y]);
            CloseLink();
            builder.Append("\x1b[0m\r\n");
            style = null;
        }
        return builder.ToString();
    }

    private void WriteCell(Cell cell)
    {
        if (style is null)
            builder.Append("\x1b[0m");
        if (style is null || style.Value.Bold != cell.Bold)
            builder.Append(cell.Bold ? "\x1b[1m" : "\x1b[22m");
        if (style is null || style.Value.Foreground != cell.Foreground)
            WriteColor(cell.Foreground, false);
        if (style is null || style.Value.Background != cell.Background)
            WriteColor(cell.Background, true);
        if (hyperlinks && link != cell.Link)
        {
            CloseLink();
            if (cell.Link is not null)
            {
                builder.Append("\x1b]8;;").Append(cell.Link).Append("\x1b\\");
                link = cell.Link;
            }
        }
        builder.Append(cell.Glyph);
        style = cell;
    }

    private void CloseLink()
    {
        if (link is null)
            return;
        builder.Append("\x1b]8;;\x1b\\");
        link = null;
    }

    private void WriteColor(Rgb color, bool background)
    {
        switch (colors)
        {
            case ColorMode.TrueColor:
                builder.Append(background ? "\x1b[48;2;" : "\x1b[38;2;")
                    .Append(color.R).Append(';').Append(color.G).Append(';').Append(color.B).Append('m');
                break;
            case ColorMode.Ansi256:
                builder.Append(background ? "\x1b[48;5;" : "\x1b[38;5;").Append(Palette256(color)).Append('m');
                break;
            case ColorMode.Ansi16:
                var index = Palette16(color);
                builder.Append("\x1b[").Append((background ? 40 : 30) + index % 8 + (index >= 8 ? 60 : 0)).Append('m');
                break;
        }
    }

    private static readonly int[] CubeLevels = [0, 95, 135, 175, 215, 255];
    private static readonly Rgb[] LegacyPalette =
    [
        Rgb.Hex(0x000000), Rgb.Hex(0x800000), Rgb.Hex(0x008000), Rgb.Hex(0x808000),
        Rgb.Hex(0x000080), Rgb.Hex(0x800080), Rgb.Hex(0x008080), Rgb.Hex(0xC0C0C0),
        Rgb.Hex(0x808080), Rgb.Hex(0xFF0000), Rgb.Hex(0x00FF00), Rgb.Hex(0xFFFF00),
        Rgb.Hex(0x0000FF), Rgb.Hex(0xFF00FF), Rgb.Hex(0x00FFFF), Rgb.Hex(0xFFFFFF)
    ];

    internal static int Palette256(Rgb color)
    {
        static int Level(byte value)
        {
            var best = 0;
            for (var i = 1; i < CubeLevels.Length; i++)
                if (Math.Abs(value - CubeLevels[i]) < Math.Abs(value - CubeLevels[best])) best = i;
            return best;
        }
        var r = Level(color.R);
        var g = Level(color.G);
        var b = Level(color.B);
        var cube = new Rgb((byte)CubeLevels[r], (byte)CubeLevels[g], (byte)CubeLevels[b]);
        var gray = Math.Clamp((int)Math.Round(((color.R + color.G + color.B) / 3.0 - 8) / 10), 0, 23);
        var grayValue = (byte)(8 + gray * 10);
        return Distance(color, new Rgb(grayValue, grayValue, grayValue)) < Distance(color, cube)
            ? 232 + gray : 16 + 36 * r + 6 * g + b;
    }

    internal static int Palette16(Rgb color)
    {
        var best = 0;
        for (var i = 1; i < LegacyPalette.Length; i++)
            if (Distance(color, LegacyPalette[i]) < Distance(color, LegacyPalette[best])) best = i;
        return best;
    }

    private static int Distance(Rgb a, Rgb b) => (a.R - b.R) * (a.R - b.R)
        + (a.G - b.G) * (a.G - b.G) + (a.B - b.B) * (a.B - b.B);
}
