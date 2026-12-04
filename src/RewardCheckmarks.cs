using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    public sealed partial class Plugin
    {
        private static Type questViewType;
        private ConfigEntry<bool> rewardOption;
        private bool applyToRewards;

        private void BindRewardSettings()
        {
            rewardOption = localization.Bind("Награды у торговцев", "Подменять значки в наградах", "Trader rewards", "Replace reward badges", false,
                "Applies the Found in raid pack to existing item badges in current and follow-up quest rewards, after the normal reward view is drawn.",
                "Применяет выбор «Найдено в рейде» к меткам на предметах из текущих и следующих наград. Подмена срабатывает после штатной отрисовки.");
            applyToRewards = rewardOption.Value;
        }

        private static void InstallRewardPatches(Harmony patcher)
        {
            questViewType = AccessTools.TypeByName("EFT.UI.QuestView");
            Type reward = AccessTools.TypeByName("EFT.UI.ItemWideView");
            Type rewardData = AccessTools.TypeByName("EFT.Quests.QuestReward");
            MethodInfo show = reward == null || rewardData == null
                ? null
                : AccessTools.DeclaredMethod(reward, "Show", new[] { rewardData });
            if (questViewType == null || show == null) return;

            patcher.Patch(show, postfix: new HarmonyMethod(typeof(Plugin), "RegisterRewardIcon")
            {
                priority = Priority.Last
            });
            patcher.Patch(AccessTools.DeclaredMethod(typeof(Graphic), "UpdateMaterial", Type.EmptyTypes),
                postfix: new HarmonyMethod(typeof(Plugin), "ApplyRewardTextureLast")
                {
                    priority = Priority.Last,
                    after = new[] { "com.grifm0le.interface11backport", "com.zgfuedkx.allquestscheckmarks", "local.codex.spt.sharperitemicons" }
                });
        }

        private static void RegisterRewardIcon(Component __instance, GameObject ____foundInRaid)
        {
            Plugin owner = active;
            if (owner == null || ____foundInRaid == null || __instance.GetComponentInParent(questViewType, true) == null)
                return;
            // Both reward lists reuse ItemWideView. The existing Image already sits above the item thumbnail.
            Image image = ____foundInRaid.GetComponent<Image>();
            if (image == null) return;
            Checkmark mark = owner.GetCheckmark(image);
            if (mark.Reward) return;
            mark.Reward = true;
            mark.Visible = Glyph.Found;
            if (owner.applyToRewards && owner.scale > 10) image.SetMaterialDirty();
        }

        private static void ApplyRewardTextureLast(Graphic __instance)
        {
            Plugin owner = active;
            Image image = __instance as Image;
            Checkmark mark;
            if (owner == null || !owner.applyToRewards || owner.scale == 10 || ReferenceEquals(image, null) ||
                !owner.registered.TryGetValue(image, out mark) || !mark.Reward || !image.isActiveAndEnabled)
                return;

            Sprite sprite = image.overrideSprite;
            if (sprite == null || sprite.texture == null) return;
            Texture texture = owner.ResolveCheckmarkTexture(sprite.texture, image, mark);
            if (texture != null) image.canvasRenderer.SetTexture(texture);
        }
    }
}
