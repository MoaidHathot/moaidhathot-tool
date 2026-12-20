namespace MoaidHathot.Rendering;

internal static class CardStyle
{
    public static readonly Theme[] Palettes = [Themes.Aurora, Themes.Ember, Themes.Glacier];

    public static void Text(this Canvas c, int x, int y, string text, Rgb color, bool bold,
        int maxWidth = int.MaxValue, Rgb? background = null, string? link = null) =>
        c.Text(x, y, text, color, bold ? CellStyle.Bold : CellStyle.None, maxWidth, background, link);
}
