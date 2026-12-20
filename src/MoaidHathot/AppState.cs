using MoaidHathot.Rendering;

namespace MoaidHathot;

internal enum InputAction { None, GitHub, Website, LinkedIn }

internal sealed class AppState
{
    public int ThemeIndex { get; set; }
    public int DemoIndex { get; set; } = DemoCatalog.DefaultIndex;
    public double DemoChangedAt { get; private set; } = double.NegativeInfinity;
    public double Time { get; set; } = 3;
    public bool Paused { get; set; }
    public bool Help { get; set; }
    public bool About { get; set; }
    public bool Quit { get; set; }
    public int SelectedLink { get; set; } = -1;
    public bool RevealSelectedLink { get; set; }
    public int Scroll { get; set; }
    public string? Notice { get; set; }
    private Theme? previousTheme;
    private double themeChangedAt;

    public bool MotionActive => !Paused && !Help && !About;

    public Theme Palette(bool snapshot = false)
    {
        var target = CardStyle.Palettes[ThemeIndex];
        if (snapshot || !MotionActive || previousTheme is null)
            return target;
        var amount = Math.Clamp((Time - themeChangedAt) / 0.55, 0, 1);
        amount = amount * amount * (3 - 2 * amount);
        return amount >= 1 ? target : Theme.Blend(previousTheme, target, amount);
    }

    public void SelectTheme(int index)
    {
        if (index == ThemeIndex) return;
        previousTheme = MotionActive ? Palette() : CardStyle.Palettes[index];
        ThemeIndex = index;
        themeChangedAt = Time;
    }

    public InputAction Handle(ConsoleKeyInfo key, int maxScroll)
    {
        key = NormalizeKey(key);
        if (key.Key == ConsoleKey.Escape)
        {
            if (Help) { Help = false; Scroll = 0; }
            else if (About) { About = false; Scroll = 0; }
            else Quit = true;
            return InputAction.None;
        }
        if (key.Key == ConsoleKey.Q || (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control)))
            Quit = true;
        else if (key.Key is ConsoleKey.D or ConsoleKey.RightArrow) SwitchDemo(1);
        else if (key.Key == ConsoleKey.LeftArrow) SwitchDemo(-1);
        else if (key.KeyChar == '?') { SettleTransitions(); Help = !Help; Scroll = 0; }
        else if (key.Key == ConsoleKey.A) { SettleTransitions(); About = !About; Help = false; Scroll = 0; }
        else if (key.Key is ConsoleKey.UpArrow or ConsoleKey.K) Scroll = Math.Max(0, Scroll - 1);
        else if (key.Key is ConsoleKey.DownArrow or ConsoleKey.J) Scroll = Math.Min(maxScroll, Scroll + 1);
        else if (key.Key == ConsoleKey.PageUp) Scroll = Math.Max(0, Scroll - 8);
        else if (key.Key == ConsoleKey.PageDown) Scroll = Math.Min(maxScroll, Scroll + 8);
        else if (key.Key == ConsoleKey.Home) Scroll = 0;
        else if (key.Key == ConsoleKey.End) Scroll = maxScroll;
        else if (key.Key == ConsoleKey.T) SelectTheme((ThemeIndex + 1) % CardStyle.Palettes.Length);
        else if (key.Key is ConsoleKey.D1 or ConsoleKey.NumPad1) SelectTheme(0);
        else if (key.Key is ConsoleKey.D2 or ConsoleKey.NumPad2) SelectTheme(1);
        else if (key.Key is ConsoleKey.D3 or ConsoleKey.NumPad3) SelectTheme(2);
        else if (key.Key == ConsoleKey.Spacebar) { SettleTransitions(); Paused = !Paused; }
        else if (!Help)
        {
            if (key.Key == ConsoleKey.Tab)
            {
                var reverse = key.Modifiers.HasFlag(ConsoleModifiers.Shift);
                SelectedLink = SelectedLink < 0 ? (reverse ? Profile.Links.Length - 1 : 0)
                    : (SelectedLink + (reverse ? -1 : 1) + Profile.Links.Length) % Profile.Links.Length;
                RevealSelectedLink = true;
            }
            else if (key.Key == ConsoleKey.G) return InputAction.GitHub;
            else if (key.Key == ConsoleKey.W) return InputAction.Website;
            else if (key.Key == ConsoleKey.L) return InputAction.LinkedIn;
            else if (key.Key == ConsoleKey.Enter && SelectedLink >= 0)
                return Profile.Links[SelectedLink].Action;
        }
        return InputAction.None;
    }

    // Some PTYs/keyboard layouts report printable characters with no virtual-key
    // code. Honor the character the user typed, preserving navigation/modifiers.
    internal static ConsoleKeyInfo NormalizeKey(ConsoleKeyInfo key)
    {
        var value = key.KeyChar;
        var code = value switch
        {
            >= 'a' and <= 'z' => ConsoleKey.A + (value - 'a'),
            >= 'A' and <= 'Z' => ConsoleKey.A + (value - 'A'),
            >= '0' and <= '9' => ConsoleKey.D0 + (value - '0'),
            ' ' => ConsoleKey.Spacebar,
            '\t' => ConsoleKey.Tab,
            '\r' or '\n' => ConsoleKey.Enter,
            '\x1b' => ConsoleKey.Escape,
            '\x03' => ConsoleKey.C,
            _ when value != '\0' && !char.IsControl(value) => ConsoleKey.None,
            _ => key.Key
        };
        return new ConsoleKeyInfo(value, code, key.Modifiers.HasFlag(ConsoleModifiers.Shift),
            key.Modifiers.HasFlag(ConsoleModifiers.Alt), key.Modifiers.HasFlag(ConsoleModifiers.Control) || value == '\x03');
    }

    private void SwitchDemo(int direction)
    {
        DemoIndex = (DemoIndex + direction + DemoCatalog.Count) % DemoCatalog.Count;
        DemoChangedAt = MotionActive ? Time : double.NegativeInfinity;
        Scroll = 0;
        Help = false;
        About = false;
        Notice = null;
    }

    private void SettleTransitions()
    {
        previousTheme = null;
        DemoChangedAt = double.NegativeInfinity;
    }
}
