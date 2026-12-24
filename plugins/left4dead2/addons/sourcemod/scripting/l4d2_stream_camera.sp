#pragma semicolon 1
#pragma newdecls required

#include <sourcemod>
#include <sdktools>
#undef REQUIRE_PLUGIN
#include <caster_system>
#include <l4d2_broadcast_accounts>
#define REQUIRE_PLUGIN
#include <colors>

#define TEAM_SPECTATOR 1
#define TEAM_SURVIVOR 2
#define TEAM_INFECTED 3
#define OBSERVER_FIRST_PERSON 4
#define OBSERVER_THIRD_PERSON 5
#define DIRECTOR_INTERVAL 1.0
#define MODEL_LENGTH 128
#define TARGET_LENGTH 64
#define PERCENT 100
#define CHARACTER_COUNT 8
#define AUTOMATIC_ARGUMENT "auto"
#define OBSERVER_MODE_PROPERTY "m_iObserverMode"
#define OBSERVER_TARGET_PROPERTY "m_hObserverTarget"
#define GHOST_PROPERTY "m_isGhost"
#define ZOMBIE_CLASS_PROPERTY "m_zombieClass"
#define ZOMBIE_CLASS_TANK 8
#define WELCOME_PANEL "info"
#define CASTER_LIBRARY "caster_system"
#define BROADCAST_ACCOUNTS_LIBRARY "l4d2_broadcast_accounts"

public Plugin myinfo =
{
    name        = "L4D2 - Stream Camera",
    author      = "Altair Sossai",
    description = "Keeps the accounts that broadcast the match as spectators and chooses which player they watch",
    version     = "1.2.0",
    url         = "https://github.com/altair-sossai/l4d2-match-stream"
};

static const char g_sCharacterModels[CHARACTER_COUNT][] = { "gambler", "producer", "coach", "mechanic", "namvet", "teenangst", "biker", "manager" };
static const char g_sCharacterNames[CHARACTER_COUNT][] = { "nick", "rochelle", "coach", "ellis", "bill", "zoey", "francis", "louis" };

ConVar
    g_hEnabled,
    g_hMinSeconds,
    g_hMaxSeconds,
    g_hThirdPersonChance,
    g_hInfectedChance,
    g_hTankSeconds,
    g_hTankChance,
    g_hRequests,
    g_hRequestSeconds,
    g_hRequestCooldown,
    g_hCaster;

bool g_bBroadcaster[MAXPLAYERS + 1];
bool g_bCasterSystemIsAvailable;
bool g_bBroadcastAccountsIsAvailable;

float g_fNextSwitch[MAXPLAYERS + 1];
float g_fNextRequest[MAXPLAYERS + 1];
float g_fRequestUntil = 0.0;
float g_fTankUntil = 0.0;

int g_iRequestedUserId = 0;
int g_iTankUserId = 0;

