using System.Text.RegularExpressions;
using MoaidHathot.Rendering;
using Masrah;
using Xunit;

namespace MoaidHathot.Tests;

public sealed class SixelTests
{
    [Theory]
    [InlineData("?61;4;6;22c", true)]
    [InlineData("?62;4;6c", true)]
    [InlineData("?65;6;22c", false)]
    [InlineData("?1;2c", false)]
    [InlineData("?4;6c", false)]
    [InlineData("?65;104;6c", false)]
    public void DetectionUsesTheSixelFeatureRatherThanTheTerminalNameOrId(string response, bool expected)
    {
        var reports = new TerminalReports();
        Assert.True(reports.Accept(response));
        reports.Accept("6;20;10t");
        Assert.Equal(expected, reports.UseSixel(AppOptions.Parse([]).Display, false));
    }

    [Fact]
    public void SizeReportsUseHeightThenWidthAndAreRefreshedAfterAResize()
    {
        var reports = new TerminalReports();
        var options = AppOptions.Parse([]).Display;
        reports.Accept("?61;4c");
        Assert.False(reports.UseSixel(options, false));
        reports.Accept("6;20;10t");
        Assert.Equal(new CellPixels(10, 20), reports.ImagePixels(options));
        Assert.True(reports.UseSixel(options, false));
        reports.ExpectSizeReply();
        Assert.False(reports.UseSixel(options, false));
        reports.Accept("6;24;12t");
        Assert.True(reports.UseSixel(options, false));
        Assert.Equal(new CellPixels(12, 24), reports.ImagePixels(options));
        reports.Accept("?80;1$y");
        Assert.True(reports.SixelDisplayMode);
        reports.Accept("?80;2$y");
        Assert.False(reports.SixelDisplayMode);
    }

    [Theory]
    [InlineData("6;0;0t")]
    [InlineData("6;9999999999999;10t")]
    [InlineData("6;-20;10t")]
    [InlineData("6;20;10;12t")]
    public void MalformedPixelReportsCannotEnableOrOversizeAnImage(string response)
    {
        var reports = new TerminalReports();
        reports.Accept("?61;4c");
        reports.Accept(response);
        Assert.False(reports.UseSixel(AppOptions.Parse([]).Display, false));
    }

    [Fact]
    public void AutomaticPortraitUsesOnlyNegotiatedSixelOrTheBlockFallback()
    {
        var display = AppOptions.Parse([]).Display;
        var reports = new TerminalReports();
        string? Env(string key) => key switch
        {
            "TERM" => "xterm-kitty", "KITTY_WINDOW_ID" => "1", "TERM_PROGRAM" => "iTerm.app", _ => null
        };
        var caps = TerminalCapabilities.Detect(display, false, false, false, Env);
        ImageProtocol? Active() => NativeImageProtocol.Resolve(display, caps, reports, Env);
        Assert.Null(Active());
        reports.Accept("?62;4c");
        Assert.Null(Active());
        reports.Accept("6;21;9t");
        Assert.Equal(ImageProtocol.Sixel, Active());
        reports.ExpectSizeReply();
        Assert.Null(Active());
    }

    [Fact]
    public void ExplicitModesAndAsciiHavePredictablePrecedence()
    {
        var reports = new TerminalReports();
        Assert.True(reports.UseSixel(AppOptions.Parse(["--image", "sixel"]).Display, false));
        Assert.False(reports.UseSixel(AppOptions.Parse(["--image", "sixel"]).Display, true));
        reports.Accept("?61;4c");
        reports.Accept("6;20;10t");
        Assert.False(reports.UseSixel(AppOptions.Parse(["--image", "blocks"]).Display, false));
        Assert.Equal(new CellPixels(11, 22), reports.ImagePixels(AppOptions.Parse(["--cell-size", "11x22"]).Display));
    }

    [Theory]
    [InlineData("--image", "invalid")]
    [InlineData("--cell-size", "0x0")]
    [InlineData("--cell-size", "1x99999")]
    [InlineData("--cell-size", "1;2")]
    public void InvalidImageOptionsFailBeforeTerminalSetup(string option, string value)
        => Assert.Throws<ArgumentException>(() => AppOptions.Parse([option, value]));

    [Fact]
    public void FragmentedRepliesNeverBecomeShortcutsAndTypedKeysArePreserved()
    {
        var reports = new TerminalReports();
        var input = new TerminalInput(reports);
        input.ExpectReports(0.35);
        Feed(input, "t", 0);
        Feed(input, "\x1b[?61;4;", 0.1);
        input.Expire(0.2);
        Feed(input, "6;22c", 0.25);
        Feed(input, "a\x1b[6;20;10t\x1b[?80;1$yq", 0.3);
        var keys = new List<char>();
        while (input.TryRead(out var key)) keys.Add(Assert.IsType<KeyInput>(key).Char);
        Assert.Equal(['t', 'a', 'q'], keys);
        Assert.True(reports.Sixel);
        Assert.Equal(new CellPixels(10, 20), reports.Pixels);
        Assert.True(reports.SixelDisplayMode);
    }

