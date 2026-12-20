namespace MoaidHathot.Rendering;

internal sealed class PrismCardRenderer(bool ascii)
{
    private readonly PrismScene scene = new();
    private readonly PortraitRenderer portrait = new();

    public void Render(Canvas c, Theme theme, AppState state, bool snapshot)
    {
        var spacious = c.Width >= 112 && c.Height >= 38;
        var width = Math.Min(118, c.Width - (spacious ? 4 : 2));
        var height = spacious ? 36 : 22;
        var x = (c.Width - width) / 2;
        var y = (c.Height - height - 2) / 2;
        Backdrop(c, theme, state.Time, new Rect(x, y, width, height));
        var paper = Rgb.Lerp(theme.Surface, theme.Background, 0.35);
        var age = snapshot || !state.MotionActive ? 1 : Math.Clamp((state.Time - state.DemoChangedAt) / 0.9, 0, 1);
        var entrance = 1 - Math.Pow(1 - age, 3);

        c.Box(new Rect(x, y, width, height), Rgb.Lerp(paper, theme.Secondary, 0.4), paper);
        Corner(c, x, y, theme.Primary, paper, true);
        Corner(c, x + width - 1, y + height - 1, theme.Secondary, paper, false);
        c.Text(x + 3, y + 1, " 02 ", theme.Background, true, background: theme.Primary);
        c.Text(x + 9, y + 1, Profile.Name, theme.Text, true);
        c.GradientText(x + width / 2 - 5, y + 1, "P R I S M", theme, state.Time * 0.012);
        c.Text(x + width - theme.Name.Length - 5, y + 1, $" {theme.Name} ", theme.Primary, true,
            background: Rgb.Lerp(paper, theme.Primary, 0.1));
        Rule(c, x + 3, y + 2, width - 6, theme, state.Time, paper);

        if (spacious)
            Spacious(c, x, y, width, theme, state, paper, entrance);
        else
            Standard(c, x, y, width, theme, state, paper, entrance);
        CardRenderer.Footer(c, x + 2, y + height + 1, width - 4, theme, state, snapshot);
    }

    private void Spacious(Canvas c, int x, int y, int width, Theme theme, AppState state, Rgb paper, double entrance)
    {
        portrait.Draw(c, x + 4, y + 5, 22, 11, theme, state.Time, ascii, paper);
        c.Text(x + 30, y + 4, "T H E  P E R S O N  B E H I N D  T H E  C O D E", theme.Muted);
        PixelFont.Draw(c, x + 30, y + 6, "MOAID HATHOT", theme, state.Time * 0.32, shadow: false);
        c.Text(x + 30, y + 11, Profile.Title, theme.Text, true);
        MicrosoftMark(c, x + 30, y + 13);
        c.Text(x + 34, y + 13, Profile.Company, theme.Text, true);
        c.Text(x + 48, y + 13, $"/ {Profile.Location}", theme.Muted);
        c.Text(x + 30, y + 15, Profile.Tagline, theme.Primary);
        Badge(c, x + 30, y + 17, "ex-Azure MVP", theme.Secondary, paper);
        Badge(c, x + 46, y + 17, "Instructor", theme.Accent, paper);

        c.Text(x + 4, y + 19, "O P E N  S O U R C E", theme.Muted);
        c.Text(x + 4, y + 21, Profile.Projects[0].Name, theme.Primary, true, link: Profile.Projects[0].Url);
        c.Text(x + 4, y + 22, ".Dump() for .NET console applications.", theme.Text);
        c.Text(x + 4, y + 24, Profile.Projects[1].Name, theme.Secondary, true, link: Profile.Projects[1].Url);
        c.Text(x + 4, y + 25, "AI skills & MCP, shipped via NuGet.", theme.Text);
        Interests(c, x + 4, y + 27, theme, paper);
        c.Text(x + 4, y + 29, "A / THE REST OF THE STORY", theme.Muted);

        var sceneX = x + 62;
        var sceneWidth = width - 66;
        scene.Draw(c, sceneX, y + 14, sceneWidth, 16, theme, state.Time, ascii, paper, entrance);
        var caption = "C #  &  C U R I O S I T Y";
        c.Text(sceneX + (sceneWidth - caption.Length) / 2, y + 14, caption, theme.Muted);

        var available = width - 10;
        var githubWidth = Math.Max(32, (int)(available * 0.34));
        var websiteWidth = Math.Max(24, (int)(available * 0.25));
        int[] widths = [githubWidth, websiteWidth, available - githubWidth - websiteWidth];
        var linkX = x + 4;
        for (var i = 0; i < Profile.Links.Length; i++)
        {
            Link(c, linkX, y + 31, widths[i], Profile.Links[i], theme.Spectrum(i * 0.28), theme, paper,
                state.SelectedLink == i);
            linkX += widths[i] + 1;
        }
        c.Text(x + 4, y + 34, "01 CONSTELLATION", theme.Muted);
        c.Text(x + 22, y + 34, " 02 PRISM ", theme.Background, true, background: theme.Primary);
        c.Text(x + width - 20, y + 34, "A / ABOUT MOAID", theme.Muted);
    }

