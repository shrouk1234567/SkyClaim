namespace SkyClaim;

public readonly record struct Rgba(float R, float G, float B, float A = 1f)
{
    public static Rgba Hex(uint rgb, float a = 1f) =>
        new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

    public Rgba Fade(float alpha) => new(R, G, B, A * Math.Clamp(alpha, 0f, 1f));

    public Rgba Shade(float k) =>
        new(Math.Clamp(R * k, 0f, 1f), Math.Clamp(G * k, 0f, 1f), Math.Clamp(B * k, 0f, 1f), A);
}

public static class Palette
{
    public static readonly Rgba Background = Rgba.Hex(0x0B0E1F);
    public static readonly Rgba Panel = Rgba.Hex(0x171C38);
    public static readonly Rgba White = Rgba.Hex(0xFFFFFF);
    public static readonly Rgba Black = Rgba.Hex(0x000000);
    public static readonly Rgba Grey = Rgba.Hex(0x9AA3C7);
    public static readonly Rgba Pink = Rgba.Hex(0xFF5FA8);
    public static readonly Rgba PinkDark = Rgba.Hex(0x9E2F64);
    public static readonly Rgba Turquoise = Rgba.Hex(0x1EC8C8);
    public static readonly Rgba Cyan = Rgba.Hex(0x7DF9FF);
    public static readonly Rgba Wood = Rgba.Hex(0x8A5A32);
    public static readonly Rgba Gold = Rgba.Hex(0xFFD23F);
    public static readonly Rgba Orange = Rgba.Hex(0xFF8C32);
    public static readonly Rgba Green = Rgba.Hex(0x5CE06B);
    public static readonly Rgba BallRed = Rgba.Hex(0xF0384A);
    public static readonly Rgba BallBlue = Rgba.Hex(0x3D7BFF);
    public static readonly Rgba BallYellow = Rgba.Hex(0xFFD91F);
    public static readonly Rgba BallGreen = Rgba.Hex(0x39D353);
    public static readonly Rgba Stone = Rgba.Hex(0x8E8AA8);
}
