using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    public sealed partial class Plugin
    {
        private static void InstallTraderPatches(Harmony patcher)
        {
            PatchTraderView(patcher, "EFT.UI.QuestObjectiveView", "Show", "RegisterObjective");
            PatchTraderView(patcher, "EFT.UI.QuestRequirementView", "Init", "RegisterRequirement");
            PatchTraderView(patcher, "EFT.UI.TraderAvatar", "UpdateConditionalStatus", "RegisterTraderPortrait");
            PatchTraderView(patcher, "EFT.UI.QuestListItem", "UpdateView", "RegisterQuestRow");
            PatchTraderView(patcher, "Interface10.QuestGroupsView10+Header", "Show", "RegisterGroupHeader");

            // Interface10 can create the row icon in its own callback. Register it there as well.
            Type interfaceGroups = AccessTools.TypeByName("Interface10.QuestGroups10");
            MethodInfo statusIcon = interfaceGroups == null ? null : AccessTools.DeclaredMethod(interfaceGroups, "StatusIcon");
            if (statusIcon != null)
                patcher.Patch(statusIcon, postfix: new HarmonyMethod(typeof(Plugin), "RegisterInterfaceRow"));
        }

        private static void PatchTraderView(Harmony patcher, string className, string method, string postfix)
        {
            Type view = AccessTools.TypeByName(className);
            MethodInfo original = view == null ? null : AccessTools.DeclaredMethod(view, method);
            if (original == null) return;
            patcher.Patch(original, postfix: new HarmonyMethod(typeof(Plugin), postfix)
            {
                priority = Priority.Last,
                after = new[] { "com.grifm0le.interface11backport" }
            });
        }

        private static void RegisterObjective(Image ____doneIcon)
        {
            MarkTraderImage(____doneIcon);
        }

        private static void RegisterRequirement(Image ____checkMark)
        {
            MarkTraderImage(____checkMark);
        }

        private static void RegisterGroupHeader(Image ____finish)
        {
            MarkTraderImage(____finish);
        }

        private static void RegisterTraderPortrait(GameObject ____availableToFinishQuestsIcon)
        {
            if (active == null || ____availableToFinishQuestsIcon == null) return;
            Image[] icons = ____availableToFinishQuestsIcon.GetComponentsInChildren<Image>(true);
            foreach (Image icon in icons)
            {
                Sprite sprite = icon.overrideSprite;
                if (icons.Length == 1 || (sprite != null && sprite.name.IndexOf("check", StringComparison.OrdinalIgnoreCase) >= 0))
                    MarkTraderImage(icon);
            }
        }

        private static void RegisterInterfaceRow(Component __0)
        {
            RegisterQuestRow(__0);
        }

        private static void RegisterQuestRow(Component __instance)
        {
            if (active == null || __instance == null) return;
            Transform child = __instance.transform.Find("RightBlock/StatusBlock/StatusIcon10");
            if (child == null) return;
            Image icon = child.GetComponent<Image>();
            if (icon == null) return;
            Sprite sprite = icon.overrideSprite;
            SetTraderImage(icon, sprite != null && IsCompletionSprite(sprite.name) ? Glyph.TraderDone : Glyph.Original);
        }

        internal static bool IsCompletionSprite(string spriteName)
        {
            return string.Equals(spriteName, "Status_Completed", StringComparison.OrdinalIgnoreCase);
        }

        private static void MarkTraderImage(Image image)
        {
            if (active != null && image != null) SetTraderImage(image, Glyph.TraderDone);
        }

        private static void SetTraderImage(Image image, Glyph kind)
        {
            Checkmark mark = active.GetCheckmark(image);
            if (mark.Trader && mark.Visible == kind) return;
            mark.Trader = true;
            mark.Visible = kind;
            if (active.scale > 10) image.SetMaterialDirty();
        }
    }
}