public void OnPluginStart()
{
    LoadTranslations("l4d2_stream_camera.phrases");

    g_hEnabled = CreateConVar("stream_camera_enabled", "1", "Keeps the broadcast accounts as spectators and chooses which player they watch", FCVAR_NOTIFY, true, 0.0, true, 1.0);
    g_hMinSeconds = CreateConVar("stream_camera_min_seconds", "15", "Shortest time the camera stays on one player, in seconds", FCVAR_NOTIFY, true, 3.0);
    g_hMaxSeconds = CreateConVar("stream_camera_max_seconds", "30", "Longest time the camera stays on one player, in seconds", FCVAR_NOTIFY, true, 3.0);
    g_hThirdPersonChance = CreateConVar("stream_camera_third_person_chance", "30", "Chance, from 0 to 100, of showing a player in third person instead of first person", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hInfectedChance = CreateConVar("stream_camera_infected_chance", "30", "Chance, from 0 to 100, of showing an infected player instead of a survivor", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hTankSeconds = CreateConVar("stream_camera_tank_seconds", "20", "Time the camera stays on the Tank, in third person, when it spawns or changes hands, in seconds; 0 leaves the Tank to chance", FCVAR_NOTIFY, true, 0.0);
    g_hTankChance = CreateConVar("stream_camera_tank_chance", "50", "Chance, from 0 to 100, of showing the Tank, in third person, each time the camera switches while it is alive", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hRequests = CreateConVar("stream_camera_requests", "1", "Lets the players choose who the broadcast shows with !cam", FCVAR_NOTIFY, true, 0.0, true, 1.0);
    g_hRequestSeconds = CreateConVar("stream_camera_request_seconds", "60", "Time the camera stays on the player asked with !cam, in seconds", FCVAR_NOTIFY, true, 5.0);
    g_hRequestCooldown = CreateConVar("stream_camera_request_cooldown", "30", "Time a player waits to use !cam again, in seconds", FCVAR_NOTIFY, true, 0.0);
    g_hCaster = CreateConVar("stream_camera_caster", "1", "Registers the broadcast accounts as casters when the match mode has the caster system, and reconnects them once so that their addons load", FCVAR_NOTIFY, true, 0.0, true, 1.0);

    RegConsoleCmd("sm_cam", Camera_Command, "Chooses who the broadcast shows: sm_cam <player or character>, or sm_cam auto");

    CreateTimer(DIRECTOR_INTERVAL, Director_Timer, _, TIMER_REPEAT);
}

public void OnAllPluginsLoaded()
{
    g_bCasterSystemIsAvailable = LibraryExists(CASTER_LIBRARY);
    g_bBroadcastAccountsIsAvailable = LibraryExists(BROADCAST_ACCOUNTS_LIBRARY);
}

public void OnLibraryAdded(const char[] name)
{
    if (StrEqual(name, CASTER_LIBRARY))
        g_bCasterSystemIsAvailable = true;

    if (StrEqual(name, BROADCAST_ACCOUNTS_LIBRARY))
        g_bBroadcastAccountsIsAvailable = true;
}

public void OnLibraryRemoved(const char[] name)
{
    if (StrEqual(name, CASTER_LIBRARY))
        g_bCasterSystemIsAvailable = false;

    if (StrEqual(name, BROADCAST_ACCOUNTS_LIBRARY))
        g_bBroadcastAccountsIsAvailable = false;
}

public void OnCasterRegistered(int client)
{
    if (g_hEnabled.BoolValue && g_hCaster.BoolValue && IsBroadcastAccount(client))
        ReconnectClient(client);
}

public void OnClientPostAdminCheck(int client)
{
    g_fNextSwitch[client] = 0.0;
    g_fNextRequest[client] = 0.0;
}

public void OnClientDisconnect(int client)
{
    g_bBroadcaster[client] = false;
}

void RefreshBroadcasters()
{
    for (int client = 1; client <= MaxClients; client++)
        g_bBroadcaster[client] = IsClientInGame(client) && IsBroadcastAccount(client);
}

bool IsBroadcastAccount(int client)
{
    return g_bBroadcastAccountsIsAvailable && L4D2Broadcast_IsBroadcastAccount(client);
}

bool HasBroadcaster()
{
    for (int client = 1; client <= MaxClients; client++)
    {
        if (g_bBroadcaster[client] && IsClientInGame(client))
            return true;
    }

    return false;
}

Action Director_Timer(Handle timer)
{
    if (!g_hEnabled.BoolValue)
        return Plugin_Continue;

    RefreshBroadcasters();

    float now = GetEngineTime();
    int requested = RequestedTarget(now);
    int tank = LivingTank();
    int tankUserId = tank > 0 ? GetClientUserId(tank) : 0;

    if (tankUserId != g_iTankUserId)
    {
        g_iTankUserId = tankUserId;
        g_fTankUntil = now + g_hTankSeconds.FloatValue;
    }

    for (int client = 1; client <= MaxClients; client++)
    {
        if (!g_bBroadcaster[client] || !IsClientInGame(client))
            continue;

        if (g_hCaster.BoolValue && g_bCasterSystemIsAvailable && !IsClientCaster(client))
            ServerCommand("sm_caster #%d", GetClientUserId(client));

        ShowVGUIPanel(client, WELCOME_PANEL, _, false);

        if (GetClientTeam(client) != TEAM_SPECTATOR)
        {
            ChangeClientTeam(client, TEAM_SPECTATOR);
            continue;
        }

        Direct(client, requested, tank, now);
    }

    return Plugin_Continue;
}

void Direct(int client, int requested, int tank, float now)
{
    int current = GetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY);

    if (requested > 0)
    {
        if (current != requested || !IsDirectedMode(client))
            Watch(client, requested, OBSERVER_FIRST_PERSON);

        g_fNextSwitch[client] = 0.0;

        return;
    }

    if (tank > 0 && now < g_fTankUntil)
    {
        if (current != tank || GetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY) != OBSERVER_THIRD_PERSON)
            Watch(client, tank, OBSERVER_THIRD_PERSON);

        g_fNextSwitch[client] = 0.0;

        return;
    }

    if (IsWatchable(current) && IsDirectedMode(client) && now < g_fNextSwitch[client])
        return;

    int target = tank > 0 && tank != current && HasChance(g_hTankChance) ? tank : RandomTarget(current);
    if (target <= 0)
        return;

    Watch(client, target, target == tank ? OBSERVER_THIRD_PERSON : RandomMode());

    g_fNextSwitch[client] = now + GetRandomFloat(g_hMinSeconds.FloatValue, g_hMaxSeconds.FloatValue);
}

void Watch(int client, int target, int mode)
{
    SetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY, mode);
    SetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY, target);
}

