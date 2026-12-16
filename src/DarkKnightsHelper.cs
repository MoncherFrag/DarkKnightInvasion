using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Siege;

namespace DarkKnightsInvasion
{
    internal static class DarkKnightsHelper
    {
        public static bool IsDarkKnightsParty(MobileParty party)
        {
            return party != null
                && party.IsLordParty
                && party.ActualClan != null
                && party.ActualClan.StringId == InvasionStarter.ClanStringId;
        }

        public static bool IsDarkKnightsSiegeCamp(BesiegerCamp camp)
        {
            return camp != null && IsDarkKnightsParty(camp.LeaderParty);
        }
    }
}
