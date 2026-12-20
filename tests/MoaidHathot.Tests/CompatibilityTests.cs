using Masrah;
using Xunit;

namespace MoaidHathot.Tests;

public sealed class CompatibilityTests
{
    [Theory]
    [InlineData("NO_COLOR", "1")]
    [InlineData("TERM", "dumb")]
    public void AccessibilityEnvironmentWinsEvenOverForcedColor(string variable, string value)
    {
        var caps = TerminalCapabilities.Detect(AppOptions.Parse(["--color", "truecolor"]).Display, false, false, true,
            key => key == variable ? value : null);
        Assert.Equal(ColorMode.None, caps.Colors);
        Assert.True(CardApp.UsePlainText(caps));
    }

    [Fact]
    public void RedirectedOutputNeverStartsAnInteractiveSession()
    {
        var auto = TerminalCapabilities.Detect(AppOptions.Parse([]).Display, true, false, true, _ => null);
        Assert.Equal(ColorMode.None, auto.Colors);
        Assert.False(auto.Interactive);
        var forced = TerminalCapabilities.Detect(AppOptions.Parse(["--color", "256"]).Display, true, false, true, _ => null);
        Assert.Equal(ColorMode.Ansi256, forced.Colors);
        Assert.False(forced.Interactive);
        Assert.False(forced.Hyperlinks);
    }

    [Theory]
    [InlineData("xterm-256color", null, (int)ColorMode.Ansi256)]
    [InlineData("xterm", null, (int)ColorMode.Ansi16)]
    [InlineData("xterm-256color", "truecolor", (int)ColorMode.TrueColor)]
    [InlineData("xterm-kitty", null, (int)ColorMode.TrueColor)]
    public void UnixTerminalColorCapabilitiesAreDetected(string term, string? colorTerm, int expected)
    {
        var caps = TerminalCapabilities.Detect(AppOptions.Parse([]).Display, false, false, false,
            key => key switch { "TERM" => term, "COLORTERM" => colorTerm, _ => null });
        Assert.Equal((ColorMode)expected, caps.Colors);
        Assert.True(caps.Interactive);
    }

    [Theory]
    [InlineData("NO_MOTION")]
    [InlineData("REDUCE_MOTION")]
    public void ReducedMotionKeepsKeyboardInteraction(string variable)
    {
        var caps = TerminalCapabilities.Detect(AppOptions.Parse([]).Display, false, false, true,
            key => key == variable ? "1" : null);
        Assert.True(caps.ReducedMotion);
        Assert.True(caps.Interactive);
    }

    [Fact]
    public void NonInteractiveStdinAndCiCannotLeaveAProcessWaitingForKeys()
    {
        Assert.False(TerminalCapabilities.Detect(AppOptions.Parse([]).Display, false, true, true, _ => null).Interactive);
        Assert.False(TerminalCapabilities.Detect(AppOptions.Parse([]).Display, false, false, true,
            key => key == "CI" ? "true" : null).Interactive);
    }

    [Theory]
    [InlineData("--duration", "NaN")]
    [InlineData("--duration", "Infinity")]
    [InlineData("--duration", "0")]
    [InlineData("--duration", "-3")]
    [InlineData("--fps", "0")]
    [InlineData("--fps", "61")]
    [InlineData("--width", "2000000000")]
    [InlineData("--height", "-1")]
    [InlineData("--color", "invalid")]
    [InlineData("--theme", "invalid")]
    public void InvalidOptionsFailBeforeEnteringTheAlternateScreen(string option, string value)
        => Assert.Throws<ArgumentException>(() => AppOptions.Parse([option, value]));

    [Fact]
    public void DimensionsCannotOverrideTheActualInteractiveViewport()
        => Assert.Throws<ArgumentException>(() => AppOptions.Parse(["--width", "120"]));

    [Fact]
    public void SnapshotOptionsAreParsedTogether()
    {
        var options = AppOptions.Parse(["--once", "--width", "120", "--height", "40", "--theme", "ember", "--duration", "0.5"]);
        Assert.Equal(120, options.Width);
        Assert.Equal(40, options.Height);
        Assert.Equal(1, options.Theme);
        Assert.Equal(0.5, options.Duration);
    }
}
