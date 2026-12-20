using MoaidHathot.Rendering;
using Masrah;
using Xunit;

namespace MoaidHathot.Tests;

public sealed class CardTests
{
    [Theory]
    [InlineData(120, 40)]
    [InlineData(160, 50)]
    [InlineData(100, 38)]
    [InlineData(99, 37)]
    [InlineData(80, 24)]
    [InlineData(72, 24)]
    [InlineData(71, 24)]
    [InlineData(60, 20)]
    [InlineData(40, 18)]
    [InlineData(20, 8)]
    [InlineData(1, 1)]
    public void ResizingKeepsEveryCellWithinTheViewport(int width, int height)
    {
        var renderer = new CardRenderer();
        foreach (var demo in Enumerable.Range(0, DemoCatalog.Count))
        foreach (var theme in Enumerable.Range(0, 3))
        foreach (var view in new[] { "card", "help", "about" })
        {
            var frame = renderer.Render(width, height, new AppState
            {
                DemoIndex = demo, ThemeIndex = theme, Help = view == "help", About = view == "about"
            });
            Assert.Equal(width * height, frame.Cells.Length);
            Assert.All(frame.Cells, cell => Assert.False(char.IsControl(cell.Glyph)));
        }
    }

    [Theory]
    [InlineData(120, 40)]
    [InlineData(100, 38)]
    [InlineData(80, 24)]
    [InlineData(72, 24)]
    [InlineData(40, 18)]
    public void ProfileInformationIsVisibleAtSupportedCardSizes(int width, int height)
    {
        var renderer = new CardRenderer();
        foreach (var demo in Enumerable.Range(0, DemoCatalog.Count))
        {
            var text = renderer.Render(width, height, new AppState { DemoIndex = demo }).ToPlainText();
            foreach (var value in new[] { Profile.Name, Profile.Title, Profile.Company, Profile.Location,
                         Profile.GitHub, Profile.Website }.Concat(Profile.Interests))
                Assert.Contains(value, text);
            Assert.Equal(0, renderer.MaxScroll);
        }
    }

    [Fact]
    public void TinyTerminalCanScrollToEveryProfileField()
    {
        var renderer = new CardRenderer(true);
        var state = new AppState();
        var frame = renderer.Render(20, 8, state);
        Assert.True(renderer.MaxScroll > 0);
        var rows = new List<string>();
        for (var scroll = 0; scroll <= renderer.MaxScroll; scroll++)
        {
            state.Scroll = scroll;
            frame = renderer.Render(20, 8, state);
            rows.Add(new string(frame.Cells.Skip(22).Take(16).Select(c => c.Glyph).ToArray()));
        }
        for (var row = 2; row <= 4; row++)
            rows.Add(new string(frame.Cells.Skip(row * 20 + 2).Take(16).Select(c => c.Glyph).ToArray()));
        var joined = string.Concat(rows).Replace(" ", "");
        foreach (var value in new[] { Profile.Title, Profile.Company, Profile.Location, Profile.GitHub, Profile.Website, Profile.LinkedIn }
                     .Concat(Profile.Interests))
            Assert.Contains(value.Replace(" ", ""), joined);
    }

