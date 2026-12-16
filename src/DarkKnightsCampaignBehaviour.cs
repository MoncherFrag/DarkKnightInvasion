using System.Linq;
using DarkKnightsInvasion.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;
using TaleWorlds.Library;

namespace DarkKnightsInvasion
{
    /// <summary>
    /// Runs the invasion over time:
    ///  - automatic trigger (day + player clan tier) when that mode is selected,
    ///  - keeps the army on the first target until the Dark Knights own a fief,
    ///  - sends the one reinforcement wave,
    ///  - after the first fief, steps back and lets them act like any vanilla kingdom,
    ///  - removes them if they are wiped out (no fiefs and no war parties left).
    /// </summary>
    public class DarkKnightsCampaignBehavior : CampaignBehaviorBase
    {
        // ---- saved state
        private bool _invasionStarted;
        private CampaignTime _invasionStartTime;
        private string _targetSettlementId;
        private string _victimKingdomId;
        private bool _reinforcementsSent;
        private bool _firstFiefTaken;

        // Not saved: set only for the moment we remove the kingdom ourselves.
        private bool _destroying;

        public static DarkKnightsCampaignBehavior Instance => Campaign.Current?.GetCampaignBehavior<DarkKnightsCampaignBehavior>();

        public bool InvasionStarted => _invasionStarted;
        public bool FirstFiefTaken => _firstFiefTaken;

        /// <summary>True while the invasion fights for its first foothold: the time the bonuses apply.</summary>
        public bool InvasionPhaseActive => _invasionStarted && !_firstFiefTaken;

