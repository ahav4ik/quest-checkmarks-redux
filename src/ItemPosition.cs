using System;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    public sealed partial class Plugin
    {
        private static Type itemViewType;
        private ConfigEntry<int> horizontal, vertical;
        private int horizontalPosition, verticalPosition;
        private float nextPositionCheck;
        private bool positionLayoutDirty;
        private bool applyingPositions;
        private readonly ConditionalWeakTable<RectTransform, ItemPosition> positionRects =
            new ConditionalWeakTable<RectTransform, ItemPosition>();

        private void StartPositionTracking()
        {
            // Let the Unity UI registry subscribe first so the layout has already been applied.
            CanvasUpdateRegistry.IsRebuildingLayout();
            RectTransform.reapplyDrivenProperties += ItemLayoutChanged;
            Canvas.willRenderCanvases += MaintainItemPositions;
        }

        private void StopPositionTracking()
        {
            RectTransform.reapplyDrivenProperties -= ItemLayoutChanged;
            Canvas.willRenderCanvases -= MaintainItemPositions;
        }

        private void ItemLayoutChanged(RectTransform rect)
        {
            ItemPosition position;
            if (!applyingPositions && (horizontalPosition != 0 || verticalPosition != 0) &&
                positionRects.TryGetValue(rect, out position))
                positionLayoutDirty = true;
        }

        private void BindPositionSettings()
        {
            horizontal = localization.Bind("Положение на предмете", "По горизонтали", "Item badge position", "Horizontal offset", 0,
                "−100 moves to the left edge, +100 to the right edge, 0 restores the default position.",
                "−100 — к левому краю, +100 — к правому, 0 — штатное положение.",
                new AcceptableValueRange<int>(-100, 100));
            vertical = localization.Bind("Положение на предмете", "По вертикали", "Item badge position", "Vertical offset", 0,
                "−100 moves to the bottom edge, +100 to the top edge, 0 restores the default position.",
                "−100 — к нижнему краю, +100 — к верхнему, 0 — штатное положение.",
                new AcceptableValueRange<int>(-100, 100));
            ReadPositionSettings();
        }

        private bool ReadPositionSettings()
        {
            int x = horizontal.Value, y = vertical.Value;
            bool changed = x != horizontalPosition || y != verticalPosition;
            horizontalPosition = x;
            verticalPosition = y;
            return changed;
        }

        private void PositionItemMark(Image image, Checkmark checkmark)
        {
            if (checkmark.Trader || checkmark.Reward) return;
            if (horizontalPosition == 0 && verticalPosition == 0)
            {
                if (checkmark.Position != null) checkmark.Position.Restore();
                return;
            }
            if (itemViewType == null || !image.isActiveAndEnabled) return;
            if (checkmark.Position == null || !checkmark.Position.IsAttached())
            {
                if (checkmark.Position != null) checkmark.Position.Restore();
                Component item = image.GetComponentInParent(itemViewType, true);
                RectTransform cell = item == null ? null : item.transform as RectTransform;
                if (cell == null || cell == image.rectTransform) return;
                checkmark.Position = new ItemPosition(image.rectTransform, cell);
                positionRects.Remove(image.rectTransform);
                positionRects.Add(image.rectTransform, checkmark.Position);
            }
            checkmark.Position.Apply(horizontalPosition, verticalPosition);
        }

        private void ApplyItemPositions()
        {
            applyingPositions = true;
            try
            {
                foreach (WeakReference<Image> reference in images)
                {
                    Image image;
                    Checkmark checkmark;
                    if (reference.TryGetTarget(out image) && image != null &&
                        registered.TryGetValue(image, out checkmark))
                        PositionItemMark(image, checkmark);
                }
            }
            finally { applyingPositions = false; }
        }

        private void MaintainItemPositions()
        {
            if (horizontalPosition == 0 && verticalPosition == 0) return;
            if (!positionLayoutDirty && Time.unscaledTime < nextPositionCheck) return;
            // The fallback also covers a change in a parent rectangle without a reapply event on the badge.
            positionLayoutDirty = false;
            nextPositionCheck = Time.unscaledTime + 0.20f;
            ApplyItemPositions();
        }

        internal static float BoundedAxisOffset(float cellMin, float cellMax, float markMin, float markMax, int setting)
        {
            float lower = cellMin + 1f - markMin;
            float upper = cellMax - 1f - markMax;
            if (lower > upper)
            {
                lower = cellMin - markMin;
                upper = cellMax - markMax;
            }
            if (lower > upper) return 0;
            float neutral = Math.Max(lower, Math.Min(upper, 0));
            float edge = setting < 0 ? lower : upper;
            float fraction = Math.Min(100, Math.Abs(setting)) / 100f;
            return neutral + (edge - neutral) * fraction;
        }

        private sealed class ItemPosition
        {
            private readonly RectTransform badge, cell;
            private readonly Transform parent;
            private readonly Vector3[] corners = new Vector3[4];
            private Vector2 baseline, lastWritten;

            internal ItemPosition(RectTransform badge, RectTransform cell)
            {
                this.badge = badge;
                this.cell = cell;
                parent = badge.parent;
                baseline = lastWritten = badge.anchoredPosition;
            }

            internal bool IsAttached()
            {
                return badge != null && cell != null && parent != null && badge.parent == parent && badge.IsChildOf(cell);
            }

            internal void Apply(int x, int y)
            {
                if (!IsAttached()) return;
                Vector2 current = badge.anchoredPosition;
                if (current != lastWritten) baseline = current;
                Rect rect = cell.rect;
                if (rect.width <= 0 || rect.height <= 0) return;

                Vector3 applied = cell.InverseTransformVector(parent.TransformVector(current - baseline));
                badge.GetWorldCorners(corners);
                Vector3 min = cell.InverseTransformPoint(corners[0]) - applied;
                Vector3 max = min;
                for (int index = 1; index < corners.Length; index++)
                {
                    Vector3 corner = cell.InverseTransformPoint(corners[index]) - applied;
                    min = Vector3.Min(min, corner);
                    max = Vector3.Max(max, corner);
                }
                Vector3 delta = new Vector3(
                    BoundedAxisOffset(rect.xMin, rect.xMax, min.x, max.x, x),
                    BoundedAxisOffset(rect.yMin, rect.yMax, min.y, max.y, y));
                Vector2 local = parent.InverseTransformVector(cell.TransformVector(delta));
                lastWritten = baseline + local;
                if (current != lastWritten) badge.anchoredPosition = lastWritten;
            }

            internal void Restore()
            {
                if (badge == null || badge.parent != parent) return;
                if (badge.anchoredPosition == lastWritten && lastWritten != baseline)
                    badge.anchoredPosition = baseline;
                baseline = lastWritten = badge.anchoredPosition;
            }
        }
    }
}
