#pragma semicolon 1
#pragma newdecls required

#include <sourcemod>
#include <sdktools>
#undef REQUIRE_PLUGIN
#include <l4d2_broadcast_accounts>
#include <l4d2_match_natives>
#include <readyup>
#define REQUIRE_PLUGIN

#define TEAM_SURVIVOR 2
#define TEAM_INFECTED 3
#define SURVIVOR_SLOTS 4
#define SEND_INTERVAL 0.5
#define NONE -1
#define SLOT_PRIMARY 0
#define SLOT_SECONDARY 1
#define SLOT_THROWABLE 2
#define SLOT_KIT 3
#define SLOT_PILLS 4
#define ZOMBIE_CLASS_TANK 8
// Each line starts with this and the program reads only whole lines, from the first of a set to the last of it.
#define MARKER "L4D2HUD:"
#define MARKER_ROOT "L4D2HUD"
#define ITEM_LENGTH 32
#define WEAPON_PREFIX "weapon_"
#define MELEE_CLASS "weapon_melee"
#define SURVIVOR_MODEL "survivor_"
#define TIMER_DURATION 0
#define TIMER_TIMESTAMP 1
// The game fills the timer of an ability in use with this time.
#define ABILITY_IN_USE 3600.0
#define FULL 100.0

public Plugin myinfo =
{
    name        = "L4D2 - Stream HUD",
    author      = "Altair Sossai",
    description = "Writes the state of the match on the console of the accounts that broadcast it, for the HUD of the video",
    version     = "1.0.0",
    url         = "https://github.com/altair-sossai/l4d2-match-stream"
};

static const char g_sVictims[][] = { "m_tongueVictim", "m_pounceVictim", "m_jockeyVictim", "m_carryVictim", "m_pummelVictim" };

ConVar
    g_hEnabled,
    g_hBossBuffer,
    g_hPillsDecay,
    g_hTankBurn;

bool g_bIsLive = false;
bool g_bHasFlowTank = false;
bool g_bHasFlowWitch = false;
bool g_bTankIsGone = false;

public APLRes AskPluginLoad2(Handle myself, bool late, char[] error, int errorLength)
{
    MarkMatchNativesAsOptional();
    MarkNativeAsOptional("L4D2Broadcast_IsBroadcastAccount");
    MarkNativeAsOptional("IsInReady");

    // The panel of the spectators asks for this name, and leaves the broadcast accounts to this HUD.
    RegPluginLibrary("l4d2_stream_hud");

    return APLRes_Success;
}

public void OnPluginStart()
{
    g_hEnabled = CreateConVar("stream_hud_enabled", "1", "Writes the state of the match on the console of the broadcast accounts, for the HUD of the video", FCVAR_NOTIFY, true, 0.0, true, 1.0);
    g_hBossBuffer = FindConVar("versus_boss_buffer");
    g_hPillsDecay = FindConVar("pain_pills_decay_rate");
    g_hTankBurn = FindConVar("tank_burn_duration");

    HookEvent("round_start", RoundChanged_Event, EventHookMode_PostNoCopy);
    HookEvent("round_end", RoundChanged_Event, EventHookMode_PostNoCopy);
    HookEvent("player_death", PlayerDeath_Event);

    CreateTimer(SEND_INTERVAL, Send_Timer, _, TIMER_REPEAT);
}

public void OnMapStart()
{
    g_bIsLive = false;
    g_bTankIsGone = false;
}

public void OnRoundIsLive()
{
    g_bIsLive = true;
    g_bTankIsGone = false;
}

void RoundChanged_Event(Event event, const char[] name, bool dontBroadcast)
{
    g_bIsLive = false;
}

void PlayerDeath_Event(Event event, const char[] name, bool dontBroadcast)
{
    int client = GetClientOfUserId(event.GetInt("userid"));

    if (client > 0 && IsClientInGame(client) && GetClientTeam(client) == TEAM_INFECTED && ZombieClass(client) == ZOMBIE_CLASS_TANK)
        g_bTankIsGone = true;
}

