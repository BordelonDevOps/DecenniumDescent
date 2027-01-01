using System;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>TEST_ONLY successor. The three starting vials contain issued equipment, never a Rest Watch award.</summary>
    public static class CampfireInfiltrationProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "d2-";
        public const string Binding = "CAMPFIRE_INFILTRATION_V1|issued-at-genesis|thief.glass-vial.1=bloodleech|2=crippler|3=venombite|1/50lb|no-watch";
        private const string VialProfile = "alchemical-containers.glass-vial";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal);

        private static string DoseId(string recipe) => "camp.infiltration.issued." + recipe;

        internal static SourcePreparedPoisonDose IssuedDose(int index)
        {
            string recipe = CampfirePoisonProfile.Recipes[index];
            return new SourcePreparedPoisonDose(DoseId(recipe), CampfirePoisonProfile.OwnerId, recipe,
                CampfirePoisonProfile.VialIds[index], "", "", "", "", 0, default);
        }

        // The existing wire fields distinguish this exact issue from every historical
        // crafted dose. The containing profile must also authorize the complete set.
        internal static bool MatchesIssue(string id, string actor, string recipe, string vial)
        {
            if (actor != CampfirePoisonProfile.OwnerId || id != DoseId(recipe)) return false;
            for (int i = 0; i < CampfirePoisonProfile.Recipes.Count; i++)
                if (recipe == CampfirePoisonProfile.Recipes[i]) return vial == CampfirePoisonProfile.VialIds[i];
            return false;
        }

        internal static void ValidateIssuedStock(Snapshot s)
        {
            var stock = s.SourcePoison;
            if (stock.Attempts.Count != 0 || stock.Doses.Count != 3)
                throw new ArgumentException("Infiltration requires one issued batch and no preparation Watch.");
            for (int i = 0; i < stock.Doses.Count; i++)
            {
                var dose = stock.Doses[i];
                if (!dose.IsIssued || dose.RecipeId != CampfirePoisonProfile.Recipes[i]
                    || !MatchesIssue(dose.Id, dose.ActorId, dose.RecipeId, dose.VialId)
                    || !s.CampfireGenesis.Allocations.Any(a => a.Kind == "PhysicalItem" && a.ParentId == dose.VialId
                        && a.ProfileId == VialProfile && a.ActorId == dose.ActorId && a.Quantity == new RuleQuantity(1))
                    || !s.PortableEquipment.Any(item => item.Id == dose.VialId && item.OwnerId == dose.ActorId
                        && item.ProfileId == VialProfile))
                    throw new ArgumentException("Issued poison must match the Thief's original numbered vial.");
            }
        }
    }
}
