namespace MoaidHathot.Rendering;

internal sealed record Theme(string Name, Rgb Background, Rgb Surface, Rgb Primary, Rgb Secondary,
    Rgb Accent, Rgb Text, Rgb Muted)
{
    public static readonly Theme[] All =
    [
        new("AURORA", Rgb.Hex(0x080C18), Rgb.Hex(0x0F1628), Rgb.Hex(0x69F5D6),
            Rgb.Hex(0xAC94FF), Rgb.Hex(0xF99BD0), Rgb.Hex(0xEEF3FF), Rgb.Hex(0x94A7C6)),
        new("EMBER", Rgb.Hex(0x140C15), Rgb.Hex(0x211522), Rgb.Hex(0xFFBF7B),
            Rgb.Hex(0xFF779D), Rgb.Hex(0xD5A1FF), Rgb.Hex(0xFFF3EB), Rgb.Hex(0xC0A2B6)),
        new("GLACIER", Rgb.Hex(0x07121C), Rgb.Hex(0x0C2030), Rgb.Hex(0x82DCFF),
            Rgb.Hex(0x81A7FF), Rgb.Hex(0xADFFE0), Rgb.Hex(0xEDFAFF), Rgb.Hex(0x91B6CA))
    ];

    public static Theme Blend(Theme from, Theme to, double amount) => new(to.Name,
        Rgb.Lerp(from.Background, to.Background, amount), Rgb.Lerp(from.Surface, to.Surface, amount),
        Rgb.Lerp(from.Primary, to.Primary, amount), Rgb.Lerp(from.Secondary, to.Secondary, amount),
        Rgb.Lerp(from.Accent, to.Accent, amount), Rgb.Lerp(from.Text, to.Text, amount),
        Rgb.Lerp(from.Muted, to.Muted, amount));

    public Rgb Spectrum(double position)
    {
        position = (position % 1 + 1) % 1;
        return position switch
        {
            < 0.333333 => Rgb.Lerp(Primary, Secondary, position * 3),
            < 0.666667 => Rgb.Lerp(Secondary, Accent, (position - 1.0 / 3) * 3),
            _ => Rgb.Lerp(Accent, Primary, (position - 2.0 / 3) * 3)
        };
    }
}
