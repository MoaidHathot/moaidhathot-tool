using System.Numerics;

namespace MoaidHathot.Rendering;

// An original, beveled, extruded MH monogram. Sphere tracing gives it real
// surface normals, depth occlusion and specular highlights rather than dots.
internal sealed class PrismScene
{
    private PixelSurface? surface;
    private Vector3[] backdrop = [];
    private bool[] edges = [];
    private static readonly Vector3 Camera = new(0, 0, 5);

    public void Draw(Canvas canvas, int x, int y, int columns, int rows, Theme theme,
        double time, bool ascii, Rgb paper, double entrance)
    {
        if (surface is null || surface.Width != columns * 2 || surface.Height != rows * 4)
        {
            surface = new PixelSurface(columns, rows);
            backdrop = new Vector3[surface.Pixels.Length];
            edges = new bool[surface.Pixels.Length];
        }
        var s = surface;
        var t = (float)time;
        var primary = PixelSurface.Color(theme.Primary);
        var secondary = PixelSurface.Color(theme.Secondary);
        var accent = PixelSurface.Color(theme.Accent);
        var background = PixelSurface.Color(paper);
        var scale = Math.Min(s.Width / 5.3f, s.Height / 3.6f) * (0.87f + 0.13f * (float)entrance);
        var centerX = s.Width * 0.5f;
        var centerY = s.Height * 0.43f;
        var lift = 0.06f + MathF.Sin(t * 0.65f) * 0.065f;
        var rotation = Matrix4x4.CreateRotationY(MathF.Sin(t * 0.28f) * 0.39f)
            * Matrix4x4.CreateRotationX(-0.12f + MathF.Sin(t * 0.23f) * 0.09f)
            * Matrix4x4.CreateRotationZ(MathF.Sin(t * 0.21f) * 0.025f);
        var inverse = Matrix4x4.Transpose(rotation);
        var origin = Vector3.Transform(Camera - new Vector3(0, lift, 0), inverse);
        var light = Vector3.Normalize(new Vector3(-0.6f + MathF.Sin(t * 0.5f) * 0.35f, 0.8f, 1.1f));
        var rimLight = Vector3.Normalize(new Vector3(0.8f, -0.1f, 0.55f));
        var lighting = new Lighting(rotation, inverse, origin, light, rimLight, primary, secondary, accent, t);
        var depths = s.Depth;

        for (var py = 0; py < s.Height; py++)
        for (var px = 0; px < s.Width; px++)
        {
            var index = py * s.Width + px;
            var screenX = (px + 0.5f - centerX) / scale;
            var screenY = (centerY - py - 0.5f) / scale;
            var direction = Vector3.Normalize(new Vector3(screenX, screenY, -5));
            var color = Background(screenX, screenY, primary, secondary, background, t);
            if (direction.Y < -0.015f)
            {
                var ground = Camera + direction * (-1.20f / direction.Y);
                var falloff = MathF.Exp(-MathF.Abs(ground.Z) * 0.40f) * MathF.Max(0, 1 - MathF.Abs(ground.X) / 7);
                var gx = GridDistance(ground.X * 0.75f);
                var gz = GridDistance((ground.Z + t * 0.20f) * 0.75f);
                var lineWidth = Math.Clamp(0.018f + MathF.Abs(ground.Z - 5) * 0.003f, 0.018f, 0.07f);
                var line = MathF.Max(0, 1 - MathF.Min(gx, gz) / lineWidth);
                color += secondary * (line * falloff * 0.24f);
            }
            backdrop[index] = color;
            s.Pixels[index] = Trace(direction, lighting, out var shaded, out var distance) ? shaded : color;
            depths[index] = distance;
        }

        // Supersample only silhouettes and depth discontinuities. Subpixel movement
        // becomes a gentle coverage change instead of a whole pixel snapping on/off.
        Array.Clear(edges);
        for (var py = 1; py < s.Height - 1; py++)
        for (var px = 1; px < s.Width - 1; px++)
        {
            var index = py * s.Width + px;
            var depth = depths[index];
            edges[index] = Edge(depth, depths[index - 1]) || Edge(depth, depths[index + 1])
                || Edge(depth, depths[index - s.Width]) || Edge(depth, depths[index + s.Width]);
        }
        for (var py = 1; py < s.Height - 1; py++)
        for (var px = 1; px < s.Width - 1; px++)
        {
            var index = py * s.Width + px;
            if (!edges[index]) continue;
            var sum = Vector3.Zero;
            var nearest = float.PositiveInfinity;
            for (var sy = 0; sy < 2; sy++)
            for (var sx = 0; sx < 2; sx++)
            {
                var ray = Vector3.Normalize(new Vector3((px + 0.25f + sx * 0.5f - centerX) / scale,
                    (centerY - py - 0.25f - sy * 0.5f) / scale, -5));
                sum += Trace(ray, lighting, out var color, out var distance) ? color : backdrop[index];
                nearest = MathF.Min(nearest, distance);
            }
            s.Pixels[index] = sum * 0.25f;
            depths[index] = nearest;
        }

        // A soft screen-space reflection follows the actual shaded emblem.
        for (var py = 0; py < s.Height * 0.66f; py++)
        for (var px = 0; px < s.Width; px++)
        {
            var index = py * s.Width + px;
            if (!float.IsFinite(s.Depth[index])) continue;
            var reflectedY = s.Height * 0.76f + (s.Height * 0.65f - py) * 0.38f;
            var reflectedX = centerX + (px - centerX) * 0.94f + MathF.Sin(reflectedY * 0.2f - t * 0.5f) * 0.5f;
            var reflection = Vector3.Max(s.Pixels[index] - backdrop[index], Vector3.Zero);
            s.Glow(reflectedX, reflectedY, reflection, 0.8f, 0.065f);
        }

        // Overlapping eased rings have no bright discontinuity when a cycle wraps.
        for (var py = (int)(s.Height * 0.65f); py < s.Height; py++)
        for (var px = 0; px < s.Width; px++)
        {
            var dx = (px - centerX) / (scale * 1.8f);
            var dy = (py - s.Height * 0.82f) / (scale * 0.18f);
            var radius = MathF.Sqrt(dx * dx + dy * dy);
            var pool = MathF.Exp(-(dx * dx * 2.5f + dy * dy)) * 0.23f;
            var pulse = 0f;
            for (var ring = 0; ring < 2; ring++)
            {
                var phase = (t * 0.16f + ring * 0.5f) % 1;
                var envelope = MathF.Pow(MathF.Sin(phase * MathF.PI), 2);
                pulse += MathF.Exp(-MathF.Pow(radius - (0.2f + phase * 1.15f), 2) * 160) * envelope * 0.14f;
            }
            s.Pixels[py * s.Width + px] += primary * (pool + pulse);
        }

        for (var orbit = 0; orbit < 2; orbit++)
        {
            var travel = t * (orbit == 0 ? 0.52f : -0.39f) + orbit * 2.3f;
            for (var step = 0; step < 360; step++)
            {
                var angle = step / 360f * MathF.Tau;
                var point = Orbit(angle, orbit);
                var projected = Project(point, centerX, centerY, scale);
                var head = PositiveModulo(travel - angle, MathF.Tau);
                var trail = MathF.Max(0, 1 - head / 0.85f);
                var color = orbit == 0 ? primary : accent;
                s.Glow(projected.X, projected.Y, color, 0.65f, 0.08f + trail * 0.44f, projected.Z);
            }
            var tip = Project(Orbit(travel, orbit), centerX, centerY, scale);
            var tint = orbit == 0 ? primary : accent;
            s.Glow(tip.X, tip.Y, tint, 3.0f, 0.27f, tip.Z);
            s.Glow(tip.X, tip.Y, Vector3.One, 0.9f, 1.25f, tip.Z);
        }

        for (var i = 0; i < 22; i++)
        {
            var angle = i * 2.39996f + t * (i % 2 == 0 ? 0.025f : -0.018f);
            var radius = 1.8f + i % 5 * 0.18f;
            var px = centerX + MathF.Cos(angle) * radius * scale;
            var py = centerY + MathF.Sin(angle) * scale * 1.3f;
            var strength = 0.11f + 0.18f * MathF.Pow((MathF.Sin(t * 0.8f + i) + 1) * 0.5f, 3);
            s.Glow(px, py, i % 3 == 0 ? accent : secondary, 0.65f, strength, 7);
        }
        s.Present(canvas, x, y, paper);
    }

