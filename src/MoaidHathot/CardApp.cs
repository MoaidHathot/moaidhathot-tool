using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using MoaidHathot.Rendering;
using MoaidHathot.Terminal;

namespace MoaidHathot;

internal static class CardApp
{
    public static async Task<int> RunAsync(string[] args)
    {
        AppOptions options;
        try { options = AppOptions.Parse(args); }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }

        if (options.Help) { Console.WriteLine(AppOptions.Usage); return 0; }
        if (options.Version)
        {
            var version = typeof(CardApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            Console.WriteLine($"MoaidHathot {version?.Split('+')[0]}");
            return 0;
        }
        if (options.Json)
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                name = Profile.Name, title = Profile.Title, company = Profile.Company,
                location = Profile.Location, interests = Profile.Interests,
                github = Profile.GitHub, website = Profile.Website, linkedin = Profile.LinkedIn,
                portrait = Profile.PortraitSource, tagline = Profile.Tagline, bio = Profile.Bio,
                highlights = Profile.Highlights, projects = Profile.Projects
            }, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            return 0;
        }

        var capabilities = TerminalCapabilities.Detect(options);
        if (capabilities.Colors == ColorMode.None)
        {
            Console.WriteLine(Profile.PlainText);
            return 0;
        }
        var live = capabilities.Interactive && !options.Once;
        if (!TerminalSession.TryOpen(live, out var session))
        {
            Console.WriteLine(Profile.PlainText);
            return 0;
        }
        using (session)
        {
            try
            {
                var renderer = new CardRenderer(capabilities.Ascii);
                var writer = new AnsiWriter(capabilities.Colors, capabilities.Hyperlinks, capabilities.SynchronizedUpdates);
                var state = new AppState
                {
                    ThemeIndex = options.Theme, DemoIndex = options.DemoIndex,
                    Paused = capabilities.ReducedMotion, About = options.About
                };
                if (!live)
                {
                    var size = Console.IsOutputRedirected ? (Width: 120, Height: 40) : TerminalSession.Size();
                    var frame = renderer.Render(options.Width ?? size.Width, options.Height ?? size.Height, state, true);
                    // A non-interactive snapshot cannot scroll. Preserve every profile field.
                    Console.Write(renderer.MaxScroll > 0 ? Profile.PlainText + Environment.NewLine : writer.Snapshot(frame));
                    return 0;
                }
                return await AnimateAsync(options, renderer, writer, state, session, capabilities);
            }
            catch (IOException)
            {
                // Closing a terminal or a downstream pipe is a normal way to end the card.
                return 0;
            }
        }
    }

    private static async Task<int> AnimateAsync(AppOptions options, CardRenderer renderer, AnsiWriter writer, AppState state,
        TerminalSession session, TerminalCapabilities capabilities)
    {
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += handler;
        try
        {
            var watch = Stopwatch.StartNew();
            var reports = new TerminalReports();
            var input = new TerminalInput(reports);
            var imageQueries = !capabilities.Ascii && options.Image != "blocks";
            var reportRevision = -1;
            if (imageQueries)
            {
                input.ExpectReports(0.35);
                Console.Write(TerminalReports.Query);
            }
            var previous = watch.Elapsed.TotalSeconds;
            var previousSize = (Width: 0, Height: 0);
            var pacer = new FramePacer(options.Fps);
            var noticeUntil = 0.0;
            var duration = options.Duration ?? (options.Tour ? 12 : double.PositiveInfinity);
            var tour = options.Tour;
            var tourTime = 0.0;
            var dirty = true;
            while (!state.Quit && !cancellation.IsCancellationRequested && watch.Elapsed.TotalSeconds < duration)
            {
                var now = watch.Elapsed.TotalSeconds;
                var elapsed = Math.Min(0.1, now - previous);
                previous = now;
                if (state.MotionActive)
                {
                    state.Time += elapsed;
                    tourTime += elapsed;
                }
                input.Pump(now);
                while (input.TryRead(out var received))
                {
                    var key = AppState.NormalizeKey(received);
                    var action = state.Handle(key, renderer.MaxScroll);
                    dirty = true;
                    if (key.Key is ConsoleKey.T or ConsoleKey.D1 or ConsoleKey.D2 or ConsoleKey.D3
                        or ConsoleKey.NumPad1 or ConsoleKey.NumPad2 or ConsoleKey.NumPad3
                        or ConsoleKey.D or ConsoleKey.LeftArrow or ConsoleKey.RightArrow)
                        tour = false;
                    if (action != InputAction.None)
                    {
                        state.Notice = OpenLink(Profile.Links.Single(link => link.Action == action).Url);
                        noticeUntil = now + 4;
                    }
                }
                if (state.Quit)
                    break;
                if (state.Notice is not null && now >= noticeUntil)
                {
                    state.Notice = null;
                    dirty = true;
                }
                if (tour && state.MotionActive)
                    state.SelectTheme((options.Theme + (int)(tourTime / 4)) % Theme.All.Length);
                if (reports.Revision != reportRevision)
                {
                    reportRevision = reports.Revision;
                    renderer.NativePortrait = reports.UseSixel(options, capabilities.Ascii);
                    writer.ImagePixels = reports.ImagePixels(options);
                    writer.SixelDisplayMode = reports.SixelDisplayMode;
                    dirty = true;
                }
                var size = TerminalSession.Size();
                if (size != previousSize)
                {
                    if (imageQueries && previousSize.Width != 0)
                    {
                        input.ExpectReports(now + 0.35);
                        reports.ExpectSizeReply();
                        renderer.NativePortrait = reports.UseSixel(options, capabilities.Ascii);
                        Console.Write(TerminalReports.SizeQuery);
                    }
                    previousSize = size;
                    state.RevealSelectedLink = state.SelectedLink >= 0;
                    dirty = true;
                }
                if (dirty || (state.MotionActive && pacer.IsDue(now)))
                {
                    var frame = renderer.Render(size.Width, size.Height, state);
                    var update = writer.Render(frame);
                    if (writer.EmittedNativeImage)
                        session.RestoreSixelMode = writer.RestoreSixelMode;
                    if (update.Length > 0)
                        Console.Write(update);
                    dirty = false;
                    pacer.Presented(watch.Elapsed.TotalSeconds);
                }
                await Task.Delay(pacer.PollDelay(watch.Elapsed.TotalSeconds, state.MotionActive), cancellation.Token);
            }
            return cancellation.IsCancellationRequested ? 130 : 0;
        }
        catch (OperationCanceledException) { return 130; }
        finally { Console.CancelKeyPress -= handler; }
    }

    private static string OpenLink(string url)
    {
        try
        {
            ProcessStartInfo start;
            if (OperatingSystem.IsWindows())
                start = new ProcessStartInfo(url) { UseShellExecute = true };
            else
            {
                start = new ProcessStartInfo(OperatingSystem.IsMacOS() ? "open" : "xdg-open")
                {
                    UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true
                };
                start.ArgumentList.Add(url);
            }
            using var process = Process.Start(start);
            return $"Opening {url}";
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return $"Open in your browser: {url}";
        }
    }
}
