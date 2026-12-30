using SkiaSharp;

namespace L4D2MatchStream.Hud;

public static class HudColors
{
    public static readonly SKColor Panel = new(24, 24, 26, 173);
    public static readonly SKColor Shadow = new(0, 0, 0, 140);
    public static readonly SKColor Text = SKColors.White;
    public static readonly SKColor SoftText = new(0xDF, 0xE2, 0xE2);
    public static readonly SKColor Label = new(0xA9, 0xB0, 0xB2);
    public static readonly SKColor Line = new(255, 255, 255, 46);
    public static readonly SKColor DeadText = new(0xB9, 0xBD, 0xBD);
    public static readonly SKColor Highlight = new(0xA3, 0xE6, 0x35);
    public static readonly SKColor Warning = new(0xFF, 0xB9, 0x38);
    public static readonly SKColor Damage = new(0xFF, 0xEE, 0x1A);
    public static readonly SKColor Healthy = new(0x22, 0xB1, 0x4C);
    public static readonly SKColor Hurt = new(0xE0, 0x46, 0x3A);
    public static readonly SKColor Ghost = new(0x8D, 0x97, 0x8F);
    public static readonly SKColor Down = new(150, 22, 14, 140);
    public static readonly SKColor LastLifeLeft = new(0xEE, 0xF0, 0xF0);
    public static readonly SKColor LastLifeRight = new(0xCF, 0xD3, 0xD5);
    public static readonly SKColor LastLifeText = new(0x11, 0x11, 0x11);
    public static readonly SKColor LastLifeBar = new(0x2A, 0x2F, 0x31);
    public static readonly SKColor Bar = new(0, 0, 0, 160);
    public static readonly SKColor Border = new(0, 0, 0, 153);
    public static readonly SKColor Ping = new(0x5B, 0xB5, 0x5F);
    public static readonly SKColor Track = new(255, 255, 255, 56);
    public static readonly SKColor Progress = new(0x56, 0xB4, 0xFF);
    public static readonly SKColor Recharge = new(0x56, 0xB4, 0xFF);
    public static readonly SKColor Boss = new(0xFF, 0x5B, 0x4D);
    public static readonly SKColor PastBoss = new(0x59, 0x61, 0x5C);
}
