#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        // Historical evidence authority deliberately excludes today's work window, range, tools and capability.
        internal bool ResearchOutcomeFactAccessV1(string worker,string recipe,string evidence,string method)
            =>connectedFormulaResearch&&research!=null&&research.Accessible&&research.Sufficient
                &&worker==research.WorkerId&&research.SupportsRecipe(recipe)&&recipe==SharedResearchFixture.Recipe
                &&evidence==SharedResearchFixture.Evidence&&method==ConnectedResearchMethod;

        internal static void ValidateManufacturingFactSpecimenV1(Snapshot s,ManufacturingOrderRecord job)
        {
            var claim=s.Work.Reservations.SingleOrDefault(x=>x.Id==ComponentClaim(job,3));
            if(claim==null||claim.JobId!=job.Id||claim.LotId!=s.BloodSpecimen.LotId||claim.Amount!=new RuleQuantity(1))
                throw new InvalidOperationException("Authorized manufacturing specimen claim is missing or inconsistent.");
        }

        // Validate only currently authorized claim subjects. Hidden claim existence is never an integrity oracle.
        internal static bool ManufacturingFactClaimOwnerV1(Snapshot s,ManufacturingOrderRecord job,Authority grant)
        {
            var recipe=ManufacturingRules.Recipe(job.RecipeId);
            var lots=Enumerable.Range(0,recipe.Components.Count).Select(i=>ManufacturingLot(s,job.RecipeId,job.MaterialSet,i));
            if(job.ExtraVials>0)lots=lots.Append(SharedManufacturingFixture.PackagingFor(job.RecipeId));
            return lots.Any(id=>s.InventoryLots.Any(x=>x.LotId==id&&grant.MayUseInventory(x.OwnerId)));
        }

        internal static void ValidateManufacturingFactClaimsV1(Snapshot s,ManufacturingOrderRecord job,Authority grant)
        {
            var recipe=ManufacturingRules.Recipe(job.RecipeId);
            void Required(string id,string lotId,RuleQuantity amount)
            {
                if(!s.InventoryLots.Any(x=>x.LotId==lotId&&grant.MayUseInventory(x.OwnerId)))return;
                var claim=s.Work.Reservations.SingleOrDefault(x=>x.Id==id);
                if(claim==null||claim.JobId!=job.Id||claim.LotId!=lotId||claim.Amount!=amount)
                    throw new InvalidOperationException("Required authorized manufacturing claim is missing or inconsistent.");
            }
            for(int i=0;i<recipe.Components.Count;i++)
                Required(ComponentClaim(job,i),ManufacturingLot(s,job.RecipeId,job.MaterialSet,i),new RuleQuantity(recipe.Components[i].Quantity));
            if(job.ExtraVials>0)Required(job.Id+".packaging",SharedManufacturingFixture.PackagingFor(job.RecipeId),new RuleQuantity(job.ExtraVials));
        }
    }
}
#endif
