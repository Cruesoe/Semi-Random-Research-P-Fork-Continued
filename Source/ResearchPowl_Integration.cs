using HarmonyLib;
using RimWorld;
using System;
using System.Reflection;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CM_Semi_Random_Research
{
    // The click is taken in a prefix so it cannot also drag the canvas.
    [StaticConstructorOnStartup]
    public static class ResearchPowl_Integration
    {
        private const string QueueTypeName = "ResearchPowl.Queue";
        private static readonly Color SemiRandomButtonColor = new Color(0.22f, 0.48f, 0.28f);
        private const float ButtonWidth = 120f;
        private const float ButtonHeight = 40f;
        // ResearchPowl's top bar: 18 down, ends 5 short of the right edge, 70 high, and its right-hand 130 is left empty.
        private const float BarTop = 18f;
        private const float BarRightInset = 5f;
        private const float BarHeight = 70f;
        private const float BarFreeWidth = 130f;

        // ResearchPowl's queue writes this field directly instead of calling SetCurrentProject.
        private static readonly AccessTools.FieldRef<ResearchManager, ResearchProjectDef> CurrentProj =
            AccessTools.FieldRefAccess<ResearchManager, ResearchProjectDef>("currentProj");

        static ResearchPowl_Integration()
        {
            if (!ResearchTabWindowSwitcher.ResearchPowlInstalled)
                return;

            var harmony = new Harmony("CM_Semi_Random_Research.ResearchPowlIntegration");

            Type windowType = ResearchTabWindowSwitcher.ResearchPowlWindowType;
            MethodInfo doWindowContents = windowType != null ? AccessTools.Method(windowType, "DoWindowContents") : null;
            if (doWindowContents == null)
            {
                Log.Warning("[Semi Random Research] ResearchPowl DoWindowContents was not found. The swap button may be missing.");
            }
            else
            {
                harmony.Patch(
                    doWindowContents,
                    prefix: new HarmonyMethod(AccessTools.Method(typeof(ResearchPowl_Integration), nameof(DoWindowContents_Prefix))),
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(ResearchPowl_Integration), nameof(DoWindowContents_Postfix))));
            }

            Type queueType = AccessTools.TypeByName(QueueTypeName);
            MethodInfo updateCurrent = queueType != null ? AccessTools.Method(queueType, "UpdateCurrentResearch") : null;
            MethodInfo tryStartNext = queueType != null ? AccessTools.Method(queueType, "TryStartNext") : null;
            if (updateCurrent == null || tryStartNext == null)
            {
                Log.Warning("[Semi Random Research] ResearchPowl's research queue was not found. Its queue can start research while Prohibit normal project selection is on.");
                return;
            }

            var prefix = new HarmonyMethod(AccessTools.Method(typeof(ResearchPowl_Integration), nameof(Queue_Prefix)));
            var postfix = new HarmonyMethod(AccessTools.Method(typeof(ResearchPowl_Integration), nameof(Queue_Postfix)));
            harmony.Patch(updateCurrent, prefix: prefix, postfix: postfix);
            harmony.Patch(tryStartNext, prefix: prefix, postfix: postfix);
        }

        private static Rect SemiRandomButtonRect(Rect canvas)
        {
            float barRight = canvas.xMax - BarRightInset;
            return new Rect(
                barRight - BarFreeWidth + (BarFreeWidth - ButtonWidth) / 2f,
                canvas.yMin + BarTop + (BarHeight - ButtonHeight) / 2f,
                ButtonWidth,
                ButtonHeight);
        }

        // ResearchPowl draws outside the window's margin group, so the hit test uses screen coordinates.
        public static void DoWindowContents_Prefix(Rect canvas, Window __instance)
        {
            Event current = Event.current;
            if (current.type != EventType.MouseDown || current.button != 0)
                return;

            Rect rect = SemiRandomButtonRect(canvas);
            rect.position += __instance.windowRect.position;
            if (!rect.Contains(UI.MousePositionOnUIInverted))
                return;

            current.Use();
            SoundDefOf.Click.PlayOneShotOnCamera();
            ResearchTabWindowSwitcher.SwitchToSemiRandomResearch(__instance);
        }

        public static void DoWindowContents_Postfix(Rect canvas)
        {
            Rect rect = SemiRandomButtonRect(canvas);
            ResearchWidgets.DrawColoredButton(rect, "CM_Semi_Random_Research_YartButton".Translate(), SemiRandomButtonColor);
            if (Mouse.IsOver(rect))
                TooltipHandler.TipRegion(rect, "CM_Semi_Random_Research_ReturnToSemiRandom".Translate());
        }

        public static void Queue_Prefix(out ResearchProjectDef __state)
        {
            __state = Find.ResearchManager != null ? CurrentProj(Find.ResearchManager) : null;
        }

        // Undoes a project the queue started while this mod controls selection; commissions pass.
        public static void Queue_Postfix(ResearchProjectDef __state)
        {
            ResearchManager manager = Find.ResearchManager;
            if (manager == null || !SemiRandomResearchUtility.IsControllingResearchSelection || ResearchTracker.ApplyingTrackedProject)
                return;

            ResearchProjectDef started = CurrentProj(manager);
            if (started == null || started == __state || Compatibility.IsCommissionProject(started))
                return;

            CurrentProj(manager) = __state != null && !__state.IsFinished ? __state : null;

            Type windowType = ResearchTabWindowSwitcher.ResearchPowlWindowType;
            if (windowType != null && Find.WindowStack.IsOpen(windowType))
                SemiRandomResearchUtility.RejectSelection();
        }
    }
}