    private void Standard(Canvas c, int x, int y, int width, Theme theme, AppState state, Rgb paper, double entrance)
    {
        portrait.Draw(c, x + 3, y + 5, 16, 8, theme, state.Time, ascii, paper);
        c.GradientText(x + 23, y + 4, "M O A I D  H A T H O T", theme, state.Time * 0.006);
        c.Text(x + 23, y + 6, Profile.Title, theme.Text, true);
        c.Text(x + 23, y + 8, $"@ {Profile.Company}", theme.Primary, true);
        c.Text(x + 23, y + 9, Profile.Location, theme.Muted);
        c.Text(x + 23, y + 11, "ex-Azure MVP / Instructor", theme.Text);
        c.Text(x + 23, y + 12, "A / ABOUT", theme.Accent);
        scene.Draw(c, x + width - 29, y + 12, 26, 5, theme, state.Time, ascii, paper, entrance);
        Interests(c, x + 3, y + 15, theme, paper);
        c.Text(x + 3, y + 16, "Dumpify / Zakira.Imprint", theme.Muted);
        for (var i = 0; i < Profile.Links.Length; i++)
            LinkLine(c, x + 3, y + 18 + i, Profile.Links[i], theme.Spectrum(i * 0.28), theme, paper,
                state.SelectedLink == i);
        c.Text(x + width - 12, y + 17, "02 PRISM", theme.Muted);
    }

    private static void Interests(Canvas c, int x, int y, Theme theme, Rgb paper)
    {
        var chipX = x;
        for (var i = 0; i < Profile.Interests.Length; i++)
        {
            var color = theme.Spectrum(i * 0.22);
            Badge(c, chipX, y, Profile.Interests[i], color, paper);
            chipX += Profile.Interests[i].Length + 3;
        }
    }

    private static void Badge(Canvas c, int x, int y, string text, Rgb color, Rgb paper)
        => c.Text(x, y, $" {text} ", color, true, background: Rgb.Lerp(paper, color, 0.1));

    private void Link(Canvas c, int x, int y, int width, ProfileLink link, Rgb color,
        Theme theme, Rgb paper, bool selected)
    {
        var background = Rgb.Lerp(paper, color, selected ? 0.16 : 0.045);
        c.Fill(x, y, width, 3, background);
        c.Text(x + 1, y, $" {link.Key} ", theme.Background, true, background: color);
        c.Text(x + 6, y, link.Label, theme.Text, true);
        if (selected)
            c.Text(x + width - 9, y, "Enter", color);
        c.Text(x + width - 3, y, ascii ? ">" : "↗", color);
        c.Text(x + 1, y + 1, link.Display, color, maxWidth: width - 2, link: link.Url);
        for (var col = 0; col < width; col++)
            c.Set(x + col, y + 2, ascii ? '-' : '─', Rgb.Lerp(background, color, selected ? 0.8 : 0.25));
    }

    private static void LinkLine(Canvas c, int x, int y, ProfileLink link, Rgb color, Theme theme,
        Rgb paper, bool selected)
    {
        var display = link.Action == InputAction.LinkedIn ? $"LINKEDIN / {link.Display}" : link.Display;
        c.Text(x, y, $" {link.Key} ", theme.Background, true, background: color);
        c.Text(x + 4, y, display, color, link: link.Url);
        if (selected)
            c.Text(x + display.Length + 6, y, "< Enter", theme.Text, background: paper);
    }

    private void MicrosoftMark(Canvas c, int x, int y)
    {
        c.Set(x, y, ascii ? '#' : '▀', Rgb.Hex(0xF25022), Rgb.Hex(0x00A4EF));
        c.Set(x + 1, y, ascii ? '#' : '▀', Rgb.Hex(0x7FBA00), Rgb.Hex(0xFFB900));
    }

    private void Rule(Canvas c, int x, int y, int width, Theme theme, double time, Rgb paper)
    {
        var position = time * 12 % (width + 20) - 10;
        for (var col = 0; col < width; col++)
        {
            var glow = Math.Max(0, 1 - Math.Abs(col - position) / 8);
            var color = Rgb.Lerp(paper, theme.Spectrum(col / (double)width * 0.8), 0.20 + glow * 0.8);
            c.Set(x + col, y, ascii ? '-' : '─', color);
        }
    }

    private void Corner(Canvas c, int x, int y, Rgb color, Rgb paper, bool upper)
    {
        c.Set(x, y, ascii ? '+' : upper ? '┏' : '┛', color, paper);
        for (var i = 1; i < 5; i++)
            c.Set(x + (upper ? i : -i), y, ascii ? '-' : '━', color, paper);
        c.Set(x, y + (upper ? 1 : -1), ascii ? '|' : '┃', color, paper);
    }

    private void Backdrop(Canvas c, Theme theme, double time, Rect card)
    {
        c.Clear(theme.Background);
        for (var y = 0; y < c.Height; y++)
        for (var x = 0; x < c.Width; x++)
        {
            if (card.Contains(x, y)) { x = card.Right - 1; continue; }
            var u = x / (double)c.Width;
            var v = y / (double)c.Height;
            var band = Math.Exp(-Math.Pow(u - v * 0.34 - 0.15 - Math.Sin(time * 0.12) * 0.06, 2) * 55);
            var second = Math.Exp(-Math.Pow(u + v * 0.25 - 0.94 - Math.Cos(time * 0.1) * 0.04, 2) * 60);
            var color = Rgb.Lerp(theme.Background, theme.Primary, Math.Floor(band * 32) / 32 * 0.065);
            color = Rgb.Lerp(color, theme.Secondary, Math.Floor(second * 32) / 32 * 0.08);
            c.Set(x, y, ' ', default, color);
        }
        for (var i = 0; i < 34; i++)
        {
            var x = (i * 71 + 13) % c.Width;
            var y = (i * i * 7 + 5) % c.Height;
            if (card.Contains(x, y)) continue;
            var sparkle = 0.18 + Math.Round((Math.Sin(time * 0.7 + i) + 1) * 2) / 4 * 0.3;
            c.Set(x, y, i % 9 == 0 ? '+' : ascii ? '.' : '·', Rgb.Lerp(theme.Background, theme.Secondary, sparkle));
        }
    }
}