    [Fact]
    public void DelayedRepliesAreConsumedAfterTheInitialProbeWindow()
    {
        var reports = new TerminalReports();
        var input = new TerminalInput(reports);
        Feed(input, "\x1b[?61;4c\x1b[6;20;10t", 2);
        Assert.False(input.TryRead(out _));
        Assert.True(reports.UseSixel(AppOptions.Parse([]).Display, false));
    }

    [Fact]
    public void StandaloneEscapeAndRawNavigationStillWork()
    {
        var input = new TerminalInput(new TerminalReports());
        Feed(input, "\x1b", 0);
        input.Expire(0.1);
        Assert.True(input.TryRead(out var escape));
        Assert.Equal(ConsoleKey.Escape, Assert.IsType<KeyInput>(escape).Key);
        Feed(input, "\x1b[D\x1b[C\x1b[Z", 1);
        Assert.True(input.TryRead(out var left));
        Assert.Equal(ConsoleKey.LeftArrow, Assert.IsType<KeyInput>(left).Key);
        Assert.True(input.TryRead(out var right));
        Assert.Equal(ConsoleKey.RightArrow, Assert.IsType<KeyInput>(right).Key);
        Assert.True(input.TryRead(out var tab));
        Assert.Equal(ConsoleKey.Tab, Assert.IsType<KeyInput>(tab).Key);
        Assert.True(((KeyInput)tab).Shift);
    }

    [Fact]
    public void AbandonedReportSuffixDoesNotLeakIntoTheCard()
    {
        var input = new TerminalInput(new TerminalReports());
        Feed(input, "\x1b[6;", 0);
        input.Expire(1.1);
        Feed(input, "20;10tq", 1.2);
        Assert.True(input.TryRead(out var key));
        Assert.Equal('q', Assert.IsType<KeyInput>(key).Char);
        Assert.False(input.TryRead(out _));
    }

    [Fact]
    public void OversizedControlRepliesAreDiscardedAsAUnit()
    {
        var input = new TerminalInput(new TerminalReports());
        Feed(input, "\x1b[?61;" + new string('1', 300) + ";4cq", 0);
        Assert.True(input.TryRead(out var key));
        Assert.Equal('q', Assert.IsType<KeyInput>(key).Char);
        Assert.False(input.TryRead(out _));
    }

    [Fact]
    public void EncoderRoundTripsFullPixelDetailWithBoundedColorError()
    {
        var source = PortraitImage.Load();
        var encoder = new SixelEncoder();
        var decoded = Decode(encoder.Encode(source, 96, 95, fit: ImageFit.Contain));
        Assert.Equal(96, decoded.Width);
        Assert.Equal(95, decoded.Height);
        Assert.All(decoded.Painted, value => Assert.True(value));
        double error = 0;
        var samples = 0;
        for (var y = 16; y < 79; y++)
        for (var x = 16; x < 79; x++)
        {
            var actual = decoded.Pixels[y * 96 + x];
            var expected = source.Sample(x / 95f, (y + 0.5f) / 95f) * 255;
            error += Math.Abs(actual.R - expected.X) + Math.Abs(actual.G - expected.Y) + Math.Abs(actual.B - expected.Z);
            samples += 3;
        }
        Assert.True(error / samples < 12, $"Mean color error was {error / samples:F2}");
    }

    [Fact]
    public void NativePortraitIsNotResentOrOverwrittenDuringAnimationOrThemeChanges()
    {
        var renderer = new CardRenderer { NativePortrait = true };
        var writer = new AnsiWriter(ColorMode.TrueColor) { SixelDisplayMode = true };
        var state = new AppState();
        var frame = renderer.Render(120, 40, state);
        var placement = Assert.Single(frame.Images);
        var first = writer.Render(frame);
        Assert.Contains("\x1bP0;1;0q\"1;1;220;220", first, StringComparison.Ordinal);
        Assert.Contains("\u001b7", first, StringComparison.Ordinal);
        Assert.Contains("\u001b8", first, StringComparison.Ordinal);
        Assert.Contains("\x1b[?80l", first, StringComparison.Ordinal);
        Assert.Contains("\x1b[?80h", first, StringComparison.Ordinal);
        state.SelectTheme(1);
        state.Time += 1;
        var next = writer.Render(renderer.Render(120, 40, state));
        Assert.DoesNotContain("\x1bP", next, StringComparison.Ordinal);
        foreach (Match move in Regex.Matches(next, "\x1b\\[(\\d+);(\\d+)H"))
            Assert.False(placement.Contains(int.Parse(move.Groups[2].Value) - 1, int.Parse(move.Groups[1].Value) - 1));
    }

