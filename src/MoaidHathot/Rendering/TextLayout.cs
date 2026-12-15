namespace MoaidHathot.Rendering;

internal static class TextLayout
{
    internal readonly record struct StyledLine(string Text, Rgb Color, bool Bold, string? Link, int LinkIndex = -1);

    public static void AddWrapped(List<StyledLine> lines, string text, Rgb color, int width,
        string? link = null, bool bold = false, int linkIndex = -1)
    {
        width = Math.Max(1, width);
        while (text.Length > width)
        {
            var split = link is null ? text.LastIndexOf(' ', width - 1, width) : -1;
            if (split <= 0) split = width;
            lines.Add(new StyledLine(text[..split], color, bold, link, linkIndex));
            text = text[split..].TrimStart();
        }
        lines.Add(new StyledLine(text, color, bold, link, linkIndex));
    }

    public static int Viewport(Canvas canvas, int x, int y, int height, List<StyledLine> lines, AppState state)
    {
        height = Math.Max(1, height);
        var maximum = Math.Max(0, lines.Count - height);
        var scroll = Math.Clamp(state.Scroll, 0, maximum);
        if (state.RevealSelectedLink && state.SelectedLink >= 0)
        {
            var first = lines.FindIndex(line => line.LinkIndex == state.SelectedLink);
            var last = lines.FindLastIndex(line => line.LinkIndex == state.SelectedLink);
            if (first >= 0)
            {
                if (first < scroll) scroll = first;
                else if (last >= scroll + height) scroll = Math.Min(first, last - height + 1);
            }
        }
        state.Scroll = Math.Clamp(scroll, 0, maximum);
        for (var row = 0; row < height && row + state.Scroll < lines.Count; row++)
        {
            var line = lines[row + state.Scroll];
            canvas.Text(x, y + row, line.Text, line.Color, line.Bold, link: line.Link);
        }
        return maximum;
    }
}
