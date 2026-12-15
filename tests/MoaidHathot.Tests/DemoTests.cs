using MoaidHathot.Rendering;
using MoaidHathot.Terminal;
using Xunit;

namespace MoaidHathot.Tests;

public sealed class DemoTests
{
    private static ConsoleKeyInfo Key(ConsoleKey key) => new('\0', key, false, false, false);

    [Fact]
    public void DemoSwitchingPreservesPaletteMotionAndLinkFocus()
    {
        var state = new AppState
        {
            DemoIndex = 0, ThemeIndex = 2, Paused = true, SelectedLink = 1, Scroll = 8,
            Help = true, Notice = "opening link", Time = 12
        };
        Assert.Equal(InputAction.None, state.Handle(Key(ConsoleKey.D), 12));
        Assert.Equal(1, state.DemoIndex);
        Assert.Equal(2, state.ThemeIndex);
        Assert.True(state.Paused);
        Assert.Equal(1, state.SelectedLink);
        Assert.Equal(0, state.Scroll);
        Assert.False(state.Help);
        Assert.Null(state.Notice);
        Assert.Equal(double.NegativeInfinity, state.DemoChangedAt);
        state.Handle(Key(ConsoleKey.RightArrow), 0);
        Assert.Equal(0, state.DemoIndex);
        state.Handle(Key(ConsoleKey.LeftArrow), 0);
        Assert.Equal(1, state.DemoIndex);
        Assert.Equal(InputAction.Website, state.Handle(Key(ConsoleKey.Enter), 0));
    }

    [Fact]
    public void ChangingAThemeDoesNotChangeTheSelectedDemo()
    {
        var state = new AppState { DemoIndex = 1 };
        state.Handle(Key(ConsoleKey.T), 0);
        Assert.Equal(1, state.ThemeIndex);
        Assert.Equal(1, state.DemoIndex);
        state.Handle(Key(ConsoleKey.D3), 0);
        Assert.Equal(2, state.ThemeIndex);
        Assert.Equal(1, state.DemoIndex);
    }

    [Fact]
    public void PausedDemoSwitchPaintsTheSettledDesignOnce()
    {
        var state = new AppState { DemoIndex = 0, Paused = true };
        var renderer = new CardRenderer();
        var writer = new AnsiWriter(ColorMode.TrueColor);
        writer.Render(renderer.Render(120, 40, state));
        state.Handle(Key(ConsoleKey.D), 0);
        var frame = renderer.Render(120, 40, state);
        Assert.Contains("02 PRISM", frame.ToPlainText());
        Assert.NotEmpty(writer.Render(frame));
        Assert.Empty(writer.Render(renderer.Render(120, 40, state)));
    }

    [Fact]
    public void SnapshotsNeverCaptureAnUnfinishedEntranceTransition()
    {
        var entering = new AppState { DemoIndex = 0 };
        entering.Handle(Key(ConsoleKey.D), 0);
        var renderer = new CardRenderer();
        var snapshot = renderer.Render(120, 40, entering, true).Cells.ToArray();
        var settled = renderer.Render(120, 40, new AppState { DemoIndex = 1 }, true).Cells;
        Assert.Equal(snapshot, settled);
    }

    [Theory]
    [InlineData(120, 40)]
    [InlineData(80, 24)]
    [InlineData(40, 18)]
    public void SwitchingBackDoesNotLeavePixelsFromTheOtherDemo(int width, int height)
    {
        var renderer = new CardRenderer();
        renderer.Render(width, height, new AppState { DemoIndex = 1 });
        var switched = renderer.Render(width, height, new AppState { DemoIndex = 0 }).Cells.ToArray();
        var fresh = new CardRenderer().Render(width, height, new AppState { DemoIndex = 0 }).Cells;
        Assert.Equal(fresh, switched);
    }

    [Theory]
    [InlineData("1", 0)]
    [InlineData("2", 1)]
    public void DemoOptionChoosesAnInteractiveDesign(string value, int expected)
    {
        var options = AppOptions.Parse(["--demo", value]);
        Assert.Equal(expected, options.DemoIndex);
        Assert.False(options.Tour);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("3")]
    [InlineData("prism")]
    public void UnknownDemoNumbersAreRejected(string value)
        => Assert.Throws<ArgumentException>(() => AppOptions.Parse(["--demo", value]));

    [Fact]
    public void BareDemoOptionKeepsTheOriginalTourBehavior()
    {
        var legacy = AppOptions.Parse(["--demo", "--theme", "ember"]);
        Assert.True(legacy.Tour);
        Assert.Equal(DemoCatalog.DefaultIndex, legacy.DemoIndex);
        Assert.Equal(1, legacy.Theme);
        var current = AppOptions.Parse(["--demo", "2", "--tour"]);
        Assert.True(current.Tour);
        Assert.Equal(1, current.DemoIndex);
    }
}
