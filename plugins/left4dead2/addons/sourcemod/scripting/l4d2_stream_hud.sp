#pragma semicolon 1
#pragma newdecls required

#include <sourcemod>
#include <sdktools>
#undef REQUIRE_PLUGIN
#include <l4d2_broadcast_accounts>
#include <l4d2_match_natives>
#include <l4d2_shared_queue>
#include <readyup>
#define REQUIRE_PLUGIN

#define TEAM_SPECTATOR 1
#define TEAM_SURVIVOR 2
#define TEAM_INFECTED 3
#define SURVIVOR_SLOTS 4
#define SEND_INTERVAL 0.5
// Of this many sets, one has every line, every 5 seconds, and the others only the lines that changed.
#define SETS_PER_WHOLE 10
#define LINE_LENGTH 400
// How much the end of a time can move, in milliseconds, without being another time.
#define TIME_TOLERANCE 250
#define SPECTATORS_SHOWN 8
#define NONE -1
// The owner of a line is the match, the next Tank or the client the line is about, and negative for an infected.
#define OWNER_MATCH 0
#define OWNER_NEXT_TANK 1000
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
#define PISTOL_CLASS "weapon_pistol"
#define SURVIVOR_MODEL "survivor_"
#define TIMER_DURATION 0
#define TIMER_TIMESTAMP 1
// The game fills the timer of an ability in use with this time.
#define ABILITY_IN_USE 3600.0
#define FULL 100.0
#define MILLISECONDS 1000.0

public Plugin myinfo =
{
    name        = "L4D2 - Stream HUD",
    author      = "Altair Sossai",
    description = "Writes the state of the match on the console of the accounts that broadcast it, for the HUD of the video",
    version     = "1.4.0",
    url         = "https://github.com/altair-sossai/l4d2-match-stream"
};

static const char g_sVictims[][] = { "m_tongueVictim", "m_pounceVictim", "m_jockeyVictim", "m_carryVictim", "m_pummelVictim" };

ConVar
    g_hEnabled,
    g_hBossBuffer,
    g_hPillsDecay,
    g_hSurvivorLimit;

bool g_bIsLive = false;
bool g_bHasFlowTank = false;
bool g_bHasFlowWitch = false;
bool g_bTankIsGone = false;

int g_iSet[MAXPLAYERS + 1];
int g_iDistance = 0;
int g_iFullDistance = 0;
int g_iDamage[MAXPLAYERS + 1];

// The lines of the set being made, whose line each one is, and what it says without what changes all the time.
ArrayList g_hLines;
ArrayList g_hOwners;
ArrayList g_hMeanings;
ArrayList g_hSentOwners[MAXPLAYERS + 1];
ArrayList g_hSentMeanings[MAXPLAYERS + 1];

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
    g_hSurvivorLimit = FindConVar("survivor_limit");

    HookEvent("round_start", RoundStart_Event, EventHookMode_PostNoCopy);
    HookEvent("round_end", RoundEnd_Event, EventHookMode_PostNoCopy);
    HookEvent("player_death", PlayerDeath_Event);
    HookEvent("player_hurt", PlayerHurt_Event);

    g_hLines = new ArrayList(ByteCountToCells(LINE_LENGTH));
    g_hOwners = new ArrayList();
    g_hMeanings = new ArrayList(ByteCountToCells(LINE_LENGTH));

    CreateTimer(SEND_INTERVAL, Send_Timer, _, TIMER_REPEAT);
}

public void OnMapStart()
{
    g_bIsLive = false;
    g_iFullDistance = 0;

    ForgetRound();
}

public void OnClientDisconnect(int client)
{
    g_iDamage[client] = 0;
    g_iSet[client] = 0;
}

public void OnRoundIsLive()
{
    g_bIsLive = true;
    g_bTankIsGone = false;
}

void RoundStart_Event(Event event, const char[] name, bool dontBroadcast)
{
    g_bIsLive = false;

    ForgetRound();
}

void RoundEnd_Event(Event event, const char[] name, bool dontBroadcast)
{
    g_bIsLive = false;
}

void PlayerDeath_Event(Event event, const char[] name, bool dontBroadcast)
{
    int client = GetClientOfUserId(event.GetInt("userid"));

    if (client > 0 && IsClientInGame(client) && GetClientTeam(client) == TEAM_INFECTED && ZombieClass(client) == ZOMBIE_CLASS_TANK)
        g_bTankIsGone = true;
}