bool IsDirectedMode(int client)
{
    int mode = GetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY);

    return mode == OBSERVER_FIRST_PERSON || mode == OBSERVER_THIRD_PERSON;
}

int RandomMode()
{
    return HasChance(g_hThirdPersonChance) ? OBSERVER_THIRD_PERSON : OBSERVER_FIRST_PERSON;
}

bool HasChance(ConVar chance)
{
    return GetRandomInt(1, PERCENT) <= chance.IntValue;
}

bool IsOnATeam(int client)
{
    if (client <= 0 || client > MaxClients || !IsClientInGame(client))
        return false;

    int team = GetClientTeam(client);

    return team == TEAM_SURVIVOR || team == TEAM_INFECTED;
}

bool IsWatchable(int client)
{
    if (!IsOnATeam(client) || !IsPlayerAlive(client))
        return false;

    return GetClientTeam(client) == TEAM_SURVIVOR || GetEntProp(client, Prop_Send, GHOST_PROPERTY) == 0;
}

int LivingTank()
{
    for (int client = 1; client <= MaxClients; client++)
    {
        if (IsWatchable(client) && GetClientTeam(client) == TEAM_INFECTED && GetEntProp(client, Prop_Send, ZOMBIE_CLASS_PROPERTY) == ZOMBIE_CLASS_TANK)
            return client;
    }

    return 0;
}

int RandomTarget(int current)
{
    int firstTeam = HasChance(g_hInfectedChance) ? TEAM_INFECTED : TEAM_SURVIVOR;
    int secondTeam = firstTeam == TEAM_INFECTED ? TEAM_SURVIVOR : TEAM_INFECTED;

    int[] candidates = new int[MaxClients];

    int count = Candidates(firstTeam, false, candidates);

    if (count == 0)
        count = Candidates(secondTeam, false, candidates);

    if (count == 0)
        count = Candidates(TEAM_SURVIVOR, true, candidates);

    if (count == 0)
        count = Candidates(TEAM_INFECTED, true, candidates);

    if (count == 0)
        return 0;

    int index = GetRandomInt(0, count - 1);

    if (candidates[index] == current)
        index = (index + 1) % count;

    return candidates[index];
}

