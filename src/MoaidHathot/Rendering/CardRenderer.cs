using static MoaidHathot.Rendering.TextLayout;

namespace MoaidHathot.Rendering;

internal sealed class CardRenderer(bool ascii = false)
{
    private readonly Orbital orbital = new();
    private readonly PrismCardRenderer prism = new(ascii);
    private readonly ProfileDetailsRenderer details = new(ascii);
    private Canvas? canvas;
    public int MaxScroll { get; private set; }
    public bool NativePortrait { get; set; }

    public Canvas Render(int width, int height, AppState state, bool snapshot = false)
    {
        if (canvas is null || canvas.Width != width || canvas.Height != height)
            canvas = new Canvas(width, height);
        canvas.NativeImages = NativePortrait && !snapshot && !ascii;
        canvas.Ascii = ascii;
        Draw(canvas, state, snapshot);
        return canvas;
    }

    public void Draw(Canvas canvas, AppState state, bool snapshot)
    {
        var (width, height) = (canvas.Width, canvas.Height);
        var theme = state.Palette(snapshot);
        MaxScroll = 0;
        if (state.DemoIndex == 1 && width >= 72 && height >= 24)
            prism.Render(canvas, theme, state, snapshot);
        else
        {
            Backdrop(canvas, theme, state.Time);
            if (width >= 100 && height >= 38)
                Spacious(canvas, theme, state, snapshot);
            else if (width >= 72 && height >= 24)
                Standard(canvas, theme, state, snapshot);
            else
                Compact(canvas, theme, state, snapshot);
        }

        if (state.About)
            MaxScroll = details.Render(canvas, theme, state);
        if (state.Help)
            Help(canvas, theme, state);
        if (state.Notice is not null)
        {
            canvas.Fill(0, height - 1, width, 1, theme.Surface);
            canvas.Text(1, height - 1, state.Notice, theme.Accent, maxWidth: width - 2);
        }
        state.RevealSelectedLink = false;
    }

    private void Backdrop(Canvas c, Theme theme, double time)
    {
        c.Clear(theme.Background);
        // Quantized, slow aurora ribbons. Most cells do not change between frames.
        for (var y = 0; y < c.Height; y++)
        for (var x = 0; x < c.Width; x++)
        {
            var wave = c.Height * 0.65 + Math.Sin(x * 0.045 + time * 0.16) * c.Height * 0.18;
            var distance = Math.Abs(y - wave);
            var strength = Math.Floor(Math.Max(0, 1 - distance / 9) * 5) / 5 * 0.11;
            if (strength > 0)
                c.Set(x, y, ' ', default, Rgb.Lerp(theme.Background, theme.Spectrum(x / (double)c.Width), strength));
        }
        for (var i = 0; i < 65; i++)
        {
            var x = (i * 73 + 19) % c.Width;
            var y = (i * 37 + i * i * 3 + 7) % c.Height;
            var glow = Math.Round((0.55 + Math.Sin(time * 0.65 + i * 2.1) * 0.25) * 4) / 4;
            c.Set(x, y, i % 13 == 0 ? '+' : ascii ? '.' : '·',
                Rgb.Lerp(theme.Background, theme.Secondary, glow * 0.65));
        }
    }

    private void Frame(Canvas c, int x, int y, int width, int height, Theme theme, double time)
    {
        c.Box(new Rect(x, y, width, height), theme.Primary, theme.Surface);
        for (var col = 1; col < width - 1; col++)
        {
            var color = theme.Spectrum(col / (double)width * 0.7 + time * 0.015);
            c.Set(x + col, y, ascii ? '-' : '─', color);
            c.Set(x + col, y + height - 1, ascii ? '-' : '─', color.Scale(0.65));
        }
        for (var row = 1; row < height - 1; row++)
        {
            c.Set(x, y + row, ascii ? '|' : '│', Rgb.Lerp(theme.Primary, theme.Surface, row / (double)height * 0.8));
            c.Set(x + width - 1, y + row, ascii ? '|' : '│', Rgb.Lerp(theme.Secondary, theme.Surface, row / (double)height * 0.6));
        }
    }

    private static void Badge(Canvas c, int x, int y, string text, Rgb color, Theme theme)
        => c.Text(x, y, $" {text} ", color, true, background: Rgb.Lerp(theme.Surface, color, 0.13));