void PlayerHurt_Event(Event event, const char[] name, bool dontBroadcast)
{
    if (!g_bIsLive)
        return;

    int attacker = GetClientOfUserId(event.GetInt("attacker"));
    int victim = GetClientOfUserId(event.GetInt("userid"));

    if (attacker <= 0 || victim <= 0 || GetClientTeam(attacker) != TEAM_INFECTED || GetClientTeam(victim) != TEAM_SURVIVOR)
        return;

    g_iDamage[attacker] += event.GetInt("dmg_health");
}

void ForgetRound()
{
    g_bTankIsGone = false;
    g_iDistance = 0;

    for (int client = 1; client <= MaxClients; client++)
        g_iDamage[client] = 0;
}

// Somebody who writes the marker, in the chat or in the name, could pass for this plugin on the screen of the broadcast: the game writes the name before the message, at the start of the line.
public Action OnClientSayCommand(int client, const char[] command, const char[] text)
{
    char name[MAX_NAME_LENGTH];

    if (client > 0)
        GetClientName(client, name, sizeof(name));

    return StrContains(text, MARKER_ROOT, false) >= 0 || StrContains(name, MARKER_ROOT, false) >= 0 ? Plugin_Handled : Plugin_Continue;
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
    g_hLines.Clear();
    g_hOwners.Clear();
    g_hMeanings.Clear();

    AddMatch(client);
    AddNextTank();

    for (int player = 1; player <= MaxClients; player++)
    {
        if (!IsClientInGame(player))
            continue;

        if (GetClientTeam(player) == TEAM_SURVIVOR)
            AddSurvivor(player);

        if (GetClientTeam(player) == TEAM_INFECTED)
            AddInfected(player);
    }

    // Who came in or went out is only told by a whole set.
    bool isWhole = g_iSet[client] % SETS_PER_WHOLE == 0 || !HasSameOwners(client);
    int count = 0;
    char line[LINE_LENGTH];

    if (isWhole)
        g_iSet[client] = 0;

    PrintToConsole(client, "%s%s|set=%d|at=%d", MARKER, isWhole ? "start" : "changes", g_iSet[client], Now());

    for (int i = 0; i < g_hLines.Length; i++)
    {
        if (!isWhole && IsSent(client, i))
            continue;

        g_hLines.GetString(i, line, sizeof(line));
        PrintToConsole(client, "%s%s", MARKER, line);
        count++;
    }

    if (isWhole)
        count += SendSpectators(client);

    PrintToConsole(client, "%send|lines=%d", MARKER, count);

    delete g_hSentOwners[client];
    delete g_hSentMeanings[client];

    g_hSentOwners[client] = g_hOwners.Clone();
    g_hSentMeanings[client] = g_hMeanings.Clone();
    g_iSet[client]++;
}

void AddLine(int owner, const char[] line, const char[] meaning)
{
    g_hLines.PushString(line);
    g_hOwners.Push(owner);
    g_hMeanings.PushString(meaning);
}

bool HasSameOwners(int client)
{
    if (g_hSentOwners[client] == null || g_hSentOwners[client].Length != g_hOwners.Length)
        return false;

    for (int i = 0; i < g_hOwners.Length; i++)
    {
        if (g_hSentOwners[client].Get(i) != g_hOwners.Get(i))
            return false;
    }

    return true;
}

bool IsSent(int client, int index)
{
    char meaning[LINE_LENGTH];
    char sent[LINE_LENGTH];

    g_hMeanings.GetString(index, meaning, sizeof(meaning));
    g_hSentMeanings[client].GetString(index, sent, sizeof(sent));

    return StrEqual(meaning, sent);
}

int Now()
{
    return RoundToFloor(GetGameTime() * MILLISECONDS);
}

// A time that goes down by itself is the same one: the program counts it, and only needs to know when its end moves.
int EndOf(int wait)
{
    return wait > 0 ? (Now() + wait + TIME_TOLERANCE / 2) / TIME_TOLERANCE : 0;
}

