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
// The time a player is left alone after it is in the game, before it is made a caster and sent back in.
#define CASTER_DELAY 10.0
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
#define INCAPACITATED_PROPERTY "m_isIncapacitated"
#define ZOMBIE_CLASS_PROPERTY "m_zombieClass"
#define ZOMBIE_CLASS_TANK 8
#define WELCOME_PANEL "info"
#define CASTER_LIBRARY "caster_system"
#define BROADCAST_ACCOUNTS_LIBRARY "l4d2_broadcast_accounts"
#define READY_UP_LIBRARY "readyup"
#define MOMENT_FIELD_LENGTH 16
// The director runs once a second, and the interest of a player falls by half every 5 seconds.
#define INTEREST_KEPT_PER_SECOND 0.87
#define INTEREST_LIMIT 200.0
#define ACTION_INTEREST 30.0
#define ACTION_LEAD 1.5
#define HELD_INTEREST 50.0
#define DOWN_INTEREST 15.0
#define TANK_INTEREST 30.0
#define BOT_INTEREST 0.5
#define SPAWN_INTEREST 60.0
#define HIT_INTEREST_PER_DAMAGE 0.5
#define SHOT_INTEREST_PER_DAMAGE 0.02
#define DAMAGE_LIMIT 300.0

public Plugin myinfo =
{
    name        = "L4D2 - Stream Camera",
    author      = "Altair Sossai",
    description = "Keeps the accounts that broadcast the match as spectators and chooses which player they watch",
    version     = "1.6.0",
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
    g_hHideReadyPanel,
    g_hDirector,
    g_hActionSeconds;

enum struct Moment
{
    char actor[MOMENT_FIELD_LENGTH];
    char subject[MOMENT_FIELD_LENGTH];
    float actorInterest;
    float subjectInterest;
}

StringMap g_hMoments;

static const char g_sHolders[][] = { "m_pounceAttacker", "m_jockeyAttacker", "m_pummelAttacker", "m_carryAttacker", "m_tongueOwner" };

bool g_bCasterSystemIsAvailable;
bool g_bBroadcastAccountsIsAvailable;
bool g_bReadyUpIsAvailable;
bool g_bCameraIsBehind[MAXPLAYERS + 1];
bool g_bWasGhost[MAXPLAYERS + 1];
bool g_bIsOnTheAction[MAXPLAYERS + 1];

float g_fNextSwitch[MAXPLAYERS + 1];
float g_fCameraYaw[MAXPLAYERS + 1];
float g_fShotStart[MAXPLAYERS + 1];
float g_fInterest[MAXPLAYERS + 1];
float g_fActiveSince[MAXPLAYERS + 1];
float g_fTankUntil = 0.0;

int g_iTankUserId = 0;

public void OnPluginStart()
{
    g_hEnabled = CreateConVar("stream_camera_enabled", "1", "Keeps the broadcast accounts as spectators and chooses which player they watch", FCVAR_NOTIFY, true, 0.0, true, 1.0);
    g_hMinSeconds = CreateConVar("stream_camera_min_seconds", "15", "Shortest time the camera stays on one player while nothing happens, in seconds", FCVAR_NOTIFY, true, 3.0);
    g_hMaxSeconds = CreateConVar("stream_camera_max_seconds", "30", "Longest time the camera stays on one player while nothing happens, in seconds", FCVAR_NOTIFY, true, 3.0);
    g_hThirdPersonChance = CreateConVar("stream_camera_third_person_chance", "30", "Chance, from 0 to 100, of showing a survivor in third person instead of first person; an infected player is always shown in third person", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hInfectedChance = CreateConVar("stream_camera_infected_chance", "30", "Chance, from 0 to 100, of showing an infected player instead of a survivor", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hTankSeconds = CreateConVar("stream_camera_tank_seconds", "20", "Time the camera stays on the Tank, in third person, when it spawns or changes hands, in seconds; 0 leaves the Tank to chance", FCVAR_NOTIFY, true, 0.0);
    g_hTankChance = CreateConVar("stream_camera_tank_chance", "50", "Chance, from 0 to 100, of showing the Tank, in third person, each time the camera switches while it is alive", FCVAR_NOTIFY, true, 0.0, true, 100.0);
    g_hCaster = CreateConVar("stream_camera_caster", "1", "Registers the broadcast accounts as casters when the match mode has the caster system, and reconnects them once so that their addons load", FCVAR_NOTIFY, true, 0.0, true, 1.0);
    g_hThirdPersonPitch = CreateConVar("stream_camera_third_person_pitch", "10", "How far down the camera looks in third person, in degrees: 0 looks straight ahead", FCVAR_NOTIFY, true, -89.0, true, 89.0);
    g_hHideReadyPanel = CreateConVar("stream_camera_hide_ready_panel", "1", "Hides the panel of the ready-up from the broadcast accounts, which covers the left of the picture", FCVAR_NOTIFY, true, 0.0, true, 1.0);

    g_hDirector = CreateConVar("stream_camera_director", "1", "Takes the camera to the action: an attack of the infected, a survivor who is caught, down or fighting; 0 only takes turns between the players", FCVAR_NOTIFY, true, 0.0, true, 1.0);
    g_hActionSeconds = CreateConVar("stream_camera_action_seconds", "4", "Shortest time the camera stays on one player before the action somewhere else takes it, in seconds", FCVAR_NOTIFY, true, 1.0);

    g_hMoments = new StringMap();

    AddMoment("ability_use", "userid", "", 40.0, 0.0);
    AddMoment("lunge_pounce", "userid", "victim", 60.0, 80.0);
    AddMoment("tongue_grab", "userid", "victim", 60.0, 80.0);
    AddMoment("jockey_ride", "userid", "victim", 60.0, 80.0);
    AddMoment("charger_carry_start", "userid", "victim", 60.0, 80.0);
    AddMoment("charger_pummel_start", "userid", "victim", 20.0, 30.0);
    AddMoment("player_now_it", "attacker", "userid", 40.0, 40.0);
    AddMoment("player_incapacitated", "attacker", "userid", 40.0, 60.0);
    AddMoment("player_ledge_grab", "", "userid", 0.0, 30.0);
    AddMoment("player_death", "attacker", "userid", 20.0, 0.0);
    AddMoment("revive_begin", "userid", "subject", 30.0, 20.0);
    AddMoment("revive_success", "userid", "subject", 20.0, 20.0);
    AddMoment("witch_harasser_set", "userid", "", 70.0, 0.0);
    AddMoment("witch_killed", "userid", "", 40.0, 0.0);
    AddMoment("infected_death", "attacker", "", 5.0, 0.0);
    AddMoment("weapon_fire", "userid", "", 0.3, 0.0);

    HookEvent("player_hurt", PlayerHurt_Event);
    HookEvent("player_activate", PlayerActivate_Event);
    HookEvent("round_start", RoundStart_Event);

    CreateTimer(DIRECTOR_INTERVAL, Director_Timer, _, TIMER_REPEAT);
}

void AddMoment(const char[] name, const char[] actor, const char[] subject, float actorInterest, float subjectInterest)
{
    Moment moment;

    strcopy(moment.actor, sizeof(moment.actor), actor);
    strcopy(moment.subject, sizeof(moment.subject), subject);
    moment.actorInterest = actorInterest;
    moment.subjectInterest = subjectInterest;

    g_hMoments.SetArray(name, moment, sizeof(moment));

    HookEvent(name, Moment_Event);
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

public void OnClientDisconnect(int client)
{
    g_fInterest[client] = 0.0;
    g_bWasGhost[client] = false;
    g_fActiveSince[client] = 0.0;
}

void PlayerActivate_Event(Event event, const char[] name, bool dontBroadcast)
{
    int client = GetClientOfUserId(event.GetInt("userid"));

    if (client > 0)
        g_fActiveSince[client] = GetEngineTime();
}

void Moment_Event(Event event, const char[] name, bool dontBroadcast)
{
    Moment moment;
    g_hMoments.GetArray(name, moment, sizeof(moment));

    int actor = moment.actor[0] == '\0' ? 0 : GetClientOfUserId(event.GetInt(moment.actor));
    int subject = moment.subject[0] == '\0' ? 0 : GetClientOfUserId(event.GetInt(moment.subject));

    // The death of a common infected or of a witch comes in the event of the players, with nobody as the one who died.
    if (moment.subject[0] != '\0' && subject == 0)
        return;

    AddInterest(actor, moment.actorInterest);
    AddInterest(subject, moment.subjectInterest);
}

void PlayerHurt_Event(Event event, const char[] name, bool dontBroadcast)
{
    int victim = GetClientOfUserId(event.GetInt("userid"));
    int attacker = GetClientOfUserId(event.GetInt("attacker"));

    if (!IsOnATeam(victim) || !IsOnATeam(attacker) || GetClientTeam(victim) == GetClientTeam(attacker))
        return;

    float damage = float(event.GetInt("dmg_health"));
    if (damage > DAMAGE_LIMIT)
        damage = DAMAGE_LIMIT;

    // The survivors hit far more often, and for far more, than the infected: a point of their damage is worth less.
    float interest = damage * (GetClientTeam(attacker) == TEAM_SURVIVOR ? SHOT_INTEREST_PER_DAMAGE : HIT_INTEREST_PER_DAMAGE);

    AddInterest(attacker, interest);
    AddInterest(victim, interest);
}

void RoundStart_Event(Event event, const char[] name, bool dontBroadcast)
{
    for (int client = 1; client <= MaxClients; client++)
        g_fInterest[client] = 0.0;
}

void AddInterest(int client, float interest)
{
    if (client <= 0)
        return;

    g_fInterest[client] += interest;

    if (g_fInterest[client] > INTEREST_LIMIT)
        g_fInterest[client] = INTEREST_LIMIT;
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

    // The angle kept stays within half a turn: without this it would add up every turn the player makes.
    if (g_fCameraYaw[client] > HALF_TURN)
        g_fCameraYaw[client] -= FULL_TURN;
    else if (g_fCameraYaw[client] < -HALF_TURN)
        g_fCameraYaw[client] += FULL_TURN;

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

    for (int player = 1; player <= MaxClients; player++)
    {
        g_fInterest[player] *= INTEREST_KEPT_PER_SECOND;

        bool ghost = IsClientInGame(player) && GetClientTeam(player) == TEAM_INFECTED && GetEntProp(player, Prop_Send, GHOST_PROPERTY) == 1;

        // An infected player who has just taken a body is about to attack.
        if (g_bWasGhost[player] && !ghost && IsWatchable(player) && GetClientTeam(player) == TEAM_INFECTED)
            AddInterest(player, SPAWN_INTEREST);

        g_bWasGhost[player] = ghost;
    }

    for (int client = 1; client <= MaxClients; client++)
    {
        if (!IsClientInGame(client) || !IsBroadcastAccount(client))
            continue;

        // For the server a player is in the game while its game still loads the map. One sent back in at that moment stayed on the loading screen, or came back to a black picture: the account is made a caster only some seconds after its game says it is in.
        bool isIn = g_fActiveSince[client] > 0.0 && now - g_fActiveSince[client] >= CASTER_DELAY;

        if (g_hCaster.BoolValue && g_bCasterSystemIsAvailable && isIn && !IsClientCaster(client))
            ServerCommand("sm_caster #%d", GetClientUserId(client));

        ShowVGUIPanel(client, WELCOME_PANEL, _, false);

        // An older ready-up plugin has the same name and no way to hide its panel.
        if (g_hHideReadyPanel.BoolValue && g_bReadyUpIsAvailable && GetFeatureStatus(FeatureType_Native, "ToggleReadyPanel") == FeatureStatus_Available && IsInReady())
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

    bool onAPlayer = IsWatchable(current) && IsDirectedMode(client);
    bool onTheAction = onAPlayer && g_hDirector.BoolValue && Interest(current) >= ACTION_INTEREST;
    bool canLeave = onAPlayer && now - g_fShotStart[client] >= g_hActionSeconds.FloatValue;

    // The shot ends with its time, or sooner when it went to an action that is over.
    bool isOver = !onAPlayer || now >= g_fNextSwitch[client] || (g_bIsOnTheAction[client] && !onTheAction && canLeave);
    int action = g_hDirector.BoolValue ? MostInteresting(current) : 0;

    if (action > 0 && (isOver || (canLeave && Interest(action) >= Interest(current) * ACTION_LEAD)))
    {
        Show(client, action, ActionMode(action), true, now);

        return;
    }

    // The player on screen was caught or went down: third person shows who has them.
    if (onAPlayer && g_hDirector.BoolValue && GetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY) == OBSERVER_FIRST_PERSON && ActionMode(current) == OBSERVER_THIRD_PERSON)
        Watch(client, current, OBSERVER_THIRD_PERSON);

    // While the action is on the player on screen and nowhere else, the camera stays past the time of the shot.
    if (onTheAction || !isOver)
        return;

    int target = tank > 0 && tank != current && HasChance(g_hTankChance) ? tank : RandomTarget(current);
    if (target <= 0)
        return;

    Show(client, target, GetClientTeam(target) == TEAM_INFECTED ? OBSERVER_THIRD_PERSON : RandomMode(), false, now);
}

void Show(int client, int target, int mode, bool action, float now)
{
    Watch(client, target, mode);

    g_bIsOnTheAction[client] = action;
    g_fShotStart[client] = now;
    g_fNextSwitch[client] = now + GetRandomFloat(g_hMinSeconds.FloatValue, g_hMaxSeconds.FloatValue);
}

void Watch(int client, int target, int mode)
{
    SetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY, mode);
    SetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY, target);

    g_bCameraIsBehind[client] = false;
}

int MostInteresting(int except)
{
    int most = 0;
    float highest = ACTION_INTEREST;

    for (int client = 1; client <= MaxClients; client++)
    {
        if (client == except || !IsWatchable(client) || IsHolding(except, client) || IsHolding(client, except))
            continue;

        float interest = Interest(client);
        if (interest < highest)
            continue;

        most = client;
        highest = interest;
    }

    return most;
}

float Interest(int client)
{
    float interest = g_fInterest[client];

    if (IsHeld(client) || IsHoldingASurvivor(client))
        interest += HELD_INTEREST;
    else if (GetClientTeam(client) == TEAM_SURVIVOR && GetEntProp(client, Prop_Send, INCAPACITATED_PROPERTY) == 1)
        interest += DOWN_INTEREST;
    else if (GetClientTeam(client) == TEAM_INFECTED && GetEntProp(client, Prop_Send, ZOMBIE_CLASS_PROPERTY) == ZOMBIE_CLASS_TANK)
        interest += TANK_INTEREST;

    return IsFakeClient(client) ? interest * BOT_INTEREST : interest;
}

bool IsHeld(int client)
{
    if (GetClientTeam(client) != TEAM_SURVIVOR)
        return false;

    for (int holder = 0; holder < sizeof(g_sHolders); holder++)
    {
        if (GetEntPropEnt(client, Prop_Send, g_sHolders[holder]) > 0)
            return true;
    }

    return false;
}

int ActionMode(int target)
{
    if (GetClientTeam(target) == TEAM_INFECTED || IsHeld(target))
        return OBSERVER_THIRD_PERSON;

    return GetEntProp(target, Prop_Send, INCAPACITATED_PROPERTY) == 1 ? OBSERVER_THIRD_PERSON : OBSERVER_FIRST_PERSON;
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

// The one who holds and the one held are the same scene, seen from behind either of them: a cut between them would show it twice, and it lasts for both while the hold lasts.
bool IsHolding(int holder, int held)
{
    if (holder <= 0 || !IsOnATeam(held) || GetClientTeam(held) != TEAM_SURVIVOR)
        return false;

    for (int property = 0; property < sizeof(g_sHolders); property++)
    {
        if (GetEntPropEnt(held, Prop_Send, g_sHolders[property]) == holder)
            return true;
    }

    return false;
}

bool IsHoldingASurvivor(int client)
{
    for (int survivor = 1; survivor <= MaxClients; survivor++)
    {
        if (IsHolding(client, survivor))
            return true;
    }

    return false;
}