    private readonly record struct Lighting(Matrix4x4 Rotation, Matrix4x4 Inverse, Vector3 Origin,
        Vector3 Key, Vector3 Rim, Vector3 Primary, Vector3 Secondary, Vector3 Accent, float Time);

    private static bool Trace(Vector3 direction, in Lighting lighting, out Vector3 color, out float distance)
    {
        color = Vector3.Zero;
        distance = float.PositiveInfinity;
        var ray = Vector3.TransformNormal(direction, lighting.Inverse);
        // The local extrusion including bevel and hit tolerance fits |z| < .28.
        // Reject rays whose entire slab segment misses the expanded stroke bounds.
        // Keep the original sphere entry for surviving rays to preserve coverage.
        if (ray.Z >= 0) return false;
        var entry = (.28f - lighting.Origin.Z) / ray.Z;
        var exit = (-.28f - lighting.Origin.Z) / ray.Z;
        var nearPoint = lighting.Origin + ray * entry;
        var farPoint = lighting.Origin + ray * exit;
        var min = Vector3.Min(nearPoint, farPoint);
        var max = Vector3.Max(nearPoint, farPoint);
        if (min.Y > .91f || max.Y < -.84f || min.X > 1.59f || max.X < -1.57f || min.X > -.09f && max.X < .15f)
            return false;
        var b = Vector3.Dot(lighting.Origin, ray);
        var discriminant = b * b - (lighting.Origin.LengthSquared() - 3.6f);
        if (discriminant <= 0) return false;
        var root = MathF.Sqrt(discriminant);
        var travel = -b - root;
        var far = MathF.Min(-b + root, exit);
        for (var step = 0; step < 44 && travel < far; step++)
        {
            var point = lighting.Origin + ray * travel;
            var gap = Distance(point);
            if (gap >= 0.0025f) { travel += MathF.Max(0.001f, gap * 0.92f); continue; }
            var normal = Vector3.TransformNormal(Normal(point), lighting.Rotation);
            var view = -direction;
            var diffuse = 0.22f + 0.69f * MathF.Max(0, Vector3.Dot(normal, lighting.Key))
                + 0.14f * MathF.Max(0, Vector3.Dot(normal, lighting.Rim));
            var half = Vector3.Normalize(lighting.Key + view);
            var specular = MathF.Pow(MathF.Max(0, Vector3.Dot(normal, half)), 56) * 0.60f;
            var fresnel = MathF.Pow(1 - MathF.Max(0, Vector3.Dot(normal, view)), 3);
            var material = Vector3.Lerp(lighting.Primary, lighting.Secondary, Math.Clamp((point.X + 1.6f) / 3.2f, 0, 1));
            var sheen = MathF.Exp(-MathF.Pow(point.X + point.Y * 0.35f - MathF.Sin(lighting.Time * 0.45f) * 2.2f, 2) * 10);
            color = material * diffuse + Vector3.One * (specular + sheen * 0.065f) + lighting.Accent * fresnel * 0.27f;
            distance = travel;
            return true;
        }
        return false;
    }

