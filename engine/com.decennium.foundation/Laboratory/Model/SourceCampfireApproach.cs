#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireApproach;
        private bool sourceCampfireCompletion;

        internal TestOnlySharedWorldPolicy EnableScoutedCampfire()
        {
            if(initializationStarted||!sourceCampfireCompletion||!ContentFingerprint.StartsWith(CampfireTenShotProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Scouting requires fresh ten-shot Campfire content.");
            ContentFingerprint=CampfireScoutedProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|"+CampfireScoutedProfile.ContentBinding);
            return this;
        }

        internal TestOnlySharedWorldPolicy EnableSourceCampfireTenShot()
        {
            if(initializationStarted||!sourceCampfireCompletion||CampfireTenShotProfile.SelectedFingerprint(ContentFingerprint))
                throw new InvalidOperationException("Ten-shot Campfire requires a fresh completion policy.");
            ContentFingerprint=CampfireTenShotProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|"+CampfireTenShotProfile.ContentBinding);
            return this;
        }

        internal TestOnlySharedWorldPolicy EnableSourceCampfireCompletion()
        {
            if(initializationStarted||!sourceCampfireApproach||sourceCampfireCompletion)
                throw new InvalidOperationException("Campfire completion requires its fresh source133 predecessor.");
            sourceCampfireCompletion=true;
            ContentFingerprint=CampfireCompletionProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source134-completion|predecessor133|"+CampfireCompletionProfile.ContentBinding
                +"|fixed-roster-all-dead|settled-exit-receipt|retained-calendar|wire134");
            return this;
        }

        internal TestOnlySharedWorldPolicy EnableSourceCampfireApproach()
        {
            if(initializationStarted||!sourceCampfireDivineSmite||sourceCampfireApproach||observationFixture!=null)
                throw new InvalidOperationException("Campfire approach requires its fresh source132 predecessor.");
            sourceCampfireApproach=true;
            var cells=new List<ObservationGridCell>();
            for(int x=0;x<CampfireApproachProfile.Width;x++)for(int y=0;y<CampfireApproachProfile.Height;y++)
                if(CampfireApproachProfile.Opaque(x,y))cells.Add(new ObservationGridCell(x,y,true,true,true,true));
            // This is finite normal-light scene coverage, not a universal or ancestry sight range.
            long coverage=checked((Math.Max(CampfireApproachProfile.Width,CampfireApproachProfile.Height)-1)*5L);
            observationFixture=new ObservationFixture(CampfireApproachProfile.Width,CampfireApproachProfile.Height,cells,
                CampfireSourceScenario.Order.Select(id=>new ObservationSightProfile(id,coverage,coverage)));
            observationAlgorithmVersion=ObservationAlgorithmVersion.ExactPathIntervalsV2;
            ContentFingerprint=CampfireApproachProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source133-preparation-approach-rolled-opening|predecessor132|"+CampfireApproachProfile.ContentBinding+"|"+observationFixture.Key
                +"|secured-site-x0..5-y0..3|secured-nonlocal-enemies|persistent-threat-awareness|actual-clock-and-entry-cost-carry"
                +"|party-hostile-camp-mission-briefing-no-individual-locations|pending-target-ecfeb132"
                +"|exact-threat-only-sight-entry-limit-a390e4e5|no-epsilon-no-knowledge-no-hidden-loss"
                +"|ten-source-initiative-modifiers|defender-npc-first-ties|explicit-pc-ties|paid-opening-intent"
                +"|exact-resolved-chebyshev-reach|retained-stationary-entry-pose|closed-three-cell-overwatch-footprint"
                +"|exact-ordinary-endpoint-continuation|fractional-special-movement-and-press-unavailable-before-payment"
                +"|continuous-full-footprint-overwatch|exact-ground-drops-and-pickup-reach"
                +"|enemy-observer-party-movement-entry-limits|enterable-fire-8-8|wire133");
            return this;
        }

        private void InitializeSourceApproach(Snapshot s)
        {
            if(!sourceCampfireApproach)return;
            s.SourceApproach=new SourceApproachRecord();
            foreach(var actor in s.Actors) {
                actor.X=CampfireApproachProfile.StartX(actor.Id);
                actor.Y=CampfireApproachProfile.StartY(actor.Id);
            }
            observationFixture.Initialize(s);
            ObservationRules.Initialize(s,observationFixture);
        }
    }
}
#endif
