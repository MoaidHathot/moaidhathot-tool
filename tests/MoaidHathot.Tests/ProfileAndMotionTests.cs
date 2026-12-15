using MoaidHathot.Rendering;
using MoaidHathot.Terminal;
using Xunit;

namespace MoaidHathot.Tests;

public sealed class ProfileAndMotionTests
{
    private static ConsoleKeyInfo Key(ConsoleKey key, char value = '\0') => new(value, key, false, false, false);

    [Fact]
    public void PrismAndSixtyFpsAreTheDefaults()
    {
        var options = AppOptions.Parse([]);
        Assert.Equal(1, options.DemoIndex);
        Assert.Equal(1, new AppState().DemoIndex);
        Assert.Equal(60, options.Fps);
        Assert.Equal(0, AppOptions.Parse(["--demo", "1"]).DemoIndex);
        Assert.True(AppOptions.Parse(["--about"]).About);
    }

    [Theory]
    [InlineData('t', ConsoleKey.T)]
    [InlineData('A', ConsoleKey.A)]
    [InlineData('d', ConsoleKey.D)]
    [InlineData('l', ConsoleKey.L)]
    [InlineData('q', ConsoleKey.Q)]
    [InlineData('2', ConsoleKey.D2)]
    [InlineData('\t', ConsoleKey.Tab)]
    public void CharacterOnlyTerminalInputGetsTheCorrectCommand(char character, ConsoleKey expected)
    {
        var input = new ConsoleKeyInfo(character, ConsoleKey.None, false, false, false);
        Assert.Equal(expected, AppState.NormalizeKey(input).Key);
    }

    [Fact]
    public void CharacterOnlyShortcutsOperateTheLiveState()
    {
        var state = new AppState { Paused = true };
        state.Handle(new ConsoleKeyInfo('t', ConsoleKey.None, false, false, false), 0);
        Assert.Equal(1, state.ThemeIndex);
        state.Handle(new ConsoleKeyInfo('a', ConsoleKey.None, false, false, false), 0);
        Assert.True(state.About);
        Assert.Equal(InputAction.LinkedIn, state.Handle(new ConsoleKeyInfo('l', ConsoleKey.None, false, false, false), 0));
        state.Handle(new ConsoleKeyInfo('q', ConsoleKey.None, false, false, false), 0);
        Assert.True(state.Quit);
    }

    [Fact]
    public void ThePackagedPortraitDecodesOfflineAndContainsRealColorData()
    {
        var image = PortraitImage.Load();
        Assert.Equal(384, image.Width);
        Assert.Equal(384, image.Height);
        var colors = new HashSet<System.Numerics.Vector3>();
        for (var y = 0; y < 32; y++)
        for (var x = 0; x < 32; x++)
        {
            var color = image.Sample(x / 31f, y / 31f);
            Assert.InRange(color.X, 0, 1);
            Assert.InRange(color.Y, 0, 1);
            Assert.InRange(color.Z, 0, 1);
            colors.Add(color);
        }
        Assert.True(colors.Count > 200);
    }

    [Fact]
    public void FullProfileContainsVerifiedBiographyProjectsAndSocialTargets()
    {
        var frame = new CardRenderer().Render(120, 40, new AppState { About = true });
        var text = frame.ToPlainText();
        foreach (var phrase in new[] { "former Azure MVP", "instructor", "public speaker", "Code.Digest()", "Dumpify", "Zakira.Imprint" })
            Assert.Contains(phrase, text);
        foreach (var link in Profile.Links)
        {
            Assert.Contains(link.Url, text);
            Assert.Contains(frame.Cells, cell => cell.Link == link.Url);
        }
        foreach (var project in Profile.Projects)
            Assert.Contains(frame.Cells, cell => cell.Link == project.Url);
    }

    [Theory]
    [InlineData(120, 40)]
    [InlineData(80, 24)]
    [InlineData(40, 18)]
    public void LinkedInIsARealHyperlinkAndKeyboardDestination(int width, int height)
    {
        var state = new AppState();
        var frame = new CardRenderer().Render(width, height, state);
        Assert.Contains(frame.Cells, cell => cell.Link == Profile.LinkedIn);
        Assert.Equal(InputAction.LinkedIn, state.Handle(Key(ConsoleKey.L), 0));
        Assert.Equal(Profile.LinkedIn, Profile.Links.Single(link => link.Action == InputAction.LinkedIn).Url);
    }

