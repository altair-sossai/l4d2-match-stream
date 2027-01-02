using L4D2MatchStream.Hud;
using L4D2MatchStream.Hud.Models;

namespace L4D2MatchStream.Tests.Hud;

// The lines are the ones the plugin of the game writes, so each scene goes the whole way from the console to the image.
public class HudScene
{
    public const string LiveMatch = "match|phase=live|half=2|chapter=3|chapters=5|survivors=1842|infected=2105|distance=152|fulldistance=400|bonus=742|fullbonus=905|progress=38|tank=flow|tankat=57|witchat=24|tankcontrol=0|watching=3";
    public const string TankMatch = "match|phase=live|half=2|chapter=3|chapters=5|survivors=1963|infected=2105|distance=228|fulldistance=400|bonus=418|fullbonus=905|progress=57|tank=flow|tankat=57|witchat=24|tankcontrol=2|watching=2";
    public const string NextTank = "next|name=Kaiju";
    public const string LivingTank = "infected|id=6|class=8|state=up|health=4320|fullhealth=6000|wait=0|rechargems=0|fullrechargems=0|control=64|fire=54|damage=318|ping=31|bot=0|name=Kaiju";

    public static readonly string[] Survivors =
    [
        "survivor|id=2|character=coach|state=up|health=92|buffer=0|falls=0|lastlife=0|primary=shotgun_chrome|secondary=pistol|dual=1|throwable=|kit=|pills=pain_pills|ping=18|name=Falcão",
        "survivor|id=3|character=producer|state=up|health=48|buffer=23|falls=1|lastlife=0|primary=smg_silenced|secondary=katana|dual=0|throwable=pipe_bomb|kit=|pills=|ping=42|name=Nina",
        "survivor|id=4|character=mechanic|state=up|health=1|buffer=27|falls=2|lastlife=1|primary=smg|secondary=pistol_magnum|dual=0|throwable=molotov|kit=|pills=pain_pills|ping=85|name=Zeca",
        "survivor|id=5|character=gambler|state=up|health=100|buffer=0|falls=0|lastlife=0|primary=pumpshotgun|secondary=machete|dual=0|throwable=|kit=|pills=adrenaline|ping=23|name=Mara"
    ];

    public static readonly string[] Infected =
    [
        "infected|id=6|class=3|state=up|health=250|fullhealth=250|wait=0|rechargems=0|fullrechargems=0|control=-1|fire=0|damage=118|ping=31|bot=0|name=Kaiju",
        "infected|id=7|class=6|state=up|health=418|fullhealth=600|wait=0|rechargems=5400|fullrechargems=12000|control=-1|fire=0|damage=142|ping=27|bot=0|name=Brisa",
        "infected|id=8|class=1|state=ghost|health=250|fullhealth=250|wait=0|rechargems=0|fullrechargems=0|control=-1|fire=0|damage=96|ping=140|bot=0|name=Lobo",
        "infected|id=9|class=5|state=dead|health=0|fullhealth=0|wait=12|rechargems=0|fullrechargems=0|control=-1|fire=0|damage=57|ping=52|bot=0|name=Toco"
    ];

    public static readonly string[] SurvivorsInTrouble =
    [
        "survivor|id=2|character=namvet|state=up|health=41|buffer=23|falls=1|lastlife=0|primary=shotgun_chrome|secondary=pistol|dual=1|throwable=|kit=|pills=pain_pills|ping=18|name=Falcão",
        "survivor|id=3|character=teenangst|state=down|health=212|buffer=0|falls=0|lastlife=0|primary=smg_silenced|secondary=pistol|dual=0|throwable=|kit=|pills=|ping=42|name=Nina",
        "survivor|id=4|character=manager|state=dead|health=0|buffer=0|falls=0|lastlife=0|primary=|secondary=|dual=0|throwable=|kit=|pills=|ping=85|name=Zeca",
        "survivor|id=5|character=biker|state=up|health=1|buffer=23|falls=2|lastlife=1|primary=pumpshotgun|secondary=machete|dual=0|throwable=|kit=|pills=|ping=23|name=Mara"
    ];

    public static readonly string[] InfectedWithTank =
    [
        LivingTank,
        "infected|id=7|class=5|state=up|health=325|fullhealth=325|wait=0|rechargems=0|fullrechargems=0|control=-1|fire=0|damage=142|ping=27|bot=0|name=Brisa",
        "infected|id=8|class=4|state=ghost|health=100|fullhealth=100|wait=0|rechargems=0|fullrechargems=0|control=-1|fire=0|damage=96|ping=140|bot=0|name=Lobo",
        "infected|id=9|class=2|state=dead|health=0|fullhealth=0|wait=4|rechargems=0|fullrechargems=0|control=-1|fire=0|damage=57|ping=52|bot=0|name=Toco"
    ];

    public static string[] Spectators(int count, int outsideTheQueue = 0)
    {
        string[] names = ["Jota", "Bruxo ★", "O Exterminador de Zumbis", "Lua", "xX_Caçador_Xx", "Pingo", "玩家一号", "Tiago"];
        var shown = names.Take(count).Select((name, index) => $"spectator|place={(index < count - outsideTheQueue ? index + 1 : 0)}|name={name}");

        return [$"spectators|count={count}", .. shown];
    }

    public static HudState? Read(params string[] lines)
    {
        var reader = new HudReader();

        reader.Read(AppConsts.HudMarker + AppConsts.HudStart);

        foreach (var line in lines)
            reader.Read(AppConsts.HudMarker + line);

        return reader.Read(AppConsts.HudMarker + AppConsts.HudEnd);
    }
}