    [Fact]
    public void OverlaysResizeAndDemoChangesRemoveAndRestoreTheImage()
    {
        var renderer = new CardRenderer { NativePortrait = true };
        var writer = new AnsiWriter(ColorMode.TrueColor) { SixelDisplayMode = false };
        var state = new AppState { Paused = true };
        writer.Render(renderer.Render(120, 40, state));
        state.Help = true;
        var help = renderer.Render(120, 40, state);
        Assert.Empty(help.Images);
        var erased = writer.Render(help);
        Assert.NotEmpty(erased);
        Assert.DoesNotContain("\x1bP", erased, StringComparison.Ordinal);
        state.Help = false;
        Assert.Contains("\x1bP", writer.Render(renderer.Render(120, 40, state)), StringComparison.Ordinal);
        state.About = true;
        Assert.Contains("q\"1;1;280;280", writer.Render(renderer.Render(120, 40, state)));
        state.About = false;
        Assert.Contains("q\"1;1;160;160", writer.Render(renderer.Render(80, 24, state)));
        state.DemoIndex = 0;
        var classic = renderer.Render(80, 24, state);
        Assert.Empty(classic.Images);
        Assert.DoesNotContain("\x1bP", writer.Render(classic), StringComparison.Ordinal);
    }

    [Fact]
    public void InlineSnapshotsAndAsciiNeverEmitNativeImages()
    {
        var renderer = new CardRenderer { NativePortrait = true };
        Assert.Empty(renderer.Render(120, 40, new AppState(), true).Images);
        var ascii = new CardRenderer(true) { NativePortrait = true };
        Assert.Empty(ascii.Render(120, 40, new AppState()).Images);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(32)]
    [InlineData(34)]
    [InlineData(36)]
    [InlineData(40)]
    public void AboutPortraitCaptionDoesNotOverwriteProfileHighlights(int height)
    {
        var renderer = new CardRenderer { NativePortrait = true };
        var frame = renderer.Render(120, height, new AppState { About = true });
        Assert.Single(frame.Images);
        Assert.Contains("Code.Digest() co-founder", frame.ToPlainText());
        Assert.Contains("Photo: GitHub profile", frame.ToPlainText());
    }

    private static void Feed(TerminalInput input, string text, double time)
    {
        foreach (var ch in text) input.Feed(new ConsoleKeyInfo(ch, ConsoleKey.None, false, false, false), time);
    }

    // Independent decoder validates the actual palette/bit planes and catches
    // off-by-one rows, cursor resets, bad RLE, and missing final pixels.
    private static (int Width, int Height, Rgb[] Pixels, bool[] Painted) Decode(string encoded)
    {
        Assert.StartsWith("\x1bP0;1;0q\"1;1;", encoded);
        Assert.EndsWith("\x1b\\", encoded);
        var position = encoded.IndexOf('"') + 1;
        int[] Numbers()
        {
            var start = position;
            while (position < encoded.Length && (char.IsAsciiDigit(encoded[position]) || encoded[position] == ';')) position++;
            return encoded[start..position].Split(';').Select(int.Parse).ToArray();
        }
        var raster = Numbers();
        var width = raster[2];
        var height = raster[3];
        var pixels = new Rgb[width * height];
        var painted = new bool[pixels.Length];
        var palette = new Rgb[256];
        var color = 0;
        var x = 0;
        var y = 0;
        while (position < encoded.Length - 2)
        {
            var ch = encoded[position++];
            if (ch == '#')
            {
                var parameters = Numbers();
                color = parameters[0];
                Assert.InRange(color, 0, 255);
                if (parameters.Length > 1)
                {
                    Assert.Equal(5, parameters.Length);
                    Assert.Equal(2, parameters[1]);
                    palette[color] = new Rgb((byte)Math.Round(parameters[2] * 2.55),
                        (byte)Math.Round(parameters[3] * 2.55), (byte)Math.Round(parameters[4] * 2.55));
                }
                continue;
            }
            if (ch == '$') { x = 0; continue; }
            if (ch == '-') { x = 0; y += 6; continue; }
            var repeat = 1;
            if (ch == '!') { repeat = Numbers()[0]; ch = encoded[position++]; }
            Assert.InRange((int)ch, '?', '~');
            var bits = ch - '?';
            for (var n = 0; n < repeat; n++, x++)
            {
                Assert.InRange(x, 0, width - 1);
                for (var bit = 0; bit < 6; bit++)
                {
                    if ((bits & (1 << bit)) == 0) continue;
                    Assert.InRange(y + bit, 0, height - 1);
                    pixels[(y + bit) * width + x] = palette[color];
                    painted[(y + bit) * width + x] = true;
                }
            }
        }
        return (width, height, pixels, painted);
    }
}