    private void Header(Canvas c, int x, int y, int width, Theme theme, bool wide)
    {
        c.Text(x + 3, y + 1, " MH ", theme.Background, true, background: theme.Primary);
        c.Text(x + 9, y + 1, Profile.Name, theme.Text, true);
        if (wide)
        {
            c.Text(x + 24, y + 1, "/  DEMO 01 / CONSTELLATION", theme.Muted);
            c.Text(x + width - 29, y + 1, "D / NEXT DEMO", theme.Muted);
        }
        else
            c.Text(x + 27, y + 1, "01 CONSTELLATION", theme.Muted);
        Badge(c, x + width - theme.Name.Length - 5, y + 1, theme.Name, theme.Primary, theme);
        var line = wide ? 3 : 2;
        for (var col = 3; col < width - 3; col++)
            c.Set(x + col, y + line, ascii ? '-' : '─', Rgb.Lerp(theme.Surface, theme.Muted, 0.25));
    }

    private void Spacious(Canvas c, Theme theme, AppState state, bool snapshot)
    {
        var width = Math.Min(118, c.Width - 4);
        var x = (c.Width - width) / 2;
        var y = (c.Height - 38) / 2;
        Frame(c, x, y, width, 36, theme, state.Time);
        Header(c, x, y, width, theme, true);
        c.Text(x + 4, y + 5, "H E L L O ,  T E R M I N A L .", theme.Muted);
        PixelFont.Draw(c, x + 4, y + 7, "MOAID", theme, state.Time, shadow: false);
        PixelFont.Draw(c, x + 4, y + 12, "HATHOT", theme, state.Time + 1, shadow: false);
        c.Text(x + 4, y + 17, Profile.Title, theme.Text, true);
        MicrosoftMark(c, x + 4, y + 19);
        c.Text(x + 8, y + 19, Profile.Company, theme.Text);
        c.Text(x + 4, y + 21, ascii ? ">" : '◉'.ToString(), theme.Primary);
        c.Text(x + 6, y + 21, Profile.Location, theme.Muted);

        var orbitX = x + 46;
        var orbitWidth = width - 50;
        var orbitTitle = "C U R I O S I T Y ,  I N  O R B I T";
        c.Text(orbitX + (orbitWidth - orbitTitle.Length) / 2, y + 5, orbitTitle, theme.Muted);
        orbital.Draw(c, orbitX, y + 7, orbitWidth, 14, theme, state.Time, ascii);
        c.Text(orbitX + (orbitWidth - 27) / 2, y + 22, "A few of my favorite things.", theme.Muted);

        c.Text(x + 4, y + 23, "I N T E R E S T S", theme.Muted);
        string[] subtitles = ["THE ECOSYSTEM", "THE LANGUAGE", "THE PLATFORM", "THE POSSIBILITY"];
        var available = width - 8;
        for (var i = 0; i < 4; i++)
        {
            var left = x + 4 + available * i / 4;
            var next = x + 4 + available * (i + 1) / 4;
            var color = theme.Spectrum(i * 0.22);
            var background = Rgb.Lerp(theme.Surface, color, 0.055);
            c.Box(new Rect(left, y + 24, next - left - 1, 4), Rgb.Lerp(theme.Surface, color, 0.4), background);
            c.Text(left + 2, y + 25, $"0{i + 1}", color.Scale(0.65));
            c.Text(left + 6, y + 25, Profile.Interests[i], color, true);
            c.Text(left + 2, y + 26, subtitles[i], theme.Muted, maxWidth: next - left - 5);
        }

        var linkWidth = (width - 9) / 2;
        LinkPanel(c, x + 4, y + 29, linkWidth, "G", "GITHUB", Profile.GitHub, theme.Primary, theme,
            state.SelectedLink == 0);
        LinkPanel(c, x + 5 + linkWidth, y + 29, width - 9 - linkWidth, "W", "WEBSITE", Profile.Website,
            theme.Secondary, theme, state.SelectedLink == 1);
        LinkLine(c, x + 4, y + 34, "L", Profile.LinkedIn, theme.Accent, theme, state.SelectedLink == 2);
        Footer(c, x + 3, y + 37, width - 6, theme, state, snapshot);
    }

