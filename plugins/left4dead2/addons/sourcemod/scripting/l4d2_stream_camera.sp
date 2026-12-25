#pragma semicolon 1
#pragma newdecls required

#include <sourcemod>
#include <sdktools>
#undef REQUIRE_PLUGIN
#include <caster_system>
#include <l4d2_broadcast_accounts>
#include <readyup>
#define REQUIRE_PLUGIN

#define TEAM_SPECTATOR 1
#define TEAM_SURVIVOR 2
#define TEAM_INFECTED 3
#define OBSERVER_FIRST_PERSON 4
#define OBSERVER_THIRD_PERSON 5
#define DIRECTOR_INTERVAL 1.0
#define PERCENT 100
#define PITCH 0
#define YAW 1
#define HALF_TURN 180.0
#define FULL_TURN 360.0
// The share of the angle left that the camera turns in one second: it stays behind the player without copying every flick of the mouse.
#define FOLLOW_SPEED 4.0
#define OBSERVER_MODE_PROPERTY "m_iObserverMode"
#define OBSERVER_TARGET_PROPERTY "m_hObserverTarget"
#define GHOST_PROPERTY "m_isGhost"
#define ZOMBIE_CLASS_PROPERTY "m_zombieClass"
#define ZOMBIE_CLASS_TANK 8
#define WELCOME_PANEL "info"
#define CASTER_LIBRARY "caster_system"
#define BROADCAST_ACCOUNTS_LIBRARY "l4d2_broadcast_accounts"
#define READY_UP_LIBRARY "readyup"

public Plugin myinfo =
{
    name        = "L4D2 - Stream Camera",
    author      = "Altair Sossai",
    description = "Keeps the accounts that broadcast the match as spectators and chooses which player they watch",
    version     = "1.4.0",
    url         = "https://github.com/altair-sossai/l4d2-match-stream"
};

ConVar
    g_hEnabled,
    g_hMinSeconds,
    g_hMaxSeconds,
    g_hThirdPersonChance,
    g_hInfectedChance,
    g_hTankSeconds,
    g_hTankChance,
    g_hCaster,
    g_hThirdPersonPitch,
    g_hHideReadyPanel;

bool g_bCasterSystemIsAvailable;
bool g_bBroadcastAccountsIsAvailable;
bool g_bReadyUpIsAvailable;
bool g_bCameraIsBehind[MAXPLAYERS + 1];

float g_fNextSwitch[MAXPLAYERS + 1];
float g_fCameraYaw[MAXPLAYERS + 1];
float g_fTankUntil = 0.0;

int g_iTankUserId = 0;

