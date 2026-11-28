using HarmonyLib;
using RimWorld;
using Verse;

namespace CM_Semi_Random_Research
{
    // Gate for every research UI while "Prohibit normal project selection" is on; this mod's own calls use ResearchTracker.SetVanillaProjectUngated.
    [HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.SetCurrentProject), new[] { typeof(ResearchProjectDef) })]
    public static class Patch_ResearchManager_SetCurrentProject
    {
        [HarmonyPrefix]
        public static bool Prefix(ResearchProjectDef proj)
        {
            if (proj == null || Compatibility.IsCommissionProject(proj) || !SemiRandomResearchUtility.IsControllingResearchSelection)
                return true;

            if (ResearchTracker.ApplyingTrackedProject)
                return true;

            SemiRandomResearchUtility.RejectSelection();
            return false;
        }
    }
}
