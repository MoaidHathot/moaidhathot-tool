namespace MoaidHathot.Rendering;

internal readonly record struct Rgb(byte R, byte G, byte B)
{
    public static Rgb Hex(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);

    public static Rgb Lerp(Rgb a, Rgb b, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return new((byte)(a.R + (b.R - a.R) * amount),
            (byte)(a.G + (b.G - a.G) * amount), (byte)(a.B + (b.B - a.B) * amount));
    }

    public Rgb Scale(double amount) => Lerp(default, this, amount);
    public int Brightness => R + G + B;
}
