#:property PublishAot=false

// Development-only renderer benchmark. Run from the repository root:
// dotnet run tools/measure-rendering.cs
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;

var root = Environment.CurrentDirectory;
var path = args.Length > 0 ? args[0] : Path.Combine(root, "src/MoaidHathot/bin/Release/net10.0/MoaidHathot.dll");
var assembly = Assembly.LoadFrom(Path.GetFullPath(path));
var stateType = assembly.GetType("MoaidHathot.AppState", true)!;
var rendererType = assembly.GetType("MoaidHathot.Rendering.CardRenderer", true)!;
var writerType = assembly.GetType("MoaidHathot.Terminal.AnsiWriter", true)!;
var modeType = assembly.GetType("MoaidHathot.Terminal.ColorMode", true)!;
var render = rendererType.GetMethod("Render")!;
var encode = writerType.GetMethod("Render")!;
var time = stateType.GetProperty("Time")!;
var reports = new List<object>();
foreach (var (width, height) in new[] { (119, 40), (79, 24) })
{
    var state = Activator.CreateInstance(stateType)!;
    var renderer = Activator.CreateInstance(rendererType, [false])!;
    var writer = Activator.CreateInstance(writerType, [Enum.Parse(modeType, "TrueColor"), true, true])!;
    var timings = new List<double>();
    long bytes = 0;
    for (var frame = 0; frame < 180; frame++)
    {
        time.SetValue(state, 3 + frame / 60.0);
        var started = Stopwatch.GetTimestamp();
        var canvas = render.Invoke(renderer, [width, height, state, false]);
        var ansi = (string)encode.Invoke(writer, [canvas])!;
        var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        if (frame < 30) continue;
        timings.Add(elapsed);
        bytes += Encoding.UTF8.GetByteCount(ansi);
    }
    timings.Sort();
    var median = timings[timings.Count / 2];
    var p95 = timings[(int)(timings.Count * 0.95)];
    Console.WriteLine($"{width}x{height}: render + ANSI median {median:F2} ms, P95 {p95:F2} ms (60 FPS budget: 16.67 ms)");
    reports.Add(new
    {
        width, height, samples = timings.Count, medianMilliseconds = median, p95Milliseconds = p95,
        averageBytesPerFrame = bytes / timings.Count,
        measurement = "CPU rendering and ANSI encoding; excludes terminal transport and display"
    });
}
Directory.CreateDirectory(Path.Combine(root, "artifacts/preview"));
File.WriteAllText(Path.Combine(root, "artifacts/preview/rendering-metrics.json"),
    JsonSerializer.Serialize(reports, new JsonSerializerOptions { WriteIndented = true }) + "\n");
