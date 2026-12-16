using System;
using System.Collections.Generic;
using DarkKnightsInvasion.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace DarkKnightsInvasion
{
    public class DarkKnightsPartySizeLimitModel : PartySizeLimitModel
    {
        private static readonly TextObject WarHostText = new TextObject("Dark Knights war host");

        public override ExplainedNumber GetPartyMemberSizeLimit(PartyBase party, bool isCurrentlyAtSea, bool includeDescriptions = false)
        {
            ExplainedNumber limit = BaseModel.GetPartyMemberSizeLimit(party, isCurrentlyAtSea, includeDescriptions);

            int floor = CurrentFloor();
            if (floor > 0 && party != null && party.IsMobile && DarkKnightsHelper.IsDarkKnightsParty(party.MobileParty)
                && limit.ResultNumber < floor)
            {
                limit.Add(floor - limit.ResultNumber, WarHostText);
            }

            return limit;
        }

        private static int CurrentFloor()
        {
            DarkKnightsCampaignBehavior behavior = DarkKnightsCampaignBehavior.Instance;
            DarkKnightsSettings s = DarkKnightsSettings.Current;
            if (behavior == null || !behavior.InvasionStarted
                || (behavior.FirstFiefTaken && !s.KeepWarHostLimitAfterFirstFief))
            {
                return 0;
            }
            return Math.Max(s.TroopsPerLord, s.ReinforcementsEnabled ? s.ReinforcementTroopsPerParty : 0);
        }

        public override int MinimumNumberOfVillagersAtVillagerParty => BaseModel.MinimumNumberOfVillagersAtVillagerParty;

        public override ExplainedNumber GetPartyPrisonerSizeLimit(PartyBase party, bool includeDescriptions = false)
            => BaseModel.GetPartyPrisonerSizeLimit(party, includeDescriptions);

        public override ExplainedNumber CalculateGarrisonPartySizeLimit(Settlement settlement, bool includeDescriptions = false)
            => BaseModel.CalculateGarrisonPartySizeLimit(settlement, includeDescriptions);

        public override int GetClanTierPartySizeEffectForHero(Hero hero)
            => BaseModel.GetClanTierPartySizeEffectForHero(hero);

        public override int GetNextClanTierPartySizeEffectChangeForHero(Hero hero)
            => BaseModel.GetNextClanTierPartySizeEffectChangeForHero(hero);

        public override int GetAssumedPartySizeForLordParty(Hero leaderHero, IFaction partyMapFaction, Clan actualClan)
            => BaseModel.GetAssumedPartySizeForLordParty(leaderHero, partyMapFaction, actualClan);

        public override int GetIdealVillagerPartySize(Village village)
            => BaseModel.GetIdealVillagerPartySize(village);

        public override TroopRoster FindAppropriateInitialRosterForMobileParty(MobileParty party, PartyTemplateObject partyTemplate)
            => BaseModel.FindAppropriateInitialRosterForMobileParty(party, partyTemplate);

        public override List<Ship> FindAppropriateInitialShipsForMobileParty(MobileParty party, PartyTemplateObject partyTemplate)
            => BaseModel.FindAppropriateInitialShipsForMobileParty(party, partyTemplate);
    }
}
