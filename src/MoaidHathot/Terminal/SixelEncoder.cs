using System.Numerics;
using System.Text;
using MoaidHathot.Rendering;

namespace MoaidHathot.Terminal;

// A standard 256-color Sixel encoder, including explicit raster dimensions,
// RGB palette definitions, six-row bit planes, carriage returns and RLE.
// No external encoder, image library, or executable is needed at runtime.
internal sealed class SixelEncoder
{
    private readonly PortraitImage image;
    private readonly Rgb[] palette;
    private readonly byte[] lookup = new byte[32 * 32 * 32];
    private readonly Dictionary<(int Width, int Height), string> cache = new();

    public SixelEncoder(PortraitImage image)
    {
        this.image = image;
        palette = BuildPalette(image);
        for (var r = 0; r < 32; r++)
        for (var g = 0; g < 32; g++)
        for (var b = 0; b < 32; b++)
        {
            var color = new Rgb((byte)(r * 8 + 4), (byte)(g * 8 + 4), (byte)(b * 8 + 4));
            var best = 0;
            var distance = int.MaxValue;
            for (var i = 0; i < palette.Length; i++)
            {
                var p = palette[i];
                var error = (color.R - p.R) * (color.R - p.R) + (color.G - p.G) * (color.G - p.G)
                    + (color.B - p.B) * (color.B - p.B);
                if (error < distance) { distance = error; best = i; }
            }
            lookup[r * 1024 + g * 32 + b] = (byte)best;
        }
    }

    public string Encode(int width, int height)
    {
        if (width is < 1 or > 2048 || height is < 1 or > 2048)
            throw new ArgumentOutOfRangeException(nameof(width), "Sixel dimensions must be between 1 and 2048 pixels.");
        if (cache.TryGetValue((width, height), out var saved)) return saved;
        var indices = new byte[width * height];
        var side = Math.Min(width, height);
        var left = (width - side) / 2f;
        var top = (height - side) / 2f;
        var matte = PixelSurface.Color(PortraitRenderer.NativeMatte);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var u = (x + 0.5f - left) / side;
            var v = (y + 0.5f - top) / side;
            if (u is < 0 or > 1 || v is < 0 or > 1) continue;
            var qx = MathF.Max(0, MathF.Abs(u - 0.5f) - 0.37f);
            var qy = MathF.Max(0, MathF.Abs(v - 0.5f) - 0.37f);
            var coverage = Math.Clamp((0.13f - MathF.Sqrt(qx * qx + qy * qy)) * side + 0.5f, 0, 1);
            if (coverage <= 0) continue;
            var color = Vector3.Lerp(matte, image.Sample(u, v), coverage) * 255;
            var r = Math.Clamp((int)MathF.Round(color.X), 0, 255);
            var g = Math.Clamp((int)MathF.Round(color.Y), 0, 255);
            var b = Math.Clamp((int)MathF.Round(color.Z), 0, 255);
            indices[y * width + x] = lookup[(r >> 3) * 1024 + (g >> 3) * 32 + (b >> 3)];
        }