        public override void RegisterEvents()
        {
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, OnDailyTick);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, OnHourlyTick);
            CampaignEvents.OnSettlementOwnerChangedEvent.AddNonSerializedListener(this, OnSettlementOwnerChanged);
            CampaignEvents.CanKingdomBeDiscontinuedEvent.AddNonSerializedListener(this, OnCanKingdomBeDiscontinued);
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("dki_invasionStarted", ref _invasionStarted);
            dataStore.SyncData("dki_invasionStartTime", ref _invasionStartTime);
            dataStore.SyncData("dki_targetSettlementId", ref _targetSettlementId);
            dataStore.SyncData("dki_victimKingdomId", ref _victimKingdomId);
            dataStore.SyncData("dki_reinforcementsSent", ref _reinforcementsSent);
            dataStore.SyncData("dki_firstFiefTaken", ref _firstFiefTaken);
        }

        /// <summary>Called by <see cref="InvasionStarter"/> once everything is on the map.</summary>
        public void OnInvasionStarted(Settlement target, Kingdom victim)
        {
            _invasionStarted = true;
            _invasionStartTime = CampaignTime.Now;
            _targetSettlementId = target.StringId;
            _victimKingdomId = victim.StringId;
            _reinforcementsSent = false;
            _firstFiefTaken = false;
        }

        // Saves from before this version only had the clan; rebuild the state from it.
        private void OnGameLoaded(CampaignGameStarter starter)
        {
            Clan clan = InvasionStarter.FindClan();
            if (!_invasionStarted && clan != null)
            {
                _invasionStarted = true;
                _invasionStartTime = CampaignTime.Now;
                _targetSettlementId = DarkKnightsSettings.Current.TargetSettlementId;
                _victimKingdomId = DarkKnightsSettings.Current.VictimKingdomId;
                _firstFiefTaken = clan.Kingdom != null && clan.Kingdom.Settlements.Any(x => x.IsFortification);
            }
        }

        // ------------------------------------------------------------------ daily

        private void OnDailyTick()
        {
            DarkKnightsSettings s = DarkKnightsSettings.Current;

            if (!_invasionStarted)
            {
                if (s.IsAutomaticTrigger && AutomaticTriggerReady(s))
                {
                    InvasionStarter.Start(InvasionStarter.TriggerSource.Automatic);
                }
                return;
            }

            Clan clan = InvasionStarter.FindClan();
            if (clan == null || clan.IsEliminated)
            {
                return;
            }

            if (!_reinforcementsSent && s.ReinforcementsEnabled
                && _invasionStartTime.ElapsedDaysUntilNow >= s.ReinforcementDelayDays)
            {
                _reinforcementsSent = true;
                DarkKnightsLog.Info(InvasionStarter.SpawnReinforcements(Settlement.Find(_targetSettlementId ?? "")));
            }

            CheckWipedOut(clan);
        }

        private static bool AutomaticTriggerReady(DarkKnightsSettings s)
        {
            float daysPassed = Campaign.Current.Models.CampaignTimeModel.CampaignStartTime.ElapsedDaysUntilNow;
            return daysPassed >= s.MinimumDaysPassed
                && Clan.PlayerClan != null
                && Clan.PlayerClan.Tier >= s.RequiredPlayerClanTier;
        }

        /// <summary>No fief and no war party left: the invasion is over and the Dark Knights disappear.</summary>
        private void CheckWipedOut(Clan clan)
        {
            Kingdom kingdom = clan.Kingdom;
            bool hasFief = kingdom != null
                ? kingdom.Settlements.Any(x => x.IsFortification)
                : clan.Settlements.Any(x => x.IsFortification);
            bool hasParty = clan.WarPartyComponents.Any(w => w.MobileParty != null && w.MobileParty.IsActive);
            if (hasFief || hasParty)
            {
                return;
            }

            _destroying = true;
            try
            {
                if (kingdom != null && !kingdom.IsEliminated)
                {
                    // Same order the game uses when it discontinues a kingdom.
                    foreach (Clan member in kingdom.Clans.ToList())
                    {
                        ChangeKingdomAction.ApplyByLeaveByKingdomDestruction(member);
                    }
                    kingdom.RulingClan = null;
                    DestroyKingdomAction.Apply(kingdom);
                }
                if (!clan.IsEliminated)
                {
                    DestroyClanAction.Apply(clan);
                }
            }
            finally
            {
                _destroying = false;
            }

            InformationManager.DisplayMessage(new InformationMessage(
                new TextObject("{=dki_destroyed}The Dark Knights have been wiped out. Their invasion is over.").ToString(), Colors.Green));
        }

        // The game asks "can this kingdom be removed?" when it has no settlements.
        // Ours stays while it still has armies in the field; CheckWipedOut decides when it is really over.
        private void OnCanKingdomBeDiscontinued(Kingdom kingdom, ref bool result)
        {
            if (!_destroying && kingdom.RulingClan != null && kingdom.RulingClan.StringId == InvasionStarter.ClanStringId)
            {
                result = false;
            }
        }

        // ------------------------------------------------------------------ first fief

        private void OnSettlementOwnerChanged(Settlement settlement, bool openToClaim, Hero newOwner, Hero oldOwner,
            Hero capturerHero, ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail detail)
        {
            if (_firstFiefTaken || !_invasionStarted || settlement == null || !settlement.IsFortification)
            {
                return;
            }

            Clan clan = InvasionStarter.FindClan();
            if (clan == null || settlement.MapFaction != clan.MapFaction)
            {
                return;
            }

            // Their kingdom is founded on land: from now on they are an ordinary kingdom.
            _firstFiefTaken = true;
            ReleaseLeaderAi(clan);

            TextObject text = new TextObject("{=dki_first_fief}The Dark Knights have taken {SETTLEMENT}. They now hold land in Calradia.");
            text.SetTextVariable("SETTLEMENT", settlement.Name);
            InformationManager.DisplayMessage(new InformationMessage(text.ToString(), Colors.Red));
        }

        private static void ReleaseLeaderAi(Clan clan)
        {
            MobileParty leaderParty = clan?.Leader?.PartyBelongedTo;
            if (leaderParty != null && leaderParty.Ai.DoNotMakeNewDecisions)
            {
                leaderParty.Ai.SetDoNotMakeNewDecisions(false);
            }
        }

        // ------------------------------------------------------------------ hourly

        // Left alone, the AI sends army leaders wherever it scores best: raiding villages, or lifting a
        // siege it thinks it cannot win. Until they own a fief, we keep the leader on the first target.
        private void OnHourlyTick()
        {
            if (!InvasionPhaseActive)
            {
                return;
            }

            DarkKnightsSettings s = DarkKnightsSettings.Current;
            Clan clan = InvasionStarter.FindClan();
            MobileParty leaderParty = clan?.Leader?.PartyBelongedTo;
            if (leaderParty == null || !leaderParty.IsActive || leaderParty.LeaderHero != clan.Leader)
            {
                return; // the leader is dead, captured or without a party
            }

            Settlement target = Settlement.Find(_targetSettlementId ?? "");
            bool lockWanted = s.LockArmyOnTarget
                && target != null
                && FactionManager.IsAtWarAgainstFaction(leaderParty.MapFaction, target.MapFaction);
            if (!lockWanted)
            {
                // Peace, target lost or setting off: hand control back to the normal AI.
                ReleaseLeaderAi(clan);
                return;
            }

            Army army = leaderParty.Army;
            if (s.KeepArmyCohesion && army != null && army.Cohesion < 100f)
            {
                army.Cohesion = 100f;
            }

            // Do not interfere while the army is still gathering or is fighting a battle.
            if (leaderParty.MapEvent != null || leaderParty.IsTransitionInProgress)
            {
                return;
            }
            if (army != null && army.IsWaitingForArmyMembers())
            {
                return;
            }

            // Lock the AI so it cannot change its mind, then order the siege. With ships the party may
            // sail and land on its own (NavigationCapability includes Naval). Once the siege camp is
            // ready the game itself turns "besiege" into an assault, so the lock can stay on.
            leaderParty.Ai.SetDoNotMakeNewDecisions(true);
            if (leaderParty.DefaultBehavior != AiBehavior.BesiegeSettlement || leaderParty.TargetSettlement != target)
            {
                leaderParty.SetMoveBesiegeSettlement(target, leaderParty.NavigationCapability);
            }
        }
    }
}