// Somebody who writes the marker, in the chat or in the name, could pass for this plugin on the screen of the broadcast.
public Action OnClientSayCommand(int client, const char[] command, const char[] text)
{
    return StrContains(text, MARKER_ROOT, false) >= 0 ? Plugin_Handled : Plugin_Continue;
}

Action Send_Timer(Handle timer)
{
    if (!g_hEnabled.BoolValue || !HasNative("L4D2Broadcast_IsBroadcastAccount") || !HasNative("L4D2Direct_GetVSCampaignScore"))
        return Plugin_Continue;

    for (int client = 1; client <= MaxClients; client++)
    {
        if (IsClientInGame(client) && !IsFakeClient(client) && L4D2Broadcast_IsBroadcastAccount(client))
            Send(client);
    }

    return Plugin_Continue;
}

void Send(int client)
{
    PrintToConsole(client, "%sstart", MARKER);

    SendMatch(client);
    SendNextTank(client);

    for (int player = 1; player <= MaxClients; player++)
    {
        if (!IsClientInGame(player))
            continue;

        if (GetClientTeam(player) == TEAM_SURVIVOR)
            SendSurvivor(client, player);

        if (GetClientTeam(player) == TEAM_INFECTED)
            SendInfected(client, player);
    }

    PrintToConsole(client, "%send", MARKER);
}

void SendMatch(int client)
{
    int half = GameRules_GetProp("m_bInSecondHalfOfRound");
    int survivors = GameRules_GetProp("m_bAreTeamsFlipped");
    int infected = 1 - survivors;

    int survivorScore = L4D2Direct_GetVSCampaignScore(survivors);
    if (g_bIsLive)
        survivorScore += DistanceOf(survivors);

    int bonus = 0;
    int fullBonus = 0;

    if (HasNative("SMPlus_GetHealthBonus"))
    {
        bonus = SMPlus_GetHealthBonus() + SMPlus_GetDamageBonus() + SMPlus_GetPillsBonus();
        fullBonus = SMPlus_GetMaxHealthBonus() + SMPlus_GetMaxDamageBonus() + SMPlus_GetMaxPillsBonus();
    }

    char phase[8];
    char tank[8];

    PhaseName(phase, sizeof(phase));
    TankName(half, tank, sizeof(tank));

    bool hasBosses = HasNative("GetStoredTankPercent");
    bool hasFlowWitch = hasBosses && HasFlowWitch(half);

    PrintToConsole(client, "%smatch|phase=%s|half=%d|chapter=%d|chapters=%d|survivors=%d|infected=%d|bonus=%d|fullbonus=%d|progress=%d|tank=%s|tankat=%d|witchat=%d|watching=%d",
        MARKER,
        phase,
        half + 1,
        L4D_GetCurrentChapter(),
        L4D_GetMaxChapters(),
        survivorScore,
        L4D2Direct_GetVSCampaignScore(infected),
        bonus,
        fullBonus,
        Progress(),
        tank,
        hasBosses ? GetStoredTankPercent() : NONE,
        hasFlowWitch ? GetStoredWitchPercent() : NONE,
        GetEntPropEnt(client, Prop_Send, "m_hObserverTarget"));
}

void SendNextTank(int client)
{
    if (!HasNative("GetTankSelection"))
        return;

    int next = GetTankSelection();

    if (next > 0 && next <= MaxClients && IsClientInGame(next))
        PrintToConsole(client, "%snext|name=%N", MARKER, next);
}

