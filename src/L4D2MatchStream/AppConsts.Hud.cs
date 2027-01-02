namespace L4D2MatchStream;

public static partial class AppConsts
{
    public const string HudImagePlaceholder = "{hudImage}";
    public const string HudHeightPlaceholder = "{hudHeight}";
    public const string HudTopHeightPlaceholder = "{hudTopHeight}";
    public const string HudMarker = "L4D2HUD:";
    public const string HudStart = "start";
    public const string HudChanges = "changes";
    public const string HudEnd = "end";
    public const string HudMatch = "match";
    public const string HudNextTank = "next";
    public const string HudSurvivor = "survivor";
    public const string HudInfected = "infected";
    public const string HudSpectators = "spectators";
    public const string HudSpectator = "spectator";
    public const string HudIdField = "id";
    public const string HudNameField = "|name=";
    public const char HudFieldSeparator = '|';
    public const char HudValueSeparator = '=';
    public const char LineEnd = '\n';
    public const char LineReturn = '\r';
    public const long GameLogMaxRead = 1024 * 1024;
    public const float HudDesignWidth = 1920;
    public const float HudDesignHeight = 1080;
    public const float HudDesignTop = 272;
    public const float HudTopZoom = 0.85f;
    public const float HudDesignBottom = 174;
    public const int HudTeamSize = 4;
    public const string HudAssetFormat = "L4D2MatchStream.Hud.Assets.{0}";
    public const string HudItemAsset = "items.{0}.png";
    public const string HudSurvivorAsset = "survivors.{0}.png";
    public const string HudInfectedAsset = "infected.{0}.jpg";
    public const string HudFontAsset = "fonts.RobotoCondensed.ttf";
    public const int HudUnknownPing = -1;
    public const string HudUnknownFace = "none";
    public const string HudEllipsis = "…";

    public static readonly TimeSpan HudRefreshInterval = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan HudClockTolerance = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan HudStateLifetime = TimeSpan.FromSeconds(5);
}
