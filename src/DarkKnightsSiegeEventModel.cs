using System.Collections.Generic;
using DarkKnightsInvasion.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Core;

namespace DarkKnightsInvasion
{
    /// <summary>
    /// Gives the Dark Knights a head start at a siege while they fight for their first foothold:
    ///  1) their camp starts with ready-made siege engines, and
    ///  2) whatever still has to be built is built faster.
    /// Both are MCM settings, and both stop once they own a fief. Sieges led by anyone else are untouched.
    ///
    /// Like the party size model, this is a "decorator": it wraps whatever SiegeEventModel was registered
    /// before it (BaseModel: vanilla, War Sails, or another mod's) and forwards every call, instead of
    /// inheriting DefaultSiegeEventModel and silently throwing the others away.
    /// </summary>
    public class DarkKnightsSiegeEventModel : SiegeEventModel
    {
        private static bool BonusActiveFor(BesiegerCamp camp)
        {
            DarkKnightsCampaignBehavior behavior = DarkKnightsCampaignBehavior.Instance;
            return behavior != null && behavior.InvasionPhaseActive && DarkKnightsHelper.IsDarkKnightsSiegeCamp(camp);
        }

        public override IEnumerable<SiegeEngineType> GetPrebuiltSiegeEnginesOfSiegeCamp(BesiegerCamp camp)
        {
            IEnumerable<SiegeEngineType> baseEngines = BaseModel.GetPrebuiltSiegeEnginesOfSiegeCamp(camp);
            if (!DarkKnightsSettings.Current.PrebuiltSiegeEngines || !BonusActiveFor(camp))
            {
                return baseEngines;
            }

            // Start from the wrapped model's list (it may already hold e.g. a Ballista from a perk), then add
            // one of each category the siege AI looks at before it dares to assault.
            List<SiegeEngineType> engines = new List<SiegeEngineType>(baseEngines);
            AddOnce(engines, DefaultSiegeEngineTypes.Ram);
            AddOnce(engines, DefaultSiegeEngineTypes.SiegeTower);
            AddOnce(engines, DefaultSiegeEngineTypes.Trebuchet);
            AddOnce(engines, DefaultSiegeEngineTypes.Onager);
            AddOnce(engines, DefaultSiegeEngineTypes.Ballista);
            return engines;
        }

        public override float GetConstructionProgressPerHour(SiegeEngineType type, SiegeEvent siegeEvent, ISiegeEventSide side)
        {
            float progress = BaseModel.GetConstructionProgressPerHour(type, siegeEvent, side);

            if (side != null && side.BattleSide == BattleSideEnum.Attacker
                && siegeEvent != null
                && BonusActiveFor(siegeEvent.BesiegerCamp))
            {
                progress *= DarkKnightsSettings.Current.SiegeBuildSpeedMultiplier;
            }

            return progress;
        }

        private static void AddOnce(List<SiegeEngineType> list, SiegeEngineType type)
        {
            if (type != null && !list.Contains(type))
            {
                list.Add(type);
            }
        }

        // ---- Everything below is plain forwarding to the wrapped model. ----

        public override int GetSiegeEngineDestructionCasualties(SiegeEvent siegeEvent, BattleSideEnum side, SiegeEngineType destroyedSiegeEngine)
            => BaseModel.GetSiegeEngineDestructionCasualties(siegeEvent, side, destroyedSiegeEngine);

        public override float GetCasualtyChance(MobileParty siegeParty, SiegeEvent siegeEvent, BattleSideEnum side)
            => BaseModel.GetCasualtyChance(siegeParty, siegeEvent, side);

        public override int GetColleteralDamageCasualties(SiegeEngineType attackerSiegeEngine, MobileParty attackerParty)
            => BaseModel.GetColleteralDamageCasualties(attackerSiegeEngine, attackerParty);