void SendSurvivor(int client, int survivor)
{
    char character[ITEM_LENGTH];
    CharacterOf(survivor, character, sizeof(character));

    if (!IsPlayerAlive(survivor))
    {
        PrintToConsole(client, "%ssurvivor|id=%d|character=%s|state=dead|health=0|buffer=0|falls=0|lastlife=0|primary=|secondary=|throwable=|kit=|pills=|name=%N", MARKER, survivor, character, survivor);

        return;
    }

    bool isDown = GetEntProp(survivor, Prop_Send, "m_isIncapacitated", 1) == 1;
    bool isHanging = GetEntProp(survivor, Prop_Send, "m_isHangingFromLedge", 1) == 1;

    char items[SLOT_PILLS + 1][ITEM_LENGTH];
    for (int slot = SLOT_PRIMARY; slot <= SLOT_PILLS; slot++)
        ItemOf(survivor, slot, items[slot], sizeof(items[]));

    PrintToConsole(client, "%ssurvivor|id=%d|character=%s|state=%s|health=%d|buffer=%d|falls=%d|lastlife=%d|primary=%s|secondary=%s|throwable=%s|kit=%s|pills=%s|name=%N",
        MARKER,
        survivor,
        character,
        isHanging ? "hanging" : isDown ? "down" : "up",
        GetClientHealth(survivor),
        isDown ? 0 : HealthBuffer(survivor),
        GetEntProp(survivor, Prop_Send, "m_currentReviveCount"),
        GetEntProp(survivor, Prop_Send, "m_bIsOnThirdStrike", 1),
        items[SLOT_PRIMARY],
        items[SLOT_SECONDARY],
        items[SLOT_THROWABLE],
        items[SLOT_KIT],
        items[SLOT_PILLS],
        survivor);
}

void SendInfected(int client, int infected)
{
    int zombieClass = ZombieClass(infected);

    if (!IsPlayerAlive(infected))
    {
        PrintToConsole(client, "%sinfected|id=%d|class=%d|state=dead|health=0|fullhealth=0|wait=%d|ability=0|control=%d|fire=0|bot=%d|name=%N",
            MARKER,
            infected,
            zombieClass,
            RoundToFloor(L4D_GetPlayerSpawnTime(infected)),
            NONE,
            IsFakeClient(infected),
            infected);

        return;
    }

    bool isGhost = GetEntProp(infected, Prop_Send, "m_isGhost", 1) == 1;
    // A Tank that was killed stays some seconds on the map, falling, and the game keeps it alive until it is on the ground.
    bool isFalling = zombieClass == ZOMBIE_CLASS_TANK && GetEntProp(infected, Prop_Send, "m_isIncapacitated", 1) == 1;
    bool isDrivenTank = zombieClass == ZOMBIE_CLASS_TANK && !IsFakeClient(infected);

    int health = isFalling ? 0 : GetClientHealth(infected);
    int fullHealth = GetEntProp(infected, Prop_Send, "m_iMaxHealth");

    PrintToConsole(client, "%sinfected|id=%d|class=%d|state=%s|health=%d|fullhealth=%d|wait=0|ability=%d|control=%d|fire=%d|bot=%d|name=%N",
        MARKER,
        infected,
        zombieClass,
        isGhost ? "ghost" : isFalling ? "dead" : "up",
        health,
        fullHealth,
        isGhost ? 0 : AbilityWait(infected),
        isDrivenTank ? RoundToNearest(FULL) - GetEntProp(infected, Prop_Send, "m_frustration") : NONE,
        zombieClass == ZOMBIE_CLASS_TANK ? BurningTime(infected, health, fullHealth) : 0,
        IsFakeClient(infected),
        infected);
}

void PhaseName(char[] phase, int length)
{
    if (HasNative("IsInReady") && IsInReady())
        strcopy(phase, length, "ready");
    else if (HasNative("IsInPause") && IsInPause())
        strcopy(phase, length, "pause");
    else
        strcopy(phase, length, g_bIsLive ? "live" : "over");
}

void TankName(int half, char[] tank, int length)
{
    if (!HasNative("GetStoredTankPercent"))
        strcopy(tank, length, "none");
    else if (HasFlowTank(half))
        strcopy(tank, length, g_bTankIsGone ? "gone" : "flow");
    else if (HasNative("IsStaticTankMap") && IsStaticTankMap())
        strcopy(tank, length, "static");
    else
        strcopy(tank, length, IsTheLastChapter() ? "event" : "none");
}

bool IsTheLastChapter()
{
    return L4D_GetCurrentChapter() == L4D_GetMaxChapters();
}

// The game forgets the Tank of the round when it spawns, so what was seen before the round went live is kept.
bool HasFlowTank(int half)
{
    if (!g_bIsLive)
        g_bHasFlowTank = L4D2Direct_GetVSTankToSpawnThisRound(half) || IsDarkCarniRemix();
    else if (!g_bHasFlowTank)
        g_bHasFlowTank = L4D2Direct_GetVSTankToSpawnThisRound(half);

    return g_bHasFlowTank;
}