    private void MicrosoftMark(Canvas c, int x, int y)
    {
        var glyph = ascii ? '#' : '▪';
        c.Set(x, y, glyph, Rgb.Hex(0xF25022));
        c.Set(x + 1, y, glyph, Rgb.Hex(0x7FBA00));
        c.Set(x, y + 1, glyph, Rgb.Hex(0x00A4EF));
        c.Set(x + 1, y + 1, glyph, Rgb.Hex(0xFFB900));
    }

    private void LinkPanel(Canvas c, int x, int y, int width, string key, string label, string url,
        Rgb color, Theme theme, bool selected)
    {
        var background = Rgb.Lerp(theme.Surface, color, selected ? 0.18 : 0.035);
        c.Box(new Rect(x, y, width, 4), Rgb.Lerp(theme.Surface, color, selected ? 1 : 0.35), background);
        c.Text(x + 2, y + 1, $" {key} ", theme.Background, true, background: color);
        c.Text(x + 7, y + 1, label, theme.Text, true);
        if (selected)
            c.Text(x + width - 19, y + 1, "Enter to open", color);
        c.Text(x + width - 4, y + 1, ascii ? "->" : "↗", color);
        c.Text(x + 2, y + 2, url, color, maxWidth: width - 4, link: url);
    }

    private void Standard(Canvas c, Theme theme, AppState state, bool snapshot)
    {
        var width = Math.Min(110, c.Width - 2);
        var x = (c.Width - width) / 2;
        var y = (c.Height - 24) / 2;
        Frame(c, x, y, width, 22, theme, state.Time);
        Header(c, x, y, width, theme, false);
        PixelFont.Draw(c, x + 3, y + 4, "MOAID", theme, state.Time, shadow: false);
        PixelFont.Draw(c, x + 3, y + 8, "HATHOT", theme, state.Time + 1, shadow: false);
        c.Text(x + 3, y + 13, Profile.Title, theme.Text, true);
        c.Text(x + 3, y + 14, $"@ {Profile.Company}", theme.Primary);
        c.Text(x + 3, y + 15, Profile.Location, theme.Muted);
        orbital.Draw(c, x + 42, y + 4, width - 45, 11, theme, state.Time, ascii);
        var chipX = x + 3;
        for (var i = 0; i < Profile.Interests.Length; i++)
        {
            Badge(c, chipX, y + 17, Profile.Interests[i], theme.Spectrum(i * 0.22), theme);
            chipX += Profile.Interests[i].Length + 4;
        }
        LinkLine(c, x + 3, y + 18, "G", Profile.GitHub, theme.Primary, theme, state.SelectedLink == 0);
        LinkLine(c, x + 3, y + 19, "W", Profile.Website, theme.Secondary, theme, state.SelectedLink == 1);
        LinkLine(c, x + 3, y + 20, "L", Profile.LinkedIn, theme.Accent, theme, state.SelectedLink == 2);
        Footer(c, x + 2, y + 23, width - 4, theme, state, snapshot);
    }

    private static void LinkLine(Canvas c, int x, int y, string key, string url, Rgb color, Theme theme, bool selected)
    {
        c.Text(x, y, $"[{key}]", selected ? theme.Background : color, true,
            background: selected ? color : theme.Surface);
        c.Text(x + 4, y, url, color, link: url);
        if (selected)
            c.Text(x + url.Length + 6, y, "< Enter", theme.Text);
    }

