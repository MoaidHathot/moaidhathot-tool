using System.Numerics;

namespace MoaidHathot.Rendering;

// Render at two samples across and four down each cell. Adaptive quadrant
// blocks preserve sharp silhouettes; ordinary half blocks handle smooth areas.
internal sealed class PixelSurface(int columns, int rows)
{
    private const string Blocks = " ▘▝▀▖▌▞▛▗▚▐▜▄▙▟█";
    public int Width { get; } = columns * 2;
    public int Height { get; } = rows * 4;
    public Vector3[] Pixels { get; } = new Vector3[columns * rows * 8];
    public float[] Depth { get; } = new float[columns * rows * 8];

    public static Vector3 Color(Rgb color) => new(color.R / 255f, color.G / 255f, color.B / 255f);

    public void Glow(float x, float y, Vector3 color, float radius, float intensity, float depth = 0)
    {
        var bound = (int)MathF.Ceiling(radius * 2);
        for (var py = Math.Max(0, (int)y - bound); py <= Math.Min(Height - 1, (int)y + bound); py++)
        for (var px = Math.Max(0, (int)x - bound); px <= Math.Min(Width - 1, (int)x + bound); px++)
        {
            var index = py * Width + px;
            if (depth > Depth[index] + 0.08f)
                continue;
            var dx = px - x;
            var dy = py - y;
            var glow = MathF.Exp(-(dx * dx + dy * dy) / (radius * radius)) * intensity;
            Pixels[index] += color * glow;
        }
    }

    public void Present(Canvas canvas, int x, int y, bool ascii, Rgb paper)
    {
        Span<Vector3> quadrants = stackalloc Vector3[4];
        for (var row = 0; row < Height / 4; row++)
        for (var col = 0; col < Width / 2; col++)
        {
            var index = row * 4 * Width + col * 2;
            quadrants[0] = (Pixels[index] + Pixels[index + Width]) * 0.5f;
            quadrants[1] = (Pixels[index + 1] + Pixels[index + Width + 1]) * 0.5f;
            index += Width * 2;
            quadrants[2] = (Pixels[index] + Pixels[index + Width]) * 0.5f;
            quadrants[3] = (Pixels[index + 1] + Pixels[index + Width + 1]) * 0.5f;
            if (ascii)
            {
                var average = (quadrants[0] + quadrants[1] + quadrants[2] + quadrants[3]) * 0.25f;
                var brightness = Vector3.Dot(average, new Vector3(0.2126f, 0.7152f, 0.0722f));
                var glyph = " .:-=+*#%@"[Math.Clamp((int)(brightness * 13), 0, 9)];
                canvas.Set(x + col, y + row, glyph, ToRgb(average * 1.4f), paper);
            }
            else
            {
                var mask = 3;
                var error = Fit(quadrants, mask, out var front, out var back);
                // Complementary masks describe the same partition with inverted colors.
                for (var candidate = 1; candidate < 8; candidate++)
                {
                    // Quiet gradients do not need changing quadrant partitions.
                    if (error < 0.0025f) break;
                    if (candidate == 3) continue;
                    var next = Fit(quadrants, candidate, out var foreground, out var background);
                    if (next >= error * 0.92f) continue;
                    (mask, error, front, back) = (candidate, next, foreground, background);
                }
                var fg = ToRgb(front);
                var bg = ToRgb(back);
                canvas.Set(x + col, y + row, fg == bg ? ' ' : Blocks[mask], fg, bg);
            }
        }
    }

    private static float Fit(ReadOnlySpan<Vector3> colors, int mask, out Vector3 foreground, out Vector3 background)
    {
        foreground = background = Vector3.Zero;
        var count = 0;
        for (var i = 0; i < 4; i++)
        {
            if ((mask & (1 << i)) != 0) { foreground += colors[i]; count++; }
            else background += colors[i];
        }
        foreground /= count;
        background /= 4 - count;
        var error = 0f;
        for (var i = 0; i < 4; i++)
            error += Vector3.DistanceSquared(colors[i], (mask & (1 << i)) != 0 ? foreground : background);
        return error;
    }

    private static Rgb ToRgb(Vector3 color)
    {
        // Tiny changes in dark gradients do not need a new escape sequence.
        static byte Channel(float value) => (byte)(Math.Clamp((int)(value * 127.5f), 0, 127) * 2);
        return new Rgb(Channel(color.X), Channel(color.Y), Channel(color.Z));
    }
}