    private static bool Edge(float a, float b) => float.IsFinite(a) != float.IsFinite(b)
        || (float.IsFinite(a) && MathF.Abs(a - b) > 0.12f);

    private static Vector3 Background(float x, float y, Vector3 primary, Vector3 secondary, Vector3 paper, float time)
    {
        var halo = MathF.Exp(-(x * x * 0.62f + y * y * 1.6f));
        var sweep = 0.5f + 0.5f * MathF.Sin(MathF.Atan2(y, x) * 2 - time * 0.2f);
        return paper + Vector3.Lerp(primary, secondary, sweep) * halo * 0.065f;
    }

    private static Vector3 Orbit(float angle, int orbit)
    {
        var x = MathF.Cos(angle) * (orbit == 0 ? 2.15f : 2.0f);
        var z = MathF.Sin(angle) * 0.95f;
        return new Vector3(x, x * (orbit == 0 ? 0.20f : -0.22f) + z * 0.28f, z);
    }

    private static Vector3 Project(Vector3 point, float centerX, float centerY, float scale)
    {
        var perspective = 5 / (5 - point.Z);
        return new Vector3(centerX + point.X * scale * perspective,
            centerY - point.Y * scale * perspective, Vector3.Distance(Camera, point));
    }

    private static float Distance(Vector3 point)
    {
        // All four uprights have the same endpoints in Y. Evaluate the
        // common projection once and use only the nearest upright in X.
        float x = point.X, y = point.Y;
        float dx = MathF.Min(MathF.Min(MathF.Abs(x + 1.38f), MathF.Abs(x + .28f)),
            MathF.Min(MathF.Abs(x - .34f), MathF.Abs(x - 1.40f)));
        float dy = y - Math.Clamp(y, -.65f, .72f);
        var best = dx * dx + dy * dy;
        if (x < -.28f)
        {
            // The M diagonals mirror each other about their shared tip.
            var local = new Vector2(MathF.Abs(x + .83f), y - .05f);
            var stroke = new Vector2(.55f, .67f);
            var along = Math.Clamp(Vector2.Dot(local, stroke) / stroke.LengthSquared(), 0, 1);
            best = MathF.Min(best, Vector2.DistanceSquared(local, stroke * along));
        }
        else if (x > .34f && x < 1.40f)
        {
            float cross = y - .04f;
            best = MathF.Min(best, cross * cross);
        }
        var q = new Vector2(MathF.Sqrt(best) - 0.13f, MathF.Abs(point.Z) - 0.22f);
        return Vector2.Max(q, Vector2.Zero).Length() + MathF.Min(MathF.Max(q.X, q.Y), 0) - 0.055f;
    }

    private static Vector3 Normal(Vector3 point)
    {
        const float epsilon = 0.003f;
        var x = new Vector3(epsilon, 0, 0);
        var y = new Vector3(0, epsilon, 0);
        var z = new Vector3(0, 0, epsilon);
        return Vector3.Normalize(new Vector3(Distance(point + x) - Distance(point - x),
            Distance(point + y) - Distance(point - y), Distance(point + z) - Distance(point - z)));
    }

    private static float GridDistance(float value) => MathF.Abs(value - MathF.Round(value));
    private static float PositiveModulo(float value, float modulus) => (value % modulus + modulus) % modulus;
}