bool HasFlowWitch(int half)
{
    if (!g_bIsLive)
        g_bHasFlowWitch = L4D2Direct_GetVSWitchToSpawnThisRound(half) || IsDarkCarniRemix();
    else if (!g_bHasFlowWitch)
        g_bHasFlowWitch = L4D2Direct_GetVSWitchToSpawnThisRound(half);

    return g_bHasFlowWitch;
}

int DistanceOf(int team)
{
    int distance = 0;

    for (int survivor = 0; survivor < SURVIVOR_SLOTS; survivor++)
        distance += GameRules_GetProp("m_iVersusDistancePerSurvivor", _, survivor + SURVIVOR_SLOTS * team);

    return distance;
}

int Progress()
{
    float full = L4D2Direct_GetMapMaxFlowDistance();
    if (full <= 0.0)
        return 0;

    int leader = L4D_GetHighestFlowSurvivor();
    float flow = leader > 0 ? L4D2Direct_GetFlowDistance(leader) : L4D2_GetFurthestSurvivorFlow();
    int progress = RoundToNearest(FULL * (flow + g_hBossBuffer.FloatValue) / full);

    return progress < 0 ? 0 : progress > RoundToNearest(FULL) ? RoundToNearest(FULL) : progress;
}

void CharacterOf(int survivor, char[] character, int length)
{
    char model[PLATFORM_MAX_PATH];
    GetClientModel(survivor, model, sizeof(model));

    character[0] = '\0';

    int start = StrContains(model, SURVIVOR_MODEL);
    if (start < 0)
        return;

    strcopy(character, length, model[start + strlen(SURVIVOR_MODEL)]);

    int end = FindCharInString(character, '.');
    if (end >= 0)
        character[end] = '\0';
}

void ItemOf(int survivor, int slot, char[] item, int length)
{
    item[0] = '\0';

    int weapon = GetPlayerWeaponSlot(survivor, slot);
    if (weapon <= 0)
        return;

    char classname[ITEM_LENGTH];
    GetEntityClassname(weapon, classname, sizeof(classname));

    if (StrEqual(classname, MELEE_CLASS))
        GetEntPropString(weapon, Prop_Data, "m_strMapSetScriptName", item, length);
    else
        strcopy(item, length, classname[strlen(WEAPON_PREFIX)]);
}

int HealthBuffer(int survivor)
{
    float buffer = GetEntPropFloat(survivor, Prop_Send, "m_healthBuffer");
    float seconds = GetGameTime() - GetEntPropFloat(survivor, Prop_Send, "m_healthBufferTime");
    int left = RoundToCeil(buffer - seconds * g_hPillsDecay.FloatValue) - 1;

    return left > 0 ? left : 0;
}

int ZombieClass(int infected)
{
    return GetEntProp(infected, Prop_Send, "m_zombieClass");
}

int AbilityWait(int infected)
{
    int ability = GetEntPropEnt(infected, Prop_Send, "m_customAbility");

    if (ability <= 0 || !HasEntProp(ability, Prop_Send, "m_nextActivationTimer") || IsHoldingSomeone(infected))
        return 0;

    float duration = GetEntPropFloat(ability, Prop_Send, "m_nextActivationTimer", TIMER_DURATION);
    float timestamp = GetEntPropFloat(ability, Prop_Send, "m_nextActivationTimer", TIMER_TIMESTAMP);
    int wait = RoundToCeil(timestamp - GetGameTime());

    return wait > 0 && duration > 1.0 && duration != ABILITY_IN_USE ? wait : 0;
}

bool IsHoldingSomeone(int infected)
{
    for (int property = 0; property < sizeof(g_sVictims); property++)
    {
        if (GetEntPropEnt(infected, Prop_Send, g_sVictims[property]) > 0)
            return true;
    }

    return false;
}

int BurningTime(int tank, int health, int fullHealth)
{
    if (fullHealth <= 0 || (GetEntityFlags(tank) & FL_ONFIRE) == 0)
        return 0;

    return RoundToCeil(float(health) / float(fullHealth) * g_hTankBurn.FloatValue);
}
