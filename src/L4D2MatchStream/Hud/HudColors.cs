using SkiaSharp;

namespace L4D2MatchStream.Hud;

public static class HudColors
{
    public static readonly SKColor Survivors = new(0x56, 0xB4, 0xFF);
    public static readonly SKColor Infected = new(0xFF, 0x5B, 0x4D);
    public static readonly SKColor Highlight = new(0xA3, 0xE6, 0x35);
    public static readonly SKColor Warning = new(0xFF, 0xB9, 0x38);
    public static readonly SKColor Healthy = new(0x7B, 0xD3, 0x4A);
    public static readonly SKColor Text = new(0xF4, 0xF7, 0xF2);
    public static readonly SKColor SoftText = new(0xA9, 0xB3, 0xAB);
    public static readonly SKColor GhostText = new(0xCF, 0xD6, 0xD0);
    public static readonly SKColor GhostBar = new(0x8D, 0x97, 0x8F);
    public static readonly SKColor DownText = new(0xFF, 0xD2, 0xCC);
    public static readonly SKColor Panel = new(9, 13, 11, 214);
    public static readonly SKColor Line = new(255, 255, 255, 23);
    public static readonly SKColor Track = new(255, 255, 255, 40);
    public static readonly SKColor DownTop = new(90, 14, 10, 214);
    public static readonly SKColor DownBottom = new(150, 22, 14, 214);
    public static readonly SKColor DeadStripe = new(0x59, 0x61, 0x5C);
    public static readonly SKColor LastLifeTop = new(0xF3, 0xF4, 0xF4);
    public static readonly SKColor LastLifeBottom = new(0xC9, 0xCD, 0xCF);
    public static readonly SKColor LastLifeText = new(0x10, 0x13, 0x14);
    public static readonly SKColor LastLifeLine = new(0, 0, 0, 46);
    public static readonly SKColor LastLifeTrack = new(0, 0, 0, 51);
}