void AddMatch(int client)
{
    int half = GameRules_GetProp("m_bInSecondHalfOfRound");
    int survivors = GameRules_GetProp("m_bAreTeamsFlipped");
    int infected = 1 - survivors;

    int survivorScore = L4D2Direct_GetVSCampaignScore(survivors);
    if (g_bIsLive)
    {
        // The game adds it to the score when the round ends, and it stays on the screen until the next one.
        g_iDistance = DistanceOf(survivors);
        survivorScore += g_iDistance;
    }

    // The match modes make it zero while a Tank is alive, so that nobody scores by running from it.
    int fullDistance = L4D_GetVersusMaxCompletionScore() / SURVIVOR_SLOTS * g_hSurvivorLimit.IntValue;
    if (fullDistance > 0)
        g_iFullDistance = fullDistance;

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

    char line[LINE_LENGTH];

    Format(line, sizeof(line), "match|phase=%s|half=%d|chapter=%d|chapters=%d|survivors=%d|infected=%d|distance=%d|fulldistance=%d|bonus=%d|fullbonus=%d|progress=%d|tank=%s|tankat=%d|witchat=%d|tankcontrol=%d|watching=%d",
        phase,
        half + 1,
        L4D_GetCurrentChapter(),
        L4D_GetMaxChapters(),
        survivorScore,
        L4D2Direct_GetVSCampaignScore(infected),
        g_iDistance,
        g_iFullDistance,
        bonus,
        fullBonus,
        Progress(),
        tank,
        hasBosses ? GetStoredTankPercent() : NONE,
        hasFlowWitch ? GetStoredWitchPercent() : NONE,
        L4D2Direct_GetTankPassedCount(),
        GetEntPropEnt(client, Prop_Send, "m_hObserverTarget"));

    AddLine(OWNER_MATCH, line, line);
}

void AddNextTank()
{
    if (!HasNative("GetTankSelection"))
        return;

    int next = GetTankSelection();

    if (next <= 0 || next > MaxClients || !IsClientInGame(next))
        return;

    char line[LINE_LENGTH];

    Format(line, sizeof(line), "next|name=%N", next);
    AddLine(OWNER_NEXT_TANK, line, line);
}

int SendSpectators(int client)
{
    int waiting[MAXPLAYERS + 1];
    int spectators[MAXPLAYERS + 1];
    int places[MAXPLAYERS + 1];
    bool isListed[MAXPLAYERS + 1];

    int count = 0;
    int waitingCount = HasNative("L4D2Queue_GetPlayers") ? L4D2Queue_GetPlayers(waiting, sizeof(waiting)) : 0;

    for (int i = 0; i < waitingCount; i++)
    {
        if (!IsSpectator(waiting[i]))
            continue;

        isListed[waiting[i]] = true;
        spectators[count] = waiting[i];
        places[count++] = i + 1;
    }

    for (int player = 1; player <= MaxClients; player++)
    {
        if (!isListed[player] && IsSpectator(player))
            spectators[count++] = player;
    }

    PrintToConsole(client, "%sspectators|count=%d", MARKER, count);

    int shown = count < SPECTATORS_SHOWN ? count : SPECTATORS_SHOWN;

    for (int i = 0; i < shown; i++)
        PrintToConsole(client, "%sspectator|place=%d|name=%N", MARKER, places[i], spectators[i]);

    return shown + 1;
}

bool IsSpectator(int client)
{
    return IsClientInGame(client) && !IsFakeClient(client) && GetClientTeam(client) == TEAM_SPECTATOR && !L4D2Broadcast_IsBroadcastAccount(client);
}

void AddSurvivor(int survivor)
{
    char line[LINE_LENGTH];
    char meaning[LINE_LENGTH];
    char character[ITEM_LENGTH];

    CharacterOf(survivor, character, sizeof(character));

    if (!IsPlayerAlive(survivor))
    {
        Format(meaning, sizeof(meaning), "survivor|id=%d|character=%s|state=dead|health=0|buffer=0|falls=0|lastlife=0|primary=|secondary=|dual=0|throwable=|kit=|pills=", survivor, character);
    }
    else
    {
        bool isDown = GetEntProp(survivor, Prop_Send, "m_isIncapacitated", 1) == 1;
        bool isHanging = GetEntProp(survivor, Prop_Send, "m_isHangingFromLedge", 1) == 1;

        char items[SLOT_PILLS + 1][ITEM_LENGTH];
        for (int slot = SLOT_PRIMARY; slot <= SLOT_PILLS; slot++)
            ItemOf(survivor, slot, items[slot], sizeof(items[]));

        Format(meaning, sizeof(meaning), "survivor|id=%d|character=%s|state=%s|health=%d|buffer=%d|falls=%d|lastlife=%d|primary=%s|secondary=%s|dual=%d|throwable=%s|kit=%s|pills=%s",
            survivor,
            character,
            isHanging ? "hanging" : isDown ? "down" : "up",
            GetClientHealth(survivor),
            isDown ? 0 : HealthBuffer(survivor),
            GetEntProp(survivor, Prop_Send, "m_currentReviveCount"),
            GetEntProp(survivor, Prop_Send, "m_bIsOnThirdStrike", 1),
            items[SLOT_PRIMARY],
            items[SLOT_SECONDARY],
            HasTwoPistols(survivor),
            items[SLOT_THROWABLE],
            items[SLOT_KIT],
            items[SLOT_PILLS]);
    }

    // The connection changes in every set: it goes along with the rest, and at least in the whole sets.
    Format(line, sizeof(line), "%s|ping=%d|name=%N", meaning, Ping(survivor), survivor);
    Format(meaning, sizeof(meaning), "%s|name=%N", meaning, survivor);
    AddLine(survivor, line, meaning);
}