    private void Compact(Canvas c, Theme theme, AppState state, bool snapshot)
    {
        var x = c.Width >= 32 ? 1 : 0;
        var width = c.Width - x * 2;
        var height = Math.Max(3, Math.Min(20, c.Height - 2));
        var y = Math.Max(0, (c.Height - height - 2) / 2);
        Frame(c, x, y, width, height, theme, state.Time);
        c.Text(x + 2, y, $" {Profile.Name} ", theme.Primary, true, maxWidth: width - 4);
        var lines = new List<StyledLine>();
        AddWrapped(lines, Profile.Title, theme.Text, width - 4, bold: true);
        AddWrapped(lines, $"@ {Profile.Company}", theme.Primary, width - 4);
        AddWrapped(lines, Profile.Location, theme.Muted, width - 4);
        AddWrapped(lines, string.Join(" / ", Profile.Interests), theme.Text, width - 4);
        AddWrapped(lines, "", theme.Muted, width - 4);
        for (var i = 0; i < Profile.Links.Length; i++)
        {
            var link = Profile.Links[i];
            var label = $"[{link.Key}] {link.Label}" + (state.SelectedLink == i ? " < Enter" : "");
            var color = theme.Spectrum(i * 0.28);
            AddWrapped(lines, label, color, width - 4, bold: true, linkIndex: i);
            AddWrapped(lines, link.Url, color, width - 4, link.Url, linkIndex: i);
        }
        AddWrapped(lines, "A / EXTENDED PROFILE", theme.Muted, width - 4);
        MaxScroll = Viewport(c, x + 2, y + 1, height - 2, lines, state);
        if (MaxScroll > 0)
        {
            var indicator = $" {state.Scroll + 1}/{MaxScroll + 1} ";
            c.Text(x + width - indicator.Length - 2, y + height - 1, indicator, theme.Accent);
        }
        var demoLabel = width >= 32 ? $" {state.DemoIndex + 1:00} {DemoCatalog.Names[state.DemoIndex]} "
            : $" {state.DemoIndex + 1:00} ";
        c.Text(x + 2, y + height - 1, demoLabel, theme.Secondary);
        Footer(c, x + 1, y + height + 1, width - 2, theme, state, snapshot, MaxScroll > 0);
    }

    internal static void Footer(Canvas c, int x, int y, int width, Theme theme, AppState state, bool snapshot,
        bool scrolling = false)
    {
        if (snapshot)
        {
            c.Text(x, y, $"demo {state.DemoIndex + 1:00} / {DemoCatalog.Names[state.DemoIndex].ToLowerInvariant()} / moaid.codes",
                theme.Muted, maxWidth: width);
            return;
        }
        var text = width >= 85
            ? $"D demo  T theme  A about  Space {(state.Paused ? "play " : "pause")}  G/W/L links  Tab select  ? help  Q quit"
            : width >= 60 ? "D demo  T theme  A about  G/W/L links  ? help  Q quit"
            : scrolling ? (width >= 30 ? "Up/Down scroll  D demo  ?  Q quit" : "^/v scroll  D demo  Q")
            : width >= 30 ? "D demo  T theme  A about  Q quit" : "A about  ? help  Q";
        if (state.SelectedLink >= 0 && width >= 85)
            text = "Enter to open  Tab next  G/W/L links  D demo  T theme  A about  ? help  Q quit";
        c.Text(x, y, text, theme.Muted, maxWidth: width);
        if (width >= 98)
            Badge(c, x + width - 11, y, state.Paused ? "PAUSED" : "LIVE", theme.Primary, theme);
    }

    private void Help(Canvas c, Theme theme, AppState state)
    {
        c.Images.Clear();
        for (var i = 0; i < c.Cells.Length; i++)
        {
            var cell = c.Cells[i];
            c.Cells[i] = cell with { Foreground = cell.Foreground.Scale(0.3), Background = cell.Background.Scale(0.5), Link = null };
        }
        var width = Math.Min(60, Math.Max(4, c.Width - 2));
        var height = Math.Min(21, Math.Max(4, c.Height - 2));
        var x = (c.Width - width) / 2;
        var y = (c.Height - height) / 2;
        c.Box(new Rect(x, y, width, height), theme.Primary, theme.Surface);
        c.Text(x + 2, y, " THE LITTLE DETAILS ", theme.Primary, true, maxWidth: width - 4);
        var lines = new List<StyledLine>();
        string[] help =
        [
            "D / Left / Right   Switch demo", "Demo 1: Constellation / Demo 2: Prism", "",
            "T / 1 2 3   Change palette", "A           About / projects / photo", "Space       Pause / resume motion", "G           Open GitHub",
            "W           Open website", "L           Open LinkedIn", "Tab/Shift+Tab  Select a link", "Enter       Open selected link",
            "Up/Down     Scroll a small window", "PgUp/PgDn   Scroll a page", "Home/End    First / last line",
            "? / Esc     Close this help", "Q / Ctrl+C  Quit", "", "Just C#, ordinary terminal cells, and curiosity.",
            "Try --about, --once, --no-motion, or --ascii."
        ];
        foreach (var text in help)
            AddWrapped(lines, text, theme.Text, width - 4);
        MaxScroll = Viewport(c, x + 2, y + 1, height - 2, lines, state);
    }
}