    [Fact]
    public void AboutAndHelpCloseInOrderWithoutQuitting()
    {
        var state = new AppState();
        state.Handle(Key(ConsoleKey.A), 0);
        Assert.True(state.About);
        Assert.False(state.MotionActive);
        state.Handle(Key(ConsoleKey.Oem2, '?'), 0);
        Assert.True(state.Help);
        state.Handle(Key(ConsoleKey.Escape), 0);
        Assert.False(state.Help);
        Assert.True(state.About);
        state.Handle(Key(ConsoleKey.Escape), 0);
        Assert.False(state.About);
        Assert.False(state.Quit);
        Assert.True(state.MotionActive);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeyboardLinkFocusScrollsIntoViewOnSmallScreens(bool about)
    {
        var state = new AppState { About = about };
        var renderer = new CardRenderer();
        renderer.Render(24, 10, state);
        for (var i = 0; i < Profile.Links.Length; i++)
            state.Handle(Key(ConsoleKey.Tab), renderer.MaxScroll);
        var frame = renderer.Render(24, 10, state);
        Assert.Equal(2, state.SelectedLink);
        Assert.True(state.Scroll > 0);
        Assert.Contains(frame.Cells, cell => cell.Link == Profile.LinkedIn);
        Assert.False(state.RevealSelectedLink);
    }

    [Fact]
    public void ThemeTransitionsAreContinuousAndSettleWhenPaused()
    {
        var state = new AppState();
        var initial = state.Palette();
        state.SelectTheme(1);
        Assert.Equal(initial.Primary, state.Palette().Primary);
        state.Time += 0.25;
        var middle = state.Palette();
        Assert.NotEqual(initial.Primary, middle.Primary);
        Assert.NotEqual(Theme.All[1].Primary, middle.Primary);
        state.SelectTheme(2);
        Assert.Equal(middle.Primary, state.Palette().Primary);
        state.Handle(Key(ConsoleKey.Spacebar), 0);
        Assert.Equal(Theme.All[2], state.Palette());
        state.Handle(Key(ConsoleKey.Spacebar), 0);
        Assert.Equal(Theme.All[2], state.Palette());
    }

    [Fact]
    public void PausedDemoChangesDoNotReplayAnEntranceOnResume()
    {
        var state = new AppState { Paused = true };
        state.Handle(Key(ConsoleKey.D), 0);
        state.Handle(Key(ConsoleKey.D), 0);
        Assert.Equal(double.NegativeInfinity, state.DemoChangedAt);
        state.Handle(Key(ConsoleKey.Spacebar), 0);
        Assert.Equal(double.NegativeInfinity, state.DemoChangedAt);
    }

    [Fact]
    public void RenderingCostDoesNotAccumulateInFrameDeadlines()
    {
        var pacer = new FramePacer(60);
        for (var frame = 0; frame < 600; frame++)
        {
            pacer.Presented(frame / 60.0 + 0.004);
            Assert.Equal((frame + 1) / 60.0, pacer.NextFrame, 8);
        }
    }

    [Fact]
    public void SlowFramesAreSkippedWithoutACatchUpBurst()
    {
        var pacer = new FramePacer(60);
        pacer.Presented(0.205);
        Assert.False(pacer.IsDue(0.205));
        Assert.InRange(pacer.NextFrame, 0.205, 0.205 + 1.0 / 60);
        Assert.InRange(pacer.PollDelay(0.205, true), 1, 8);
        Assert.True(pacer.PollDelay(0.205, false) >= 16);
    }

    [Fact]
    public void SynchronizedFramesAreBalancedAndIdleStillSendsNothing()
    {
        var renderer = new CardRenderer();
        var state = new AppState { Paused = true };
        var frame = renderer.Render(80, 24, state);
        var writer = new AnsiWriter(ColorMode.TrueColor, synchronizedUpdates: true);
        var output = writer.Render(frame);
        Assert.StartsWith(AnsiWriter.BeginFrame, output);
        Assert.EndsWith(AnsiWriter.EndFrame, output);
        Assert.Empty(writer.Render(frame));
        Assert.DoesNotContain("2026", writer.Snapshot(frame));
        Assert.Contains(AnsiWriter.EndFrame, TerminalSession.Leave);
    }
}