void AddInfected(int infected)
{
    int zombieClass = ZombieClass(infected);
    int health = 0;
    int fullHealth = 0;
    int wait = 0;
    int recharge = 0;
    int fullRecharge = 0;
    int control = NONE;
    char state[8] = "dead";

    if (IsPlayerAlive(infected))
    {
        bool isGhost = GetEntProp(infected, Prop_Send, "m_isGhost", 1) == 1;
        // A Tank that was killed stays some seconds on the map, falling, and the game keeps it alive until it is on the ground.
        bool isFalling = zombieClass == ZOMBIE_CLASS_TANK && GetEntProp(infected, Prop_Send, "m_isIncapacitated", 1) == 1;
        float fullTime = 0.0;
        float time = isGhost ? 0.0 : AbilityRecharge(infected, fullTime);

        strcopy(state, sizeof(state), isGhost ? "ghost" : isFalling ? "dead" : "up");

        health = isFalling ? 0 : GetClientHealth(infected);
        fullHealth = GetEntProp(infected, Prop_Send, "m_iMaxHealth");
        recharge = RoundToCeil(time * MILLISECONDS);
        fullRecharge = RoundToCeil(fullTime * MILLISECONDS);

        if (zombieClass == ZOMBIE_CLASS_TANK && !IsFakeClient(infected))
            control = RoundToNearest(FULL) - GetEntProp(infected, Prop_Send, "m_frustration");
    }
    else
    {
        wait = RoundToFloor(L4D_GetPlayerSpawnTime(infected) * MILLISECONDS);
    }

    char line[LINE_LENGTH];
    char meaning[LINE_LENGTH];

    Format(line, sizeof(line), "infected|id=%d|class=%d|state=%s|health=%d|fullhealth=%d|waitms=%d|rechargems=%d|fullrechargems=%d|control=%d|damage=%d|ping=%d|bot=%d|name=%N",
        infected, zombieClass, state, health, fullHealth, wait, recharge, fullRecharge, control, g_iDamage[infected], Ping(infected), IsFakeClient(infected), infected);

    Format(meaning, sizeof(meaning), "%d|%s|%d|%d|%d|%d|%d|%d|%d|%d|%N",
        zombieClass, state, health, fullHealth, EndOf(wait), EndOf(recharge), fullRecharge, control, g_iDamage[infected], IsFakeClient(infected), infected);

    AddLine(-infected, line, meaning);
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
        strcopy(tank, length, L4D_GetCurrentChapter() == L4D_GetMaxChapters() ? "event" : "none");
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

bool HasTwoPistols(int survivor)
{
    int weapon = GetPlayerWeaponSlot(survivor, SLOT_SECONDARY);
    if (weapon <= 0)
        return false;

    char classname[ITEM_LENGTH];
    GetEntityClassname(weapon, classname, sizeof(classname));

    return StrEqual(classname, PISTOL_CLASS) && GetEntProp(weapon, Prop_Send, "m_isDualWielding", 1) == 1;
}

int Ping(int client)
{
    return IsFakeClient(client) ? NONE : RoundToNearest(GetClientAvgLatency(client, NetFlow_Both) * MILLISECONDS);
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

// The seconds left to use the ability again, and how many they were at first.
float AbilityRecharge(int infected, float &duration)
{
    int ability = GetEntPropEnt(infected, Prop_Send, "m_customAbility");

    if (ability <= 0 || !HasEntProp(ability, Prop_Send, "m_nextActivationTimer") || IsHoldingSomeone(infected))
        return 0.0;

    duration = GetEntPropFloat(ability, Prop_Send, "m_nextActivationTimer", TIMER_DURATION);
    float timestamp = GetEntPropFloat(ability, Prop_Send, "m_nextActivationTimer", TIMER_TIMESTAMP);
    float wait = timestamp - GetGameTime();

    if (wait <= 0.0 || duration <= 1.0 || duration == ABILITY_IN_USE)
        return 0.0;

    return wait;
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
