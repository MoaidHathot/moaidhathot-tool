using System.Numerics;

namespace MoaidHathot.Rendering;

// A tiny software 3D scene, rasterized into ordinary Unicode Braille cells.
// No image protocols, fonts, native libraries, or downloaded assets are required.
internal sealed class Orbital
{
    private byte[] dots = [];
    private Rgb[] colors = [];
    private int width;
    private int height;
    private static readonly byte[] BrailleBits = [1, 8, 2, 16, 4, 32, 64, 128];

    public void Draw(Canvas canvas, int x, int y, int columns, int rows, Theme theme, double time, bool ascii)
    {
        if (columns < 8 || rows < 4)
            return;
        width = columns;
        height = rows;
        if (dots.Length != width * height)
        {
            dots = new byte[width * height];
            colors = new Rgb[width * height];
        }
        Array.Clear(dots);
        Array.Clear(colors);
        var radius = Math.Min(width * 0.62, height * 1.65);
        var centerX = width;
        var centerY = height * 2.0;
        var yaw = time * 0.22;
        var pitch = 0.28 + Math.Sin(time * 0.14) * 0.13;

        (double X, double Y, double Z) Rotate(double px, double py, double pz)
        {
            var rx = px * Math.Cos(yaw) + pz * Math.Sin(yaw);
            var rz = -px * Math.Sin(yaw) + pz * Math.Cos(yaw);
            return (rx, py * Math.Cos(pitch) - rz * Math.Sin(pitch),
                py * Math.Sin(pitch) + rz * Math.Cos(pitch));
        }

        void SpherePoint(double px, double py, double pz, bool wire)
        {
            var p = Rotate(px, py, pz);
            if (p.Z < -0.3)
                return;
            var perspective = 3.8 / (3.8 - p.Z * 0.25);
            var color = theme.Spectrum((p.X + 1) * 0.22 + (p.Y + 1) * 0.12 + time * 0.012);
            color = Rgb.Lerp(theme.Surface, color, (wire ? 0.48 : 0.22) + (p.Z + 1) * 0.2);
            Plot(centerX + p.X * radius * perspective, centerY + p.Y * radius * perspective, color);
        }

        // Fibonacci sampling gives the globe a quiet, evenly distributed star mesh.
        for (var i = 0; i < 340; i++)
        {
            var py = 1 - i / 339.0 * 2;
            var ring = Math.Sqrt(1 - py * py);
            var angle = i * 2.399963229728653;
            SpherePoint(Math.Cos(angle) * ring, py, Math.Sin(angle) * ring, false);
        }
        for (var longitude = 0; longitude < 10; longitude++)
        for (var step = 0; step <= 110; step++)
        {
            var latitude = -Math.PI / 2 + step / 110.0 * Math.PI;
            var angle = longitude * Math.PI / 5;
            SpherePoint(Math.Cos(latitude) * Math.Cos(angle), Math.Sin(latitude),
                Math.Cos(latitude) * Math.Sin(angle), true);
        }
        for (var latitude = -2; latitude <= 2; latitude++)
        for (var step = 0; step < 240; step++)
        {
            var angle = step / 240.0 * Math.Tau;
            var py = Math.Sin(latitude * Math.PI / 7);
            var ring = Math.Sqrt(1 - py * py);
            SpherePoint(Math.Cos(angle) * ring, py, Math.Sin(angle) * ring, true);
        }

        // Two inclined orbital tracks, each with a travelling light and a short tail.
        for (var orbit = 0; orbit < 2; orbit++)
        for (var step = 0; step < 400; step++)
        {
            var angle = step / 400.0 * Math.Tau;
            var ox = Math.Cos(angle) * radius * 1.48;
            var oy = Math.Sin(angle) * radius * 0.29;
            var tilt = orbit == 0 ? -0.28 : 0.48;
            var px = centerX + ox * Math.Cos(tilt) - oy * Math.Sin(tilt);
            var py = centerY + ox * Math.Sin(tilt) + oy * Math.Cos(tilt);
            var travel = ((angle - time * (orbit == 0 ? 0.72 : -0.48)) % Math.Tau + Math.Tau) % Math.Tau;
            var trail = Math.Max(0, 1 - travel / 0.65);
            var color = orbit == 0 ? theme.Accent : theme.Primary;
            Plot(px, py, Rgb.Lerp(theme.Surface, color, 0.24 + trail * 0.76));
            if (travel < 0.025)
            {
                Plot(px - 1, py, theme.Text);
                Plot(px + 1, py, theme.Text);
                Plot(px, py - 1, theme.Text);
                Plot(px, py + 1, theme.Text);
            }
        }

        for (var row = 0; row < height; row++)
        for (var col = 0; col < width; col++)
        {
            var index = row * width + col;
            if (dots[index] == 0)
                continue;
            var glyph = ascii ? " .:+*#"[Math.Min(5, BitOperations.PopCount(dots[index]))]
                : (char)(0x2800 + dots[index]);
            canvas.Set(x + col, y + row, glyph, colors[index]);
        }

        // The labels stay still while their constellation moves.
        canvas.Text(x + 2, y + 1, ".NET", theme.Primary, true, background: theme.Surface);
        canvas.Text(x + width - 6, y + 2, "C#", theme.Secondary, true, background: theme.Surface);
        canvas.Text(x + 2, y + height - 2, "CLOUD", theme.Secondary, true, background: theme.Surface);
        canvas.Text(x + width - 6, y + height - 3, "AI", theme.Accent, true, background: theme.Surface);
        canvas.Text(x + width / 2 - 4, y + height / 2, "< M H >", theme.Text, true,
            background: theme.Surface);
    }

    private void Plot(double x, double y, Rgb color)
    {
        var px = (int)Math.Round(x);
        var py = (int)Math.Round(y);
        if (px < 0 || px >= width * 2 || py < 0 || py >= height * 4)
            return;
        var index = py / 4 * width + px / 2;
        dots[index] |= BrailleBits[py % 4 * 2 + px % 2];
        if (color.Brightness > colors[index].Brightness)
            colors[index] = color;
    }
}
