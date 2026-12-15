using System.Globalization;

namespace MoaidHathot;

internal sealed record AppOptions
{
    public bool Help { get; private set; }
    public bool Version { get; private set; }
    public bool Plain { get; private set; }
    public bool Json { get; private set; }
    public bool Once { get; private set; }
    public bool NoMotion { get; private set; }
    public bool Ascii { get; private set; }
    public bool Tour { get; private set; }
    public bool About { get; private set; }
    public int DemoIndex { get; private set; } = DemoCatalog.DefaultIndex;
    public int Theme { get; private set; }
    public int Fps { get; private set; } = 60;
    public int? Width { get; private set; }
    public int? Height { get; private set; }
    public double? Duration { get; private set; }
    public string Color { get; private set; } = "auto";
    public string Image { get; private set; } = "auto";
    public (int Width, int Height)? CellSize { get; private set; }

    public static AppOptions Parse(string[] args)
    {
        var result = new AppOptions();
        for (var i = 0; i < args.Length; i++)
        {
            var option = args[i];
            string Value()
            {
                if (++i >= args.Length)
                    throw new ArgumentException($"{option} needs a value.");
                return args[i];
            }

            int Number(int min, int max)
            {
                var text = Value();
                if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                    || number < min || number > max)
                    throw new ArgumentException($"{option} must be between {min} and {max}.");
                return number;
            }

            switch (option)
            {
                case "--help" or "-h": result.Help = true; break;
                case "--version": result.Version = true; break;
                case "--plain": result.Plain = true; break;
                case "--json": result.Json = true; break;
                case "--once": result.Once = true; break;
                case "--no-motion": result.NoMotion = true; break;
                case "--ascii": result.Ascii = true; break;
                case "--about": result.About = true; break;
                case "--demo":
                    // The original bare --demo remains a shorthand for the palette tour.
                    if (i + 1 < args.Length && !args[i + 1].StartsWith('-'))
                        result.DemoIndex = Number(1, DemoCatalog.Count) - 1;
                    else
                        result.Tour = true;
                    break;
                case "--tour": result.Tour = true; break;
                case "--fps": result.Fps = Number(1, 60); break;
                case "--width": result.Width = Number(20, 300); break;
                case "--height": result.Height = Number(8, 120); break;
                case "--duration":
                    if (!double.TryParse(Value(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
                            out var duration) || !double.IsFinite(duration) || duration < 0.1 || duration > 3600)
                        throw new ArgumentException("--duration must be between 0.1 and 3600 seconds.");
                    result.Duration = duration;
                    break;
                case "--theme":
                    result.Theme = Value().ToLowerInvariant() switch
                    {
                        "aurora" => 0, "ember" => 1, "glacier" => 2,
                        _ => throw new ArgumentException("--theme must be aurora, ember, or glacier.")
                    };
                    break;
                case "--color":
                    result.Color = Value().ToLowerInvariant();
                    if (result.Color is not ("auto" or "truecolor" or "256" or "16" or "none"))
                        throw new ArgumentException("--color must be auto, truecolor, 256, 16, or none.");
                    break;
                case "--image":
                    result.Image = Value().ToLowerInvariant();
                    if (result.Image is not ("auto" or "sixel" or "blocks"))
                        throw new ArgumentException("--image must be auto, sixel, or blocks.");
                    break;
                case "--cell-size":
                    var parts = Value().ToLowerInvariant().Split('x');
                    if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var cellWidth)
                        || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var cellHeight)
                        || cellWidth is < 1 or > 64 || cellHeight is < 1 or > 128)
                        throw new ArgumentException("--cell-size must be WIDTHxHEIGHT in pixels (width 1..64, height 1..128).");
                    result.CellSize = (cellWidth, cellHeight);
                    break;
                case "--": break;
                default: throw new ArgumentException($"Unknown option: {option}. Try --help.");
            }
        }

        if ((result.Width.HasValue || result.Height.HasValue) && !result.Once)
            throw new ArgumentException("--width and --height are for --once snapshots; live mode follows your terminal.");
        return result;
    }

    public const string Usage = """
        Moaid Hathot / a little more than a business card.

        moaid [options]

          --demo 1|2                    Choose Constellation / Prism (default: 2)
          --theme aurora|ember|glacier   Choose a palette (default: aurora)
          --once                        Print a finished card and exit
          --no-motion                   Keep interaction, stop all animation
          --plain                       Print a readable, unstyled profile
          --json                        Export the profile as JSON
          --ascii                       Use only ASCII characters
          --image auto|sixel|blocks      Native Sixel portrait when supported
          --cell-size WIDTHxHEIGHT      Override reported image cell pixels
          --about                       Open the extended profile
          --color auto|truecolor|256|16|none
          --tour                        Tour this demo's palettes (12 seconds)
          --demo                        Without a number: shorthand for --tour
          --duration SECONDS            Exit after a bounded preview
          --fps 1..60                    Animation frame cap (default: 60)
          --width 20..300 --height 8..120  Size an --once snapshot
          --version                     Print the package version
          -h, --help                    Show this help

        Keys: D or Left/Right demo, T theme, A about, Space pause,
              G GitHub, W website, L LinkedIn, Tab/Shift+Tab select link,
              Enter open link, Up/Down scroll a small window, ? help, Q/Esc quit.

        NO_COLOR and TERM=dumb produce plain text. NO_MOTION=1 or
        REDUCE_MOTION=1 disables animation. Redirected output is plain by
        default; an explicit --color enables a single ANSI snapshot.
        Native images are used in live mode; snapshots and ASCII use blocks.
        """;
}
