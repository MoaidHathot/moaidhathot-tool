using static MoaidHathot.Rendering.TextLayout;

namespace MoaidHathot.Rendering;

internal sealed class ProfileDetailsRenderer(bool ascii)
{
    private readonly PortraitRenderer portrait = new();

    public int Render(Canvas c, Theme theme, AppState state)
    {
        c.Images.Clear();
        for (var i = 0; i < c.Cells.Length; i++)
        {
            var cell = c.Cells[i];
            c.Cells[i] = cell with { Foreground = cell.Foreground.Scale(0.25), Background = cell.Background.Scale(0.45), Link = null };
        }
        var width = Math.Max(4, Math.Min(112, c.Width - 2));
        var height = Math.Max(4, Math.Min(36, c.Height - 2));
        var x = Math.Max(0, (c.Width - width) / 2);
        var y = Math.Max(0, (c.Height - height) / 2);
        c.Box(new Rect(x, y, width, height), theme.Primary, theme.Surface);
        c.Text(x + 2, y, " ABOUT MOAID ", theme.Primary, true, maxWidth: width - 4);
        var withPortrait = width >= 92 && height >= 28;
        var textX = x + (withPortrait ? 35 : 2);
        var textWidth = width - (withPortrait ? 38 : 4);
        if (withPortrait)
        {
            portrait.Draw(c, x + 3, y + 3, 28, 14, theme, state.Time, ascii, theme.Surface);
            c.Text(x + 3, y + 19, "ENGINEER / BUILDER / SPEAKER", theme.Primary, true);
            var highlightStart = Math.Min(22, height - 8);
            var highlightSpacing = height >= 34 ? 2 : 1;
            for (var i = 0; i < Profile.Highlights.Length; i++)
                c.Text(x + 3, y + highlightStart + i * highlightSpacing, Profile.Highlights[i], theme.Muted);
            c.Text(x + 3, y + height - 4, "Photo: GitHub profile", theme.Muted);
        }

        var lines = new List<StyledLine>();
        AddWrapped(lines, Profile.Name, theme.Text, textWidth, bold: true);
        AddWrapped(lines, $"{Profile.Title} @ {Profile.Company}", theme.Text, textWidth);
        AddWrapped(lines, $"{Profile.Location} / {Profile.Tagline}", theme.Primary, textWidth);
        AddWrapped(lines, $"Interests: {string.Join(" / ", Profile.Interests)}", theme.Muted, textWidth);
        AddWrapped(lines, "", theme.Text, textWidth);
        AddWrapped(lines, "ABOUT", theme.Accent, textWidth, bold: true);
        AddWrapped(lines, Profile.Bio, theme.Text, textWidth);
        AddWrapped(lines, "", theme.Text, textWidth);
        AddWrapped(lines, "OPEN SOURCE", theme.Accent, textWidth, bold: true);
        foreach (var project in Profile.Projects)
        {
            AddWrapped(lines, project.Name, theme.Primary, textWidth, project.Url, true);
            AddWrapped(lines, project.Description, theme.Text, textWidth);
            AddWrapped(lines, project.Url, theme.Muted, textWidth, project.Url);
            AddWrapped(lines, "", theme.Text, textWidth);
        }
        AddWrapped(lines, "CONNECT", theme.Accent, textWidth, bold: true);
        for (var i = 0; i < Profile.Links.Length; i++)
        {
            var link = Profile.Links[i];
            var label = $"[{link.Key}] {link.Label}" + (state.SelectedLink == i ? "  < Enter to open" : "");
            AddWrapped(lines, label, theme.Text, textWidth, bold: true, linkIndex: i);
            AddWrapped(lines, link.Url, theme.Primary, textWidth, link.Url, linkIndex: i);
        }
        var maximum = Viewport(c, textX, y + 2, height - 4, lines, state);
        var footer = width >= 66 ? "A/Esc back   Tab select   Enter open   G/W/L links   Up/Down scroll"
            : width >= 35 ? "A/Esc back   Tab links   Up/Down scroll" : "Esc back  Up/Down scroll";
        c.Text(x + 2, y + height - 2, footer, theme.Muted, maxWidth: width - 4);
        if (maximum > 0)
        {
            var indicator = $" {state.Scroll + 1}/{maximum + 1} ";
            c.Text(x + width - indicator.Length - 2, y + height - 1, indicator, theme.Accent);
        }
        return maximum;
    }
}