    [Fact]
    public void AsciiModeNeverRequiresUnicodeOrAFontExtension()
    {
        var renderer = new CardRenderer(true);
        foreach (var demo in Enumerable.Range(0, DemoCatalog.Count))
        foreach (var size in new[] { (120, 40), (80, 24), (40, 18), (20, 8) })
        {
            var frame = renderer.Render(size.Item1, size.Item2, new AppState { DemoIndex = demo });
            Assert.All(frame.Cells, cell => Assert.InRange((int)cell.Glyph, 32, 126));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void MotionChangesTheArtButKeepsTheInformationReadable(int demo)
    {
        var renderer = new CardRenderer();
        var before = renderer.Render(120, 40, new AppState { DemoIndex = demo, Time = 3 }).Cells.ToArray();
        var after = renderer.Render(120, 40, new AppState { DemoIndex = demo, Time = 4 });
        Assert.True(before.Zip(after.Cells).Count(pair => pair.First != pair.Second) > 150);
        Assert.Contains(Profile.Title, after.ToPlainText());
        Assert.Contains(Profile.GitHub, after.ToPlainText());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void PausedFramesAreIdenticalAndSendNoTerminalOutput(int demo)
    {
        var renderer = new CardRenderer();
        var state = new AppState { DemoIndex = demo, Paused = true };
        var writer = new AnsiWriter(ColorMode.TrueColor);
        Assert.NotEmpty(writer.Render(renderer.Render(120, 40, state)));
        Assert.Empty(writer.Render(renderer.Render(120, 40, state)));
    }

    [Fact]
    public void DiffWriterUpdatesOnlyChangedCellsAndClearsAfterResize()
    {
        var c = new Canvas(20, 8);
        c.Clear(Rgb.Hex(0x101020));
        var writer = new AnsiWriter(ColorMode.TrueColor);
        writer.Render(c);
        c.Set(5, 3, 'X', Rgb.Hex(0x00FFFF));
        var diff = writer.Render(c);
        Assert.Contains("\x1b[4;6H", diff);
        Assert.DoesNotContain("\x1b[2J", diff);
        Assert.EndsWith("X\x1b[0m", diff, StringComparison.Ordinal);
        Assert.Contains("\x1b[2J", writer.Render(new CardRenderer().Render(40, 18, new AppState())));
    }

    [Theory]
    [InlineData((int)ColorMode.TrueColor, "38;2;")]
    [InlineData((int)ColorMode.Ansi256, "38;5;")]
    public void ColorEncodingsMatchTheSelectedTerminalMode(int mode, string expected)
    {
        var frame = new CardRenderer().Render(80, 24, new AppState());
        Assert.Contains(expected, new AnsiWriter((ColorMode)mode).Snapshot(frame));
    }

    [Fact]
    public void LegacyColorsAvoidModernColorSequencesAndSnapshotsAvoidCursorControls()
    {
        var frame = new CardRenderer(true).Render(80, 24, new AppState(), true);
        var output = new AnsiWriter(ColorMode.Ansi16).Snapshot(frame);
        Assert.DoesNotContain("38;", output);
        Assert.DoesNotContain("48;", output);
        Assert.DoesNotContain("1049", output);
        Assert.DoesNotContain("?25", output);
        Assert.DoesNotContain("[2J", output);
    }

    [Fact]
    public void HyperlinksAreClosedBeforeReturningControlToTheTerminal()
    {
        var canvas = new Canvas(4, 1);
        canvas.Clear(default);
        canvas.Text(0, 0, "link", Rgb.Hex(0xFFFFFF), link: Profile.Website);
        var output = new AnsiWriter(ColorMode.TrueColor, true).Render(canvas);
        Assert.Contains($"\x1b]8;;{Profile.Website}\x1b\\", output);
        Assert.EndsWith("\x1b]8;;\x1b\\\x1b[0m", output, StringComparison.Ordinal);
        Assert.Contains("\x1b[?25h", TerminalSession.LeaveScreen);
        Assert.EndsWith("\x1b[?1049l", TerminalSession.LeaveScreen);
    }

    [Fact]
    public void EveryPaletteHasReadableBodyAndSecondaryText()
    {
        static double Luminance(Rgb c)
        {
            static double Linear(byte value) => value / 255.0 <= 0.04045
                ? value / 255.0 / 12.92 : Math.Pow((value / 255.0 + 0.055) / 1.055, 2.4);
            return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        }
        foreach (var theme in CardStyle.Palettes)
        {
            Assert.True((Luminance(theme.Text) + 0.05) / (Luminance(theme.Surface) + 0.05) >= 7);
            Assert.True((Luminance(theme.Muted) + 0.05) / (Luminance(theme.Surface) + 0.05) >= 4.5);
        }
    }

    [Fact]
    public void KeyboardNavigationHasPredictableActionsWithoutOpeningAnything()
    {
        var state = new AppState();
        static ConsoleKeyInfo Key(ConsoleKey key, char c = '\0') => new(c, key, false, false, false);
        state.Handle(Key(ConsoleKey.Tab), 0);
        Assert.Equal(InputAction.GitHub, state.Handle(Key(ConsoleKey.Enter), 0));
        state.Handle(Key(ConsoleKey.Tab), 0);
        Assert.Equal(InputAction.Website, state.Handle(Key(ConsoleKey.Enter), 0));
        state.Handle(Key(ConsoleKey.Tab), 0);
        Assert.Equal(InputAction.LinkedIn, state.Handle(Key(ConsoleKey.Enter), 0));
        state.Handle(new ConsoleKeyInfo('\t', ConsoleKey.Tab, true, false, false), 0);
        Assert.Equal(InputAction.Website, state.Handle(Key(ConsoleKey.Enter), 0));
        state.Handle(Key(ConsoleKey.T), 0);
        Assert.Equal(1, state.ThemeIndex);
        state.Handle(Key(ConsoleKey.Spacebar), 0);
        Assert.True(state.Paused);
        state.Handle(Key(ConsoleKey.Oem2, '?'), 0);
        Assert.True(state.Help);
        Assert.Equal(InputAction.None, state.Handle(Key(ConsoleKey.G), 0));
        state.Handle(Key(ConsoleKey.Escape), 0);
        Assert.False(state.Help);
        Assert.False(state.Quit);
        state.Handle(Key(ConsoleKey.Escape), 0);
        Assert.True(state.Quit);
    }
}
