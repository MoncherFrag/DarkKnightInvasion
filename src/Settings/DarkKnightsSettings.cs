using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace DarkKnightsInvasion.Settings
{
    /// <summary>
    /// Every tunable of the mod, shown in the Mod Options (MCM) menu.
    /// Global settings: they can be changed from the main menu before a campaign starts,
    /// and most of them are read live, so a change applies to a running campaign too.
    ///
    /// Read them through <see cref="Current"/>: it falls back to the defaults below if MCM
    /// has not created the instance (for example while the game is still loading).
    /// </summary>
    public class DarkKnightsSettings : AttributeGlobalSettings<DarkKnightsSettings>
    {
        public override string Id => "DarkKnightInvasion_v1";
        public override string DisplayName => "Dark Knights Invasion";
        public override string FolderName => "DarkKnightInvasion";
        public override string FormatType => "json2";

        private static readonly DarkKnightsSettings Defaults = new DarkKnightsSettings();

        /// <summary>The live MCM settings, or the built-in defaults when MCM is not ready.</summary>
        public static DarkKnightsSettings Current => Instance ?? Defaults;

        // Values for the trigger dropdown. Index 0 is the default.
        public const int TriggerAutomatic = 0;
        public const int TriggerQuest = 1;

        // ------------------------------------------------------------------ 1. Trigger

        private const string TriggerGroup = "{=dki_grp_trigger}1. Invasion trigger";

        [SettingPropertyDropdown("{=dki_trigger_mode}Trigger mode", Order = 0, RequireRestart = false,
            HintText = "{=dki_trigger_mode_hint}Automatic: the invasion starts once BOTH the day and the clan tier requirement are met. Assassination quest: only the quest can start it (the quest is not in the mod yet).")]
        [SettingPropertyGroup(TriggerGroup, GroupOrder = 0)]
        public Dropdown<string> TriggerMode { get; set; } = new Dropdown<string>(
            new[] { "Automatic (day + clan tier)", "Assassination quest" }, TriggerAutomatic);

        [SettingPropertyInteger("{=dki_min_days}Earliest day", 0, 2000, "0 days", Order = 1, RequireRestart = false,
            HintText = "{=dki_min_days_hint}Automatic mode: days that must pass after the campaign starts. Default 100.")]
        [SettingPropertyGroup(TriggerGroup)]
        public int MinimumDaysPassed { get; set; } = 100;

        [SettingPropertyInteger("{=dki_min_tier}Required player clan tier", 0, 6, "0", Order = 2, RequireRestart = false,
            HintText = "{=dki_min_tier_hint}Automatic mode: the player's clan must also have at least this tier, so a weak player is not caught unprepared. Default 4.")]
        [SettingPropertyGroup(TriggerGroup)]
        public int RequiredPlayerClanTier { get; set; } = 4;

        [SettingPropertyBool("{=dki_popup}Announce the invasion with a popup", Order = 3, RequireRestart = false,
            HintText = "{=dki_popup_hint}Shows a message box when the fleet appears. When off, only a log line is shown.")]
        [SettingPropertyGroup(TriggerGroup)]
        public bool ShowInvasionPopup { get; set; } = true;

        // ------------------------------------------------------------------ 2. Target and landing

        private const string TargetGroup = "{=dki_grp_target}2. Target and landing";

        [SettingPropertyText("{=dki_victim}First enemy kingdom (id)", Order = 0, RequireRestart = false,
            HintText = "{=dki_victim_hint}String id of the kingdom attacked first. Default: vlandia.")]
        [SettingPropertyGroup(TargetGroup, GroupOrder = 1)]
        public string VictimKingdomId { get; set; } = "vlandia";

        [SettingPropertyText("{=dki_target}First target town (id)", Order = 1, RequireRestart = false,
            HintText = "{=dki_target_hint}String id of the first town to besiege. Default: town_V5 (Galend). If it no longer belongs to the enemy kingdom, the enemy's coastal town nearest to it is used.")]
        [SettingPropertyGroup(TargetGroup)]
        public string TargetSettlementId { get; set; } = "town_V5";

        [SettingPropertyBool("{=dki_by_sea}Arrive by sea", Order = 2, RequireRestart = false,
            HintText = "{=dki_by_sea_hint}The fleet appears off the coast near the target and lands from there. Needs War Sails; without it the army appears on land next to the target.")]
        [SettingPropertyGroup(TargetGroup)]
        public bool ArriveBySea { get; set; } = true;

        [SettingPropertyFloatingInteger("{=dki_offshore}Distance off the coast", 2f, 40f, "0.0", Order = 3, RequireRestart = false,
            HintText = "{=dki_offshore_hint}How far out at sea (map units) the fleet appears, measured from the target's port.")]
        [SettingPropertyGroup(TargetGroup)]
        public float OffshoreDistance { get; set; } = 8f;

        [SettingPropertyBool("{=dki_lock_ai}Keep the army on the first target", Order = 4, RequireRestart = false,
            HintText = "{=dki_lock_ai_hint}Until they own their first town or castle, the leader's army is forced to besiege the target and cannot wander off to raid. Released on peace with the enemy kingdom.")]
        [SettingPropertyGroup(TargetGroup)]
        public bool LockArmyOnTarget { get; set; } = true;

        // ------------------------------------------------------------------ 3. Invasion force

        private const string ForceGroup = "{=dki_grp_force}3. Invasion force";

        [SettingPropertyInteger("{=dki_lords}Lords (Celene included)", 1, 20, "0", Order = 0, RequireRestart = false,
            HintText = "{=dki_lords_hint}How many lords arrive in the first wave, each leading a party. Default 7.")]
        [SettingPropertyGroup(ForceGroup, GroupOrder = 2)]
        public int LordCount { get; set; } = 7;

        [SettingPropertyInteger("{=dki_troops}Troops per lord", 50, 3000, "0", Order = 1, RequireRestart = false,
            HintText = "{=dki_troops_hint}Men in each first-wave party, the lord included. Default 1000.")]
        [SettingPropertyGroup(ForceGroup)]
        public int TroopsPerLord { get; set; } = 1000;

        [SettingPropertyFloatingInteger("{=dki_elite}Elite share", 0f, 1f, "#0%", Order = 2, RequireRestart = false,
            HintText = "{=dki_elite_hint}Share of each party that is elite troops; the rest is line infantry.")]
        [SettingPropertyGroup(ForceGroup)]
        public float EliteFraction { get; set; } = 0.3f;

        [SettingPropertyInteger("{=dki_gold}Starting gold per lord", 0, 2000000, "0", Order = 3, RequireRestart = false,
            HintText = "{=dki_gold_hint}Gold each lord brings, mostly to pay wages until they hold land.")]
        [SettingPropertyGroup(ForceGroup)]
        public int StartingGoldPerLord { get; set; } = 300000;

        [SettingPropertyInteger("{=dki_food}Food days per party", 5, 120, "0 days", Order = 4, RequireRestart = false,
            HintText = "{=dki_food_hint}Grain each party brings, counted in days of food for its own size.")]
        [SettingPropertyGroup(ForceGroup)]
        public int FoodDays { get; set; } = 40;

        [SettingPropertyInteger("{=dki_clan_tier}Dark Knights clan tier", 1, 6, "0", Order = 5, RequireRestart = false,
            HintText = "{=dki_clan_tier_hint}Starting tier of the Dark Knights clan.")]
        [SettingPropertyGroup(ForceGroup)]
        public int StartingClanTier { get; set; } = 5;

        [SettingPropertyBool("{=dki_floor}Keep the large party limit after the first fief", Order = 6, RequireRestart = false,
            HintText = "{=dki_floor_hint}Their party limit never drops below the troop numbers above. Turn off to let the vanilla limit apply once they hold land; their oversized parties will then shrink through desertion.")]
        [SettingPropertyGroup(ForceGroup)]
        public bool KeepWarHostLimitAfterFirstFief { get; set; } = true;

        // ------------------------------------------------------------------ 4. Fleet

        private const string FleetGroup = "{=dki_grp_fleet}4. Fleet (War Sails)";

        [SettingPropertyText("{=dki_hull}Ship type (hull id)", Order = 0, RequireRestart = false,
            HintText = "{=dki_hull_hint}Ship hull every party gets. Default: empire_heavy_ship (Dromon, 120 crew, 80 on deck). A ship from another mod can be used by its hull id.")]
        [SettingPropertyGroup(FleetGroup, GroupOrder = 3)]
        public string ShipHullId { get; set; } = "empire_heavy_ship";

        [SettingPropertyInteger("{=dki_ships}Ships per lord", 0, 30, "0", Order = 1, RequireRestart = false,
            HintText = "{=dki_ships_hint}Ships given to every first-wave party. Default 8.")]
        [SettingPropertyGroup(FleetGroup)]
        public int ShipsPerLord { get; set; } = 8;

        [SettingPropertyInteger("{=dki_rships}Ships per reinforcement party", 0, 30, "0", Order = 2, RequireRestart = false,
            HintText = "{=dki_rships_hint}Ships given to every reinforcement party. Default 3 (360 crew for 300 men).")]
        [SettingPropertyGroup(FleetGroup)]
        public int ShipsPerReinforcementParty { get; set; } = 3;

        // ------------------------------------------------------------------ 5. Reinforcements

        private const string ReinforcementGroup = "{=dki_grp_reinf}5. Reinforcement wave";

        [SettingPropertyBool("{=dki_reinf}Send a reinforcement wave", Order = 0, RequireRestart = false,
            HintText = "{=dki_reinf_hint}One extra wave arrives by sea some days after the invasion.")]
        [SettingPropertyGroup(ReinforcementGroup, GroupOrder = 4)]
        public bool ReinforcementsEnabled { get; set; } = true;

        [SettingPropertyInteger("{=dki_reinf_day}Days after the invasion", 1, 365, "0 days", Order = 1, RequireRestart = false,
            HintText = "{=dki_reinf_day_hint}When the wave arrives. Default 50.")]
        [SettingPropertyGroup(ReinforcementGroup)]
        public int ReinforcementDelayDays { get; set; } = 50;

        [SettingPropertyInteger("{=dki_reinf_count}Parties in the wave", 1, 20, "0", Order = 2, RequireRestart = false,
            HintText = "{=dki_reinf_count_hint}Each party is led by a new Dark Knights lord. Default 5.")]
        [SettingPropertyGroup(ReinforcementGroup)]
        public int ReinforcementPartyCount { get; set; } = 5;

        [SettingPropertyInteger("{=dki_reinf_troops}Troops per party", 50, 3000, "0", Order = 3, RequireRestart = false,
            HintText = "{=dki_reinf_troops_hint}Men in each reinforcement party, the lord included. Default 300.")]
        [SettingPropertyGroup(ReinforcementGroup)]
        public int ReinforcementTroopsPerParty { get; set; } = 300;

        // ------------------------------------------------------------------ 6. Celene

        private const string LeaderGroup = "{=dki_grp_leader}6. Leader: Celene";

        [SettingPropertyText("{=dki_leader_name}Name", Order = 0, RequireRestart = false,
            HintText = "{=dki_leader_name_hint}Name of the Dark Knights' ruler.")]
        [SettingPropertyGroup(LeaderGroup, GroupOrder = 5)]
        public string LeaderName { get; set; } = "Celene";

        [SettingPropertyInteger("{=dki_leader_age}Age", 18, 70, "0", Order = 1, RequireRestart = false)]
        [SettingPropertyGroup(LeaderGroup)]
        public int LeaderAge { get; set; } = 28;

        [SettingPropertyBool("{=dki_leader_female}Female", Order = 2, RequireRestart = false)]
        [SettingPropertyGroup(LeaderGroup)]
        public bool LeaderIsFemale { get; set; } = true;

        [SettingPropertyBool("{=dki_leader_hair}Black hair", Order = 3, RequireRestart = false,
            HintText = "{=dki_leader_hair_hint}Uses the darkest hair color the game offers.")]
        [SettingPropertyGroup(LeaderGroup)]
        public bool LeaderBlackHair { get; set; } = true;

        [SettingPropertyInteger("{=dki_leader_main}Main skills", 0, 330, "0", Order = 4, RequireRestart = false,
            HintText = "{=dki_leader_main_hint}Tactics, Leadership, Riding, One Handed, Two Handed, Steward and Engineering.")]
        [SettingPropertyGroup(LeaderGroup)]
        public int LeaderMainSkillLevel { get; set; } = 260;

        [SettingPropertyInteger("{=dki_leader_med}Medicine", 0, 330, "0", Order = 5, RequireRestart = false)]
        [SettingPropertyGroup(LeaderGroup)]
        public int LeaderMedicineLevel { get; set; } = 300;

        [SettingPropertyInteger("{=dki_leader_other}All other skills", 0, 330, "0", Order = 6, RequireRestart = false,
            HintText = "{=dki_leader_other_hint}Every remaining skill, War Sails skills included.")]
        [SettingPropertyGroup(LeaderGroup)]
        public int LeaderOtherSkillLevel { get; set; } = 210;

        [SettingPropertyInteger("{=dki_leader_honor}Honor trait", -2, 2, "0", Order = 7, RequireRestart = false,
            HintText = "{=dki_leader_honor_hint}2 = honorable.")]
        [SettingPropertyGroup(LeaderGroup)]
        public int LeaderHonor { get; set; } = 2;

        [SettingPropertyInteger("{=dki_leader_mercy}Mercy trait", -2, 2, "0", Order = 8, RequireRestart = false,
            HintText = "{=dki_leader_mercy_hint}-2 = cruel.")]
        [SettingPropertyGroup(LeaderGroup)]
        public int LeaderMercy { get; set; } = -2;

        // ------------------------------------------------------------------ 7. Invasion bonuses

        private const string BonusGroup = "{=dki_grp_bonus}7. Invasion bonuses (until the first fief)";

        [SettingPropertyBool("{=dki_prebuilt}Arrive with siege engines", Order = 0, RequireRestart = false,
            HintText = "{=dki_prebuilt_hint}Their siege camp starts with a ram, a tower, a trebuchet, an onager and a ballista.")]
        [SettingPropertyGroup(BonusGroup, GroupOrder = 6)]
        public bool PrebuiltSiegeEngines { get; set; } = true;

        [SettingPropertyFloatingInteger("{=dki_build}Siege build speed", 1f, 20f, "0.0x", Order = 1, RequireRestart = false,
            HintText = "{=dki_build_hint}How many times faster they build siege equipment. 1 = vanilla.")]
        [SettingPropertyGroup(BonusGroup)]
        public float SiegeBuildSpeedMultiplier { get; set; } = 3f;

        [SettingPropertyBool("{=dki_cohesion}Army never loses cohesion", Order = 2, RequireRestart = false,
            HintText = "{=dki_cohesion_hint}The leader's army stays together while it fights for its first foothold.")]
        [SettingPropertyGroup(BonusGroup)]
        public bool KeepArmyCohesion { get; set; } = true;

        // ------------------------------------------------------------------ 8. Testing

        private const string DebugGroup = "{=dki_grp_debug}8. Testing";

        [SettingPropertyBool("{=dki_debug}Debug messages", Order = 0, RequireRestart = false,
            HintText = "{=dki_debug_hint}Writes what the invasion is doing to the message log.")]
        [SettingPropertyGroup(DebugGroup, GroupOrder = 7)]
        public bool DebugMessages { get; set; } = false;

        [SettingPropertyButton("{=dki_start_now}Start the invasion now", Content = "{=dki_start_now_btn}Start", Order = 1, RequireRestart = false,
            HintText = "{=dki_start_now_hint}For testing: starts the invasion at once in the running campaign, ignoring the trigger rules.")]
        [SettingPropertyGroup(DebugGroup)]
        public Action StartInvasionNow { get; set; } = () =>
        {
            if (Campaign.Current == null)
            {
                InformationManager.DisplayMessage(new InformationMessage("Dark Knights: load a campaign first.", Colors.Red));
                return;
            }
            InvasionStarter.Start(InvasionStarter.TriggerSource.Debug);
        };

        /// <summary>True when the automatic (day + clan tier) trigger is selected.</summary>
        public bool IsAutomaticTrigger => TriggerMode == null || TriggerMode.SelectedIndex == TriggerAutomatic;
    }
}