        public override float GetSiegeEngineHitChance(SiegeEngineType siegeEngineType, BattleSideEnum battleSide, SiegeBombardTargets target, Town town)
            => BaseModel.GetSiegeEngineHitChance(siegeEngineType, battleSide, target, town);

        public override string GetSiegeEngineMapPrefabName(SiegeEngineType siegeEngineType, int wallLevel, BattleSideEnum side)
            => BaseModel.GetSiegeEngineMapPrefabName(siegeEngineType, wallLevel, side);

        public override string GetSiegeEngineMapProjectilePrefabName(SiegeEngineType siegeEngineType)
            => BaseModel.GetSiegeEngineMapProjectilePrefabName(siegeEngineType);

        public override string GetSiegeEngineMapReloadAnimationName(SiegeEngineType siegeEngineType, BattleSideEnum side)
            => BaseModel.GetSiegeEngineMapReloadAnimationName(siegeEngineType, side);

        public override string GetSiegeEngineMapFireAnimationName(SiegeEngineType siegeEngineType, BattleSideEnum side)
            => BaseModel.GetSiegeEngineMapFireAnimationName(siegeEngineType, side);

        public override sbyte GetSiegeEngineMapProjectileBoneIndex(SiegeEngineType siegeEngineType, BattleSideEnum side)
            => BaseModel.GetSiegeEngineMapProjectileBoneIndex(siegeEngineType, side);

        public override float GetSiegeStrategyScore(SiegeEvent siege, BattleSideEnum side, SiegeStrategy strategy)
            => BaseModel.GetSiegeStrategyScore(siege, side, strategy);

        public override MobileParty GetEffectiveSiegePartyForSide(SiegeEvent siegeEvent, BattleSideEnum side)
            => BaseModel.GetEffectiveSiegePartyForSide(siegeEvent, side);

        public override float GetAvailableManDayPower(ISiegeEventSide side)
            => BaseModel.GetAvailableManDayPower(side);

        public override IEnumerable<SiegeEngineType> GetAvailableAttackerRangedSiegeEngines(PartyBase party)
            => BaseModel.GetAvailableAttackerRangedSiegeEngines(party);

        public override IEnumerable<SiegeEngineType> GetAvailableDefenderSiegeEngines(PartyBase party)
            => BaseModel.GetAvailableDefenderSiegeEngines(party);

        public override IEnumerable<SiegeEngineType> GetAvailableAttackerRamSiegeEngines(PartyBase party)
            => BaseModel.GetAvailableAttackerRamSiegeEngines(party);

        public override IEnumerable<SiegeEngineType> GetAvailableAttackerTowerSiegeEngines(PartyBase party)
            => BaseModel.GetAvailableAttackerTowerSiegeEngines(party);

        public override IEnumerable<SiegeEngineType> GetPrebuiltSiegeEnginesOfSettlement(Settlement settlement)
            => BaseModel.GetPrebuiltSiegeEnginesOfSettlement(settlement);

        public override float GetSiegeEngineHitPoints(SiegeEvent siegeEvent, SiegeEngineType siegeEngine, BattleSideEnum battleSide)
            => BaseModel.GetSiegeEngineHitPoints(siegeEvent, siegeEngine, battleSide);

        public override int GetRangedSiegeEngineReloadTime(SiegeEvent siegeEvent, BattleSideEnum side, SiegeEngineType siegeEngine)
            => BaseModel.GetRangedSiegeEngineReloadTime(siegeEvent, side, siegeEngine);

        public override float GetSiegeEngineDamage(SiegeEvent siegeEvent, BattleSideEnum battleSide, SiegeEngineType siegeEngine, SiegeBombardTargets target)
            => BaseModel.GetSiegeEngineDamage(siegeEvent, battleSide, siegeEngine, target);

        public override FlattenedTroopRoster GetPriorityTroopsForSallyOutAmbush()
            => BaseModel.GetPriorityTroopsForSallyOutAmbush();
    }
}