int Candidates(int team, bool bots, int[] candidates)
{
    int count = 0;

    for (int client = 1; client <= MaxClients; client++)
    {
        if (IsWatchable(client) && GetClientTeam(client) == team && IsFakeClient(client) == bots)
            candidates[count++] = client;
    }

    return count;
}

int RequestedTarget(float now)
{
    if (g_iRequestedUserId == 0)
        return 0;

    int target = GetClientOfUserId(g_iRequestedUserId);

    if (now >= g_fRequestUntil || !IsOnATeam(target))
    {
        g_iRequestedUserId = 0;

        return 0;
    }

    return IsWatchable(target) ? target : 0;
}

Action Camera_Command(int client, int args)
{
    if (!g_hEnabled.BoolValue || !g_hRequests.BoolValue)
    {
        CReplyToCommand(client, "%t %t", "Tag", "RequestsOff");

        return Plugin_Handled;
    }

    if (!HasBroadcaster())
    {
        CReplyToCommand(client, "%t %t", "Tag", "NoStream");

        return Plugin_Handled;
    }

    if (args < 1)
    {
        CReplyToCommand(client, "%t %t", "Tag", "Usage");

        return Plugin_Handled;
    }

    char argument[TARGET_LENGTH];
    GetCmdArgString(argument, sizeof(argument));
    StripQuotes(argument);
    TrimString(argument);

    char requester[MAX_NAME_LENGTH];
    GetClientName(client, requester, sizeof(requester));

    if (StrEqual(argument, AUTOMATIC_ARGUMENT, false))
    {
        if (g_iRequestedUserId == 0)
        {
            CReplyToCommand(client, "%t %t", "Tag", "Automatic", requester);

            return Plugin_Handled;
        }

        g_iRequestedUserId = 0;

        CPrintToChatAll("%t %t", "Tag", "Automatic", requester);

        return Plugin_Handled;
    }

    float now = GetEngineTime();

    if (client > 0 && now < g_fNextRequest[client])
    {
        CReplyToCommand(client, "%t %t", "Tag", "Wait", RoundToCeil(g_fNextRequest[client] - now));

        return Plugin_Handled;
    }

    int target = FindPlayer(argument);
    if (target <= 0)
    {
        CReplyToCommand(client, "%t %t", "Tag", "NotFound", argument);

        return Plugin_Handled;
    }

    g_iRequestedUserId = GetClientUserId(target);
    g_fRequestUntil = now + g_hRequestSeconds.FloatValue;
    g_fNextRequest[client] = now + g_hRequestCooldown.FloatValue;

    char name[MAX_NAME_LENGTH];
    GetClientName(target, name, sizeof(name));

    CPrintToChatAll("%t %t", "Tag", "Requested", requester, name, g_hRequestSeconds.IntValue);

    return Plugin_Handled;
}

int FindPlayer(const char[] argument)
{
    int character = CharacterOf(argument);

    if (character >= 0)
    {
        for (int client = 1; client <= MaxClients; client++)
        {
            if (IsOnATeam(client) && GetClientTeam(client) == TEAM_SURVIVOR && IsCharacter(client, character))
                return client;
        }
    }

    char name[MAX_NAME_LENGTH];

    for (int client = 1; client <= MaxClients; client++)
    {
        if (!IsOnATeam(client))
            continue;

        GetClientName(client, name, sizeof(name));

        if (StrContains(name, argument, false) >= 0)
            return client;
    }

    return 0;
}

int CharacterOf(const char[] argument)
{
    for (int character = 0; character < CHARACTER_COUNT; character++)
    {
        if (StrEqual(argument, g_sCharacterNames[character], false))
            return character;
    }

    return -1;
}

bool IsCharacter(int client, int character)
{
    char model[MODEL_LENGTH];
    GetClientModel(client, model, sizeof(model));

    return StrContains(model, g_sCharacterModels[character], false) >= 0;
}