public void OnPluginStart()
{
    g_hEnabled = CreateConVar("stream_camera_enabled", "1", "Keeps the broadcast accounts as spectators and chooses which player they watch", FCVAR_NOTIFY, true, 0.0, true, 1.0);
    g_hMinSeconds = CreateConVar("stream_camera_min_seconds", "15", "Shortest time the camera stays on one player, in seconds", FCVAR_NOTIFY, true, 3.0);
    g_hMaxSeconds = CreateConVar("stream_camera_max_seconds", "30", "Longest time the camera stays on one player, in seconds", FCVAR_NOTIFY, true, 3.0);
    g_hThirdPersonChance = CreateConVar("stream_camera_third_person_chance", "30", "Chance, from 0 to 100, of showing a player in third person instead of first person", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hInfectedChance = CreateConVar("stream_camera_infected_chance", "30", "Chance, from 0 to 100, of showing an infected player instead of a survivor", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hTankSeconds = CreateConVar("stream_camera_tank_seconds", "20", "Time the camera stays on the Tank, in third person, when it spawns or changes hands, in seconds; 0 leaves the Tank to chance", FCVAR_NOTIFY, true, 0.0);
    g_hTankChance = CreateConVar("stream_camera_tank_chance", "50", "Chance, from 0 to 100, of showing the Tank, in third person, each time the camera switches while it is alive", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hCaster = CreateConVar("stream_camera_caster", "1", "Registers the broadcast accounts as casters when the match mode has the caster system, and reconnects them once so that their addons load", FCVAR_NOTIFY, true, 0.0, true, 1.0);
    g_hThirdPersonPitch = CreateConVar("stream_camera_third_person_pitch", "10", "How far down the camera looks in third person, in degrees: 0 looks straight ahead", FCVAR_NOTIFY, true, -89.0, true, 89.0);
    g_hHideReadyPanel = CreateConVar("stream_camera_hide_ready_panel", "1", "Hides the panel of the ready-up from the broadcast accounts, which covers the left of the picture", FCVAR_NOTIFY, true, 0.0, true, 1.0);

    CreateTimer(DIRECTOR_INTERVAL, Director_Timer, _, TIMER_REPEAT);
}

public void OnAllPluginsLoaded()
{
    g_bCasterSystemIsAvailable = LibraryExists(CASTER_LIBRARY);
    g_bBroadcastAccountsIsAvailable = LibraryExists(BROADCAST_ACCOUNTS_LIBRARY);
    g_bReadyUpIsAvailable = LibraryExists(READY_UP_LIBRARY);
}

public void OnLibraryAdded(const char[] name)
{
    if (StrEqual(name, CASTER_LIBRARY))
        g_bCasterSystemIsAvailable = true;

    if (StrEqual(name, BROADCAST_ACCOUNTS_LIBRARY))
        g_bBroadcastAccountsIsAvailable = true;

    if (StrEqual(name, READY_UP_LIBRARY))
        g_bReadyUpIsAvailable = true;
}

public void OnLibraryRemoved(const char[] name)
{
    if (StrEqual(name, CASTER_LIBRARY))
        g_bCasterSystemIsAvailable = false;

    if (StrEqual(name, BROADCAST_ACCOUNTS_LIBRARY))
        g_bBroadcastAccountsIsAvailable = false;

    if (StrEqual(name, READY_UP_LIBRARY))
        g_bReadyUpIsAvailable = false;
}

public void OnCasterRegistered(int client)
{
    if (g_hEnabled.BoolValue && g_hCaster.BoolValue && IsBroadcastAccount(client))
        ReconnectClient(client);
}

public void OnClientPostAdminCheck(int client)
{
    g_fNextSwitch[client] = 0.0;
}

public void OnGameFrame()
{
    if (!g_hEnabled.BoolValue)
        return;

    for (int client = 1; client <= MaxClients; client++)
    {
        if (IsClientInGame(client) && IsBroadcastAccount(client))
            StayBehind(client);
    }
}

bool IsBroadcastAccount(int client)
{
    return g_bBroadcastAccountsIsAvailable && L4D2Broadcast_IsBroadcastAccount(client);
}

// In third person the game draws the camera where the spectator looks, and nobody moves the mouse of a broadcast account: without this the camera keeps the last angle it had, often looking at the ground.
void StayBehind(int client)
{
    if (GetClientTeam(client) != TEAM_SPECTATOR || GetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY) != OBSERVER_THIRD_PERSON)
        return;

    int target = GetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY);
    if (!IsWatchable(target))
        return;

    float eyes[3];
    GetClientEyeAngles(target, eyes);

    float turn = eyes[YAW] - g_fCameraYaw[client];

    while (turn > HALF_TURN)
        turn -= FULL_TURN;

    while (turn < -HALF_TURN)
        turn += FULL_TURN;

    float share = FOLLOW_SPEED * GetGameFrameTime();

    // A camera that has just changed player goes behind the new one at once.
    if (!g_bCameraIsBehind[client] || share > 1.0)
        share = 1.0;

    g_fCameraYaw[client] += turn * share;
    g_bCameraIsBehind[client] = true;

    float angles[3];
    angles[PITCH] = g_hThirdPersonPitch.FloatValue;
    angles[YAW] = g_fCameraYaw[client];

    TeleportEntity(client, NULL_VECTOR, angles, NULL_VECTOR);
}

Action Director_Timer(Handle timer)
{
    if (!g_hEnabled.BoolValue)
        return Plugin_Continue;

    float now = GetEngineTime();
    int tank = LivingTank();
    int tankUserId = tank > 0 ? GetClientUserId(tank) : 0;

    if (tankUserId != g_iTankUserId)
    {
        g_iTankUserId = tankUserId;
        g_fTankUntil = now + g_hTankSeconds.FloatValue;
    }

    for (int client = 1; client <= MaxClients; client++)
    {
        if (!IsClientInGame(client) || !IsBroadcastAccount(client))
            continue;

        if (g_hCaster.BoolValue && g_bCasterSystemIsAvailable && !IsClientCaster(client))
            ServerCommand("sm_caster #%d", GetClientUserId(client));

        ShowVGUIPanel(client, WELCOME_PANEL, _, false);

        if (g_hHideReadyPanel.BoolValue && g_bReadyUpIsAvailable && IsInReady())
            ToggleReadyPanel(false, client);

        if (GetClientTeam(client) != TEAM_SPECTATOR)
        {
            ChangeClientTeam(client, TEAM_SPECTATOR);
            continue;
        }

        Direct(client, tank, now);
    }

    return Plugin_Continue;
}

void Direct(int client, int tank, float now)
{
    int current = GetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY);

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

    g_bCameraIsBehind[client] = false;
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
