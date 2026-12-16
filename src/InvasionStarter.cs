using System;
using System.Collections.Generic;
using System.Linq;
using DarkKnightsInvasion.Settings;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace DarkKnightsInvasion
{
    public static class InvasionStarter
    {
        public const string ClanStringId = "dki_dark_knights";
        public const string KingdomStringId = "dki_dark_knights_kingdom";

        public enum TriggerSource
        {
            Automatic,
            Quest,
            Debug
        }

        private const string PlaceholderCultureId = "empire";
        private const string EliteTroopId = "imperial_elite_cataphract";
        private const string InfantryTroopId = "imperial_legionary";

        private const uint ClanColorPrimary = 0xFF1A1A1A;
        private const uint ClanColorSecondary = 0xFF8B0000;

        private const float WaveSpreadRadius = 1.5f;

        private const float MenPerFoodPerDay = 20f;

        public static Clan FindClan()
        {
            return Clan.All.FirstOrDefault(c => c.StringId == ClanStringId);
        }

        public static string Start(TriggerSource source)
        {
            string result;
            try
            {
                result = StartInternal(source);
            }
            catch (Exception e)
            {
                result = "Error while starting the invasion: " + e.Message;
            }

            DarkKnightsLog.Info(result, force: source == TriggerSource.Debug || result.StartsWith("Error"));
            return result;
        }

        private static string StartInternal(TriggerSource source)
        {
            DarkKnightsSettings s = DarkKnightsSettings.Current;

            Clan existing = FindClan();
            if (existing != null)
            {
                return "The Dark Knights already exist: clan '" + existing.Name + "', leader '" + existing.Leader?.Name + "'.";
            }

            if (!TryPickTarget(s, out Kingdom victim, out Settlement target, out string error))
            {
                return "Error: " + error;
            }

            CultureObject culture = MBObjectManager.Instance.GetObject<CultureObject>(PlaceholderCultureId);
            if (culture == null || culture.LordTemplates.Count == 0)
            {
                return "Error: culture '" + PlaceholderCultureId + "' or its lord templates were not found.";
            }

            Hero leader = CreateLeader(culture, s);

            Clan clan = Clan.CreateClan(ClanStringId);
            TextObject clanName = new TextObject("{=dki_clan_name}Dark Knights");
            clan.ChangeClanName(clanName, clanName);
            clan.Culture = culture;

            int iconId = culture.PossibleClanBannerIconsIDs.FirstOrDefault();
            clan.Banner = Banner.CreateOneColoredBannerWithOneIcon(ClanColorPrimary, ClanColorSecondary, iconId);
            clan.Color = ClanColorPrimary;
            clan.Color2 = ClanColorSecondary;
            clan.IsNoble = true;

            float renownForTier = Campaign.Current.Models.ClanTierModel.GetRequiredRenownForTier(s.StartingClanTier);
            clan.AddRenown(renownForTier - clan.Renown, false);

            clan.SetInitialHomeSettlement(target);

            clan.SetLeader(leader);
            CampaignEventDispatcher.Instance.OnClanCreated(clan, false);

            TextObject kingdomName = new TextObject("{=dki_kingdom_name}Dark Knights");
            Kingdom kingdom = Campaign.Current.KingdomManager.CreateKingdom(
                kingdomName, kingdomName, culture, clan, stringId: KingdomStringId);

            DeclareWarAction.ApplyByDefault(kingdom, victim);

            CampaignVec2 seaPoint = s.ArriveBySea ? FindSeaArrivalPoint(target, s.OffshoreDistance) : CampaignVec2.Invalid;

            MobileParty leaderParty = SpawnWarband(leader, target, seaPoint, s.TroopsPerLord, s.ShipsPerLord);
            List<MobileParty> followers = new List<MobileParty>();
            for (int i = 1; i < s.LordCount; i++)
            {
                Hero lieutenant = CreateLieutenant(culture, clan);
                followers.Add(SpawnWarband(lieutenant, target, seaPoint, s.TroopsPerLord, s.ShipsPerLord));
            }

            if (followers.Count > 0)
            {
                kingdom.CreateArmy(leader, target, Army.ArmyTypes.Besieger, new MBReadOnlyList<MobileParty>(followers));
            }

            DarkKnightsCampaignBehavior.Instance?.OnInvasionStarted(target, victim);
            Announce(leader, target, victim, leaderParty.IsCurrentlyAtSea, source, s);

            int ships = leaderParty.Ships.Count * s.LordCount;
            return "Invasion started (" + source + "). Kingdom '" + kingdom.Name + "' ruled by " + leader.Name
                + ", at war with " + victim.Name + ". Target: " + target.Name + ". "
                + s.LordCount + " parties of " + s.TroopsPerLord + " men"
                + (leaderParty.IsCurrentlyAtSea ? ", " + ships + " ships, arriving by sea." : ", arriving by land.")
                + (leaderParty.Army != null ? " Army formed with " + leaderParty.Army.Parties.Count + " parties." : "");
        }

        public static string SpawnReinforcements(Settlement fallbackTarget)
        {
            DarkKnightsSettings s = DarkKnightsSettings.Current;
            Clan clan = FindClan();
            if (clan == null || clan.IsEliminated || clan.Kingdom == null)
            {
                return "No reinforcements: the Dark Knights are gone.";
            }

            Settlement landing = clan.Kingdom.Settlements.FirstOrDefault(x => x.IsFortification && x.HasPort) ?? fallbackTarget;
            if (landing == null)
            {
                return "No reinforcements: no landing place found.";
            }

            CampaignVec2 seaPoint = s.ArriveBySea ? FindSeaArrivalPoint(landing, s.OffshoreDistance) : CampaignVec2.Invalid;

            Army army = DarkKnightsCampaignBehavior.Instance != null && !DarkKnightsCampaignBehavior.Instance.FirstFiefTaken
                ? clan.Leader?.PartyBelongedTo?.Army
                : null;

            int spawned = 0;
            for (int i = 0; i < s.ReinforcementPartyCount; i++)
            {
                Hero lord = CreateLieutenant(clan.Culture, clan);
                MobileParty party = SpawnWarband(lord, landing, seaPoint, s.ReinforcementTroopsPerParty, s.ShipsPerReinforcementParty);
                if (army != null && army.LeaderParty != null && army.LeaderParty.IsActive)
                {
                    party.Army = army;
                }
                spawned++;
            }

            if (DarkKnightsSettings.Current.ShowInvasionPopup)
            {
                TextObject text = new TextObject("{=dki_reinf_arrived}{COUNT} more Dark Knights war bands have come ashore near {SETTLEMENT}.");
                text.SetTextVariable("COUNT", spawned);
                text.SetTextVariable("SETTLEMENT", landing.Name);
                InformationManager.DisplayMessage(new InformationMessage(text.ToString(), Colors.Red));
            }

            return "Reinforcements: " + spawned + " parties of " + s.ReinforcementTroopsPerParty + " men near " + landing.Name + ".";
        }

        private static bool TryPickTarget(DarkKnightsSettings s, out Kingdom victim, out Settlement target, out string error)
        {
            target = Settlement.Find(s.TargetSettlementId);
            victim = Kingdom.All.FirstOrDefault(k => k.StringId == s.VictimKingdomId && !k.IsEliminated);
            error = null;

            if (victim != null)
            {
                if (target == null || target.MapFaction != victim)
                {
                    Vec2 reference = target != null ? target.GatePosition.ToVec2() : Vec2.Zero;
                    Kingdom v = victim;
                    target = NearestTown(reference, x => x.MapFaction == v && x.HasPort)
                        ?? NearestTown(reference, x => x.MapFaction == v);
                }
                if (target != null)
                {
                    return true;
                }
            }

            if (target != null && target.MapFaction is Kingdom owner && !owner.IsEliminated)
            {
                victim = owner;
                return true;
            }

            error = "kingdom '" + s.VictimKingdomId + "' and town '" + s.TargetSettlementId + "' are both unusable.";
            return false;
        }

        private static Settlement NearestTown(Vec2 reference, Func<Settlement, bool> filter)
        {
            Settlement best = null;
            float bestDistance = float.MaxValue;
            foreach (Town town in Town.AllTowns)
            {
                Settlement settlement = town.Settlement;
                if (!filter(settlement))
                {
                    continue;
                }
                float d = settlement.GatePosition.ToVec2().DistanceSquared(reference);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = settlement;
                }
            }
            return best;
        }

        private static CampaignVec2 FindSeaArrivalPoint(Settlement settlement, float offshore)
        {
            Settlement port = settlement.HasPort ? settlement : NearestPort(settlement.GatePosition.ToVec2());
            if (port == null || !port.PortPosition.IsValid())
            {
                return CampaignVec2.Invalid;
            }

            CampaignVec2 point = NavigationHelper.FindPointAroundPosition(
                port.PortPosition, MobileParty.NavigationType.Naval, offshore, offshore * 0.5f);
            return NavigationHelper.IsPositionValidForNavigationType(point, MobileParty.NavigationType.Naval)
                ? point
                : port.PortPosition;
        }

        private static Settlement NearestPort(Vec2 reference)
        {
            Settlement best = null;
            float bestDistance = float.MaxValue;
            foreach (Settlement settlement in Settlement.All)
            {
                if (!settlement.HasPort)
                {
                    continue;
                }
                float d = settlement.PortPosition.ToVec2().DistanceSquared(reference);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = settlement;
                }
            }
            return best;
        }

        private static Hero CreateLeader(CultureObject culture, DarkKnightsSettings s)
        {
            CharacterObject template = PickLordTemplate(culture, s.LeaderIsFemale);
            Hero leader = HeroCreator.CreateSpecialHero(template, null, null, null, s.LeaderAge);
            if (leader.IsFemale != s.LeaderIsFemale)
            {
                leader.IsFemale = s.LeaderIsFemale;
            }

            string name = string.IsNullOrWhiteSpace(s.LeaderName) ? "Celene" : s.LeaderName.Trim();
            TextObject nameText = new TextObject("{=!}" + name);
            leader.SetName(nameText, nameText);

            SkillObject[] mainSkills =
            {
                DefaultSkills.Tactics, DefaultSkills.Leadership, DefaultSkills.Riding,
                DefaultSkills.OneHanded, DefaultSkills.TwoHanded, DefaultSkills.Steward, DefaultSkills.Engineering
            };
            foreach (SkillObject skill in Skills.All)
            {
                int level = s.LeaderOtherSkillLevel;
                if (skill == DefaultSkills.Medicine)
                {
                    level = s.LeaderMedicineLevel;
                }
                else if (mainSkills.Contains(skill))
                {
                    level = s.LeaderMainSkillLevel;
                }
                if (leader.GetSkillValue(skill) < level)
                {
                    leader.HeroDeveloper.SetInitialSkillLevel(skill, level);
                }
            }

            leader.SetTraitLevel(DefaultTraits.Honor, s.LeaderHonor);
            leader.SetTraitLevel(DefaultTraits.Mercy, s.LeaderMercy);

            if (s.LeaderBlackHair)
            {
                TryMakeHairBlack(leader);
            }

            return leader;
        }

        private static Hero CreateLieutenant(CultureObject culture, Clan clan)
        {
            CharacterObject template = culture.LordTemplates[MBRandom.RandomInt(culture.LordTemplates.Count)];
            Hero lieutenant = HeroCreator.CreateSpecialHero(template, null, null, null, MBRandom.RandomInt(25, 45));
            lieutenant.Clan = clan;
            return lieutenant;
        }

        private static CharacterObject PickLordTemplate(CultureObject culture, bool female)
        {
            List<CharacterObject> sameCulture = culture.LordTemplates.Where(t => t.IsFemale == female).ToList();
            if (sameCulture.Count > 0)
            {
                return sameCulture[MBRandom.RandomInt(sameCulture.Count)];
            }

            List<CharacterObject> any = CharacterObject.All
                .Where(c => c.IsTemplate && c.Occupation == Occupation.Lord && c.IsFemale == female)
                .ToList();
            if (any.Count > 0)
            {
                return any[MBRandom.RandomInt(any.Count)];
            }

            return culture.LordTemplates[MBRandom.RandomInt(culture.LordTemplates.Count)];
        }

        private static void TryMakeHairBlack(Hero hero)
        {
            try
            {
                BodyProperties body = hero.BodyProperties;
                FaceGenerationParams face = FaceGenerationParams.Create();
                MBBodyProperties.GetParamsFromKey(ref face, body, false, false);

                List<uint> colors = MBBodyProperties.GetHairColorGradientPoints(face.CurrentRace, face.CurrentGender, (int)face.CurrentAge);
                if (colors == null || colors.Count == 0)
                {
                    return;
                }

                int darkest = 0;
                int darkestBrightness = int.MaxValue;
                for (int i = 0; i < colors.Count; i++)
                {
                    uint c = colors[i];

                    int brightness = (int)(c & 0xFF) + (int)((c >> 8) & 0xFF) + (int)((c >> 16) & 0xFF) + (int)((c >> 24) & 0xFF);
                    if (brightness < darkestBrightness)
                    {
                        darkestBrightness = brightness;
                        darkest = i;
                    }
                }

                face.CurrentHairColorOffset = colors.Count > 1 ? darkest / (float)(colors.Count - 1) : 0f;
                MBBodyProperties.ProduceNumericKeyWithParams(face, false, false, ref body);
                hero.StaticBodyProperties = body.StaticProperties;
            }
            catch (Exception e)
            {
                DarkKnightsLog.Info("Could not set the leader's hair color: " + e.Message);
            }
        }

        private static MobileParty SpawnWarband(Hero lord, Settlement landNear, CampaignVec2 seaPoint, int troops, int ships)
        {
            DarkKnightsSettings s = DarkKnightsSettings.Current;

            lord.ChangeState(Hero.CharacterStates.Active);
            lord.ChangeHeroGold(s.StartingGoldPerLord);

            MobileParty party = MobilePartyHelper.SpawnLordParty(lord, landNear.GatePosition, WaveSpreadRadius);

            int missing = troops - party.MemberRoster.TotalManCount;
            if (missing > 0)
            {
                int elite = (int)(missing * s.EliteFraction);
                AddTroops(party, EliteTroopId, elite);
                AddTroops(party, InfantryTroopId, missing - elite);
            }

            int food = (int)Math.Ceiling(troops / MenPerFoodPerDay * s.FoodDays);
            party.ItemRoster.AddToCounts(DefaultItems.Grain, food);

            if (seaPoint.IsValid() && AddShips(party, s.ShipHullId, ships) > 0)
            {
                CampaignVec2 spot = NavigationHelper.FindPointAroundPosition(seaPoint, MobileParty.NavigationType.Naval, WaveSpreadRadius);
                party.SetSailAtPosition(spot);
                party.SetNavalVisualAsDirty();
            }

            return party;
        }

        private static int AddShips(MobileParty party, string hullId, int count)
        {
            if (count <= 0 || string.IsNullOrWhiteSpace(hullId))
            {
                return 0;
            }

            ShipHull hull = MBObjectManager.Instance.GetObject<ShipHull>(hullId.Trim());
            if (hull == null)
            {
                DarkKnightsLog.Info("Ship hull '" + hullId + "' was not found (is War Sails enabled?). The army arrives by land.", force: true);
                return 0;
            }

            for (int i = 0; i < count; i++)
            {
                Ship ship = new Ship(hull);
                ChangeShipOwnerAction.ApplyByMobilePartyCreation(party.Party, ship);
            }
            return count;
        }

        private static void AddTroops(MobileParty party, string troopId, int count)
        {
            if (count <= 0)
            {
                return;
            }
            CharacterObject troop = MBObjectManager.Instance.GetObject<CharacterObject>(troopId);
            if (troop != null)
            {
                party.AddElementToMemberRoster(troop, count);
            }
        }

        private static void Announce(Hero leader, Settlement target, Kingdom victim, bool bySea, TriggerSource source, DarkKnightsSettings s)
        {
            TextObject text = bySea
                ? new TextObject("{=dki_invasion_sea}A black fleet has appeared off the coast of {SETTLEMENT}. The Dark Knights, led by {LEADER}, have come to claim {KINGDOM}'s land.")
                : new TextObject("{=dki_invasion_land}The Dark Knights, led by {LEADER}, have appeared before {SETTLEMENT} and declared war on {KINGDOM}.");
            text.SetTextVariable("SETTLEMENT", target.Name);
            text.SetTextVariable("LEADER", leader.Name);
            text.SetTextVariable("KINGDOM", victim.Name);

            if (s.ShowInvasionPopup && source != TriggerSource.Debug)
            {
                InformationManager.ShowInquiry(new InquiryData(
                    new TextObject("{=dki_invasion_title}The Dark Knights Invade").ToString(),
                    text.ToString(), true, false,
                    new TextObject("{=yS7PvrTD}OK").ToString(), "", null, null), true);
            }
            else
            {
                InformationManager.DisplayMessage(new InformationMessage(text.ToString(), Colors.Red));
            }
        }
    }
}
