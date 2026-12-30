#if defined _l4d2_match_natives_included
	#endinput
#endif
#define _l4d2_match_natives_included

// What the plugins of this repository ask to the plugins of the match modes, declared here so that their whole include files are not kept twice. All of them are optional: a match mode may not have the plugin that answers.

// left4dhooks
native int L4D_GetCurrentChapter();
native int L4D_GetMaxChapters();
native int L4D_GetHighestFlowSurvivor();
native float L4D_GetPlayerSpawnTime(int player);
native int L4D_GetVersusMaxCompletionScore();
native float L4D2_GetFurthestSurvivorFlow();
native float L4D2Direct_GetFlowDistance(int client);
native float L4D2Direct_GetMapMaxFlowDistance();
native int L4D2Direct_GetVSCampaignScore(int teamNumber);
native int L4D2Direct_GetTankPassedCount();
native bool L4D2Direct_GetVSTankToSpawnThisRound(int roundNumber);
native bool L4D2Direct_GetVSWitchToSpawnThisRound(int roundNumber);

// l4d_boss_percent
native int GetStoredTankPercent();
native int GetStoredWitchPercent();
native bool IsDarkCarniRemix();

// l4d2_hybrid_scoremod
native int SMPlus_GetHealthBonus();
native int SMPlus_GetDamageBonus();
native int SMPlus_GetPillsBonus();
native int SMPlus_GetMaxHealthBonus();
native int SMPlus_GetMaxDamageBonus();
native int SMPlus_GetMaxPillsBonus();

// l4d_tank_control_eq
native int GetTankSelection();

// witch_and_tankifier
native bool IsStaticTankMap(const char[] map = "");

// pause
native bool IsInPause();

stock void MarkMatchNativesAsOptional()
{
	MarkNativeAsOptional("L4D_GetCurrentChapter");
	MarkNativeAsOptional("L4D_GetMaxChapters");
	MarkNativeAsOptional("L4D_GetHighestFlowSurvivor");
	MarkNativeAsOptional("L4D_GetPlayerSpawnTime");
	MarkNativeAsOptional("L4D_GetVersusMaxCompletionScore");
	MarkNativeAsOptional("L4D2_GetFurthestSurvivorFlow");
	MarkNativeAsOptional("L4D2Direct_GetFlowDistance");
	MarkNativeAsOptional("L4D2Direct_GetMapMaxFlowDistance");
	MarkNativeAsOptional("L4D2Direct_GetVSCampaignScore");
	MarkNativeAsOptional("L4D2Direct_GetTankPassedCount");
	MarkNativeAsOptional("L4D2Direct_GetVSTankToSpawnThisRound");
	MarkNativeAsOptional("L4D2Direct_GetVSWitchToSpawnThisRound");
	MarkNativeAsOptional("GetStoredTankPercent");
	MarkNativeAsOptional("GetStoredWitchPercent");
	MarkNativeAsOptional("IsDarkCarniRemix");
	MarkNativeAsOptional("SMPlus_GetHealthBonus");
	MarkNativeAsOptional("SMPlus_GetDamageBonus");
	MarkNativeAsOptional("SMPlus_GetPillsBonus");
	MarkNativeAsOptional("SMPlus_GetMaxHealthBonus");
	MarkNativeAsOptional("SMPlus_GetMaxDamageBonus");
	MarkNativeAsOptional("SMPlus_GetMaxPillsBonus");
	MarkNativeAsOptional("GetTankSelection");
	MarkNativeAsOptional("IsStaticTankMap");
	MarkNativeAsOptional("IsInPause");
}

stock bool HasNative(const char[] name)
{
	return GetFeatureStatus(FeatureType_Native, name) == FeatureStatus_Available;
}
