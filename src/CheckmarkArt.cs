using System;
using UnityEngine;

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    internal enum Glyph
    {
        Original, Found, Active, ActiveGold, Future, FutureNonFir, Squad, Enough, Collector, TraderDone
    }

    internal enum ArtPack { Symbols, Outline, Badges, SharedRing, SharedTick, Original }

    internal static partial class CheckmarkArt
    {
        internal static Glyph ForStatus(string name, bool foundInRaid)
        {
            switch (name)
            {
                case "Fir": return Glyph.Found;
                case "Active": return Glyph.Active;
                case "Future": return foundInRaid ? Glyph.Future : Glyph.FutureNonFir;
                case "Squad": return Glyph.Squad;
                case "Fulfilled": return Glyph.Enough;
                case "Collector": return Glyph.Collector;
                default: return Glyph.Original;
            }
        }

        internal static Color32[] Draw(Glyph glyph, int width, int height, Vector4 uv)
        {
            return DrawPack(glyph, ArtPack.Symbols, width, height, uv);
        }

        internal static Color32[] DrawPack(Glyph glyph, ArtPack pack, int width, int height, Vector4 uv)
        {
            float left = uv.x * width, bottom = uv.y * height;
            float spanX = (uv.z - uv.x) * width, spanY = (uv.w - uv.y) * height;
            float size = Math.Min(spanX, spanY);
            if (size < 1f) throw new ArgumentOutOfRangeException("uv");
            float centerX = left + spanX * 0.5f, centerY = bottom + spanY * 0.5f;
            var pixels = new Color32[width * height];
            Color32 ink = glyph == Glyph.ActiveGold
                ? new Color32(255, 200, 93, 255)
                : glyph == Glyph.TraderDone
                    ? new Color32(110, 218, 255, 255)
                    : new Color32(255, 255, 255, 255);
            int startX = Math.Max(0, (int)Math.Floor(left));
            int startY = Math.Max(0, (int)Math.Floor(bottom));
            int endX = Math.Min(width, (int)Math.Ceiling(left + spanX));
            int endY = Math.Min(height, (int)Math.Ceiling(bottom + spanY));
            for (int y = startY; y < endY; y++)
            for (int x = startX; x < endX; x++)
            {
                float u = (x + 0.5f - centerX) / size + 0.5f;
                float v = (y + 0.5f - centerY) / size + 0.5f;
                float distance = PackShape(glyph, pack, u, v);
                float coverage = Math.Max(0f, Math.Min(1f, 0.5f - distance * size));
                pixels[y * width + x] = new Color32(ink.r, ink.g, ink.b, (byte)(coverage * 255 + 0.5f));
            }
            return pixels;
        }

        private static float PackShape(Glyph glyph, ArtPack pack, float x, float y)
        {
            switch (pack)
            {
                case ArtPack.Outline: return OutlineShape(glyph, x, y);
                case ArtPack.Badges: return BadgeShape(glyph, x, y);
                case ArtPack.SharedRing: return OutlineShape(Glyph.Found, x, y);
                case ArtPack.SharedTick: return Shape(Glyph.Found, x, y);
                default: return Shape(glyph, x, y);
            }
        }

        private static float Shape(Glyph glyph, float x, float y)
        {
            switch (glyph)
            {
                case Glyph.Found:
                    return Tick(x, y, 0.19f, 0.49f, 0.40f, 0.29f, 0.81f, 0.73f, 0.079f);
                case Glyph.TraderDone:
                    return Tick(x, y, 0.16f, 0.48f, 0.39f, 0.25f, 0.84f, 0.75f, 0.093f);
                case Glyph.Active:
                case Glyph.ActiveGold:
                    float diamond = Math.Abs((Math.Abs(x - 0.5f) + Math.Abs(y - 0.5f) - 0.365f) * 0.7071f) - 0.053f;
                    return Math.Min(diamond, Tick(x, y, 0.36f, 0.51f, 0.46f, 0.40f, 0.64f, 0.61f, 0.046f));
                case Glyph.Future:
                case Glyph.FutureNonFir:
                    float rim = Ring(x, y, 0.5f, 0.5f, 0.323f, 0.057f);
                    if (glyph == Glyph.FutureNonFir)
                        rim = Math.Max(rim, Math.Min(x - 0.635f, 0.49f - y));
                    float hands = Math.Min(Line(x, y, 0.5f, 0.68f, 0.5f, 0.49f, 0.053f),
                        Line(x, y, 0.5f, 0.49f, 0.635f, 0.42f, 0.053f));
                    float clock = Math.Min(rim, hands);
                    return glyph == Glyph.Future ? clock : Math.Min(clock, Disk(x, y, 0.75f, 0.28f, 0.061f));
                case Glyph.Squad:
                    return Math.Min(Person(x, y, 0.33f, 0.02f), Person(x, y, 0.69f, -0.06f));
                case Glyph.Enough:
                    float first = Tick(x, y, 0.12f, 0.49f, 0.29f, 0.32f, 0.69f, 0.73f, 0.056f);
                    return Math.Min(first, Tick(x, y, 0.43f, 0.42f, 0.54f, 0.32f, 0.88f, 0.69f, 0.056f));
                case Glyph.Collector:
                    float u = Math.Abs(x - 0.5f), v = Math.Abs(y - 0.5f);
                    return Math.Min(2.35f * u + v - 0.39f, u + 2.35f * v - 0.39f) / 2.55f;
                default:
                    return 1f;
            }
        }

        private static float Person(float x, float y, float center, float offsetY)
        {
            float head = Disk(x, y, center, 0.66f + offsetY, 0.104f);
            float shoulders = Ring(x, y, center, 0.28f + offsetY, 0.154f, 0.056f);
            return Math.Min(head, Math.Max(shoulders, 0.27f + offsetY - y));
        }

        private static float Tick(float x, float y, float ax, float ay, float bx, float by,
            float cx, float cy, float halfWidth)
        {
            return Math.Min(Line(x, y, ax, ay, bx, by, halfWidth), Line(x, y, bx, by, cx, cy, halfWidth));
        }

        private static float Line(float x, float y, float ax, float ay, float bx, float by, float halfWidth)
        {
            float dx = bx - ax, dy = by - ay;
            float t = ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy);
            t = Math.Max(0f, Math.Min(1f, t));
            return Disk(x, y, ax + t * dx, ay + t * dy, halfWidth);
        }

        private static float Ring(float x, float y, float cx, float cy, float radius, float halfWidth)
        {
            return Math.Abs(Disk(x, y, cx, cy, radius)) - halfWidth;
        }

        private static float Disk(float x, float y, float cx, float cy, float radius)
        {
            float dx = x - cx, dy = y - cy;
            return (float)Math.Sqrt(dx * dx + dy * dy) - radius;
        }
    }
}