        var output = new StringBuilder(width * height);
        output.Append("\x1bP0;1;0q\"1;1;").Append(width).Append(';').Append(height);
        for (var i = 0; i < palette.Length; i++)
        {
            var color = palette[i];
            output.Append('#').Append(i).Append(";2;").Append(Percent(color.R)).Append(';')
                .Append(Percent(color.G)).Append(';').Append(Percent(color.B));
        }
        var masks = new byte[palette.Length * width];
        var used = new bool[palette.Length];
        for (var row = 0; row < height; row += 6)
        {
            Array.Clear(masks);
            Array.Clear(used);
            for (var dy = 0; dy < 6 && row + dy < height; dy++)
            for (var x = 0; x < width; x++)
            {
                var index = indices[(row + dy) * width + x];
                masks[index * width + x] |= (byte)(1 << dy);
                used[index] = true;
            }
            var first = true;
            for (var color = 0; color < palette.Length; color++)
            {
                if (!used[color]) continue;
                if (!first) output.Append('$');
                first = false;
                output.Append('#').Append(color);
                var offset = color * width;
                var last = width - 1;
                while (last > 0 && masks[offset + last] == 0) last--;
                for (var x = 0; x <= last;)
                {
                    var value = masks[offset + x];
                    var run = 1;
                    while (x + run <= last && masks[offset + x + run] == value) run++;
                    var symbol = (char)('?' + value);
                    if (run >= 4) output.Append('!').Append(run).Append(symbol);
                    else output.Append(symbol, run);
                    x += run;
                }
            }
            if (row + 6 < height) output.Append('-');
        }
        output.Append("\x1b\\");
        var encoded = output.ToString();
        // A handful of layouts/zooms is enough; avoid retaining every resize.
        if (cache.Count >= 8) cache.Clear();
        cache[(width, height)] = encoded;
        return encoded;
    }

    private static int Percent(byte value) => (value * 100 + 127) / 255;
    private sealed record Bin(int R, int G, int B, int Count);

    private sealed class Box(List<Bin> bins)
    {
        public List<Bin> Bins { get; } = bins;
        public int Axis { get; private set; }
        public long Score { get; private set; }
        public int Count { get; private set; }

        public void Measure()
        {
            Count = Bins.Sum(b => b.Count);
            var ranges = new[] { Bins.Max(b => b.R) - Bins.Min(b => b.R),
                Bins.Max(b => b.G) - Bins.Min(b => b.G), Bins.Max(b => b.B) - Bins.Min(b => b.B) };
            Axis = Array.IndexOf(ranges, ranges.Max());
            Score = Bins.Count > 1 ? (long)Count * ranges[Axis] * ranges[Axis] : 0;
        }

        public Rgb Average() => new((byte)(Bins.Sum(b => (long)b.R * b.Count) / Count),
            (byte)(Bins.Sum(b => (long)b.G * b.Count) / Count), (byte)(Bins.Sum(b => (long)b.B * b.Count) / Count));
    }

    private static Rgb[] BuildPalette(PortraitImage image)
    {
        var counts = new int[32768];
        var red = new long[32768];
        var green = new long[32768];
        var blue = new long[32768];
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
        {
            var c = image.GetPixel(x, y);
            var i = (c.R >> 3) * 1024 + (c.G >> 3) * 32 + (c.B >> 3);
            counts[i]++;
            red[i] += c.R;
            green[i] += c.G;
            blue[i] += c.B;
        }
        var bins = new List<Bin>();
        for (var i = 0; i < counts.Length; i++)
            if (counts[i] > 0)
                bins.Add(new Bin((int)(red[i] / counts[i]), (int)(green[i] / counts[i]), (int)(blue[i] / counts[i]), counts[i]));
        var boxes = new List<Box> { new(bins) };
        boxes[0].Measure();
        while (boxes.Count < 255)
        {
            var largest = boxes.MaxBy(b => b.Score)!;
            if (largest.Score == 0) break;
            largest.Bins.Sort((a, b) => largest.Axis switch { 0 => a.R.CompareTo(b.R), 1 => a.G.CompareTo(b.G), _ => a.B.CompareTo(b.B) });
            var sum = 0;
            var split = 0;
            while (split < largest.Bins.Count - 1 && sum < largest.Count / 2)
                sum += largest.Bins[split++].Count;
            split = Math.Clamp(split, 1, largest.Bins.Count - 1);
            var a = new Box(largest.Bins.GetRange(0, split));
            var b = new Box(largest.Bins.GetRange(split, largest.Bins.Count - split));
            a.Measure();
            b.Measure();
            boxes.Remove(largest);
            boxes.Add(a);
            boxes.Add(b);
        }
        return [PortraitRenderer.NativeMatte, .. boxes.Select(b => b.Average())];
    }
}
