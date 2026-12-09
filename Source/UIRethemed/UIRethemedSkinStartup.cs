using CM_Semi_Random_Research;
using UIRethemed.Core;
using Verse;

namespace SemiRandomResearchUIRethemed
{
    [StaticConstructorOnStartup]
    public static class UIRethemedSkinStartup
    {
        static UIRethemedSkinStartup()
        {
            ResearchSkin.Register(new UIRethemedSkin());
            // Core can't drop a themed window, so turning Match UI Rethemed on or off applies to the frame after a restart
            if (ResearchSkin.Active != null) SettingsWindow.UseTheme(SemiRandomResearchMod.Instance);
        }
    }
}
