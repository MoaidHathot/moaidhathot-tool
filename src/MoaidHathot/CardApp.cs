using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using MoaidHathot.Rendering;

namespace MoaidHathot;

internal static class CardApp
{
    internal static bool UsePlainText(TerminalCapabilities capabilities) => capabilities.Colors == ColorMode.None;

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

        var capabilities = TerminalCapabilities.Detect(options.Display);
        if (UsePlainText(capabilities))
        {
            Console.WriteLine(Profile.PlainText);
            return 0;
        }
        var renderer = new CardRenderer(capabilities.Ascii);
        var state = new AppState
        {
            ThemeIndex = options.Theme, DemoIndex = options.DemoIndex,
            Paused = capabilities.ReducedMotion, About = options.About
        };
        if (!capabilities.Interactive || options.Once)
        {
            if (!TerminalSession.TryOpen(false, false, out var session))
            {
                Console.WriteLine(Profile.PlainText);
                return 0;
            }
            using (session)
            {
                var size = Console.IsOutputRedirected ? (Width: 120, Height: 40) : TerminalSession.Size();
                var frame = renderer.Render(options.Width ?? size.Width, options.Height ?? size.Height, state, true);
                var writer = new AnsiWriter(capabilities.Colors, capabilities.Hyperlinks);
                Console.Write(renderer.MaxScroll > 0 ? Profile.PlainText + Environment.NewLine : writer.Snapshot(frame));
                return 0;
            }
        }

        var tour = options.Tour;
        var noticeUntil = TimeSpan.Zero;
        var app = Stage.Create().WithDisplay(options.Display).ExitOnEscape(false);
        if (options.Duration.HasValue || tour) app.WithDuration(TimeSpan.FromSeconds(options.Duration ?? 12));
        app.Draw(frame =>
        {
            state.Time = 3 + frame.Seconds;
            foreach (var input in frame.Input.Events)
            {
                if (input is not KeyInput key) continue;
                var action = state.Handle(new ConsoleKeyInfo(key.Char, key.Key, key.Shift, key.Alt, key.Control), renderer.MaxScroll);
                if (key.Key is ConsoleKey.T or ConsoleKey.D1 or ConsoleKey.D2 or ConsoleKey.D3
                    or ConsoleKey.NumPad1 or ConsoleKey.NumPad2 or ConsoleKey.NumPad3
                    or ConsoleKey.D or ConsoleKey.LeftArrow or ConsoleKey.RightArrow) tour = false;
                if (action != InputAction.None)
                {
                    state.Notice = OpenLink(Profile.Links.Single(link => link.Action == action).Url);
                    noticeUntil = frame.Elapsed + TimeSpan.FromSeconds(4);
                }
            }
            if (state.Quit) { frame.Quit(); return; }
            if (state.Notice is not null)
            {
                if (frame.Elapsed >= noticeUntil) state.Notice = null;
                else frame.RedrawAfter(noticeUntil - frame.Elapsed);
            }
            if (tour && state.MotionActive)
                state.SelectTheme((options.Theme + (int)(frame.Seconds / 4)) % CardStyle.Palettes.Length);
            if (frame.Resized) state.RevealSelectedLink = state.SelectedLink >= 0;
            frame.Paused = !state.MotionActive;
            renderer.Draw(frame.Canvas, state, frame.Snapshot);
            frame.RequestNextFrame();
        });
        try { return await app.RunAsync(); }
        catch (IOException) { return 0; }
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
