using System;

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    internal static partial class CheckmarkArt
    {
        private static float OutlineShape(Glyph glyph, float x, float y)
        {
            switch (glyph)
            {
                case Glyph.Found:
                    float ring = Ring(x, y, 0.49f, 0.48f, 0.31f, 0.055f);
                    float openRing = Math.Max(ring, Math.Min(x - 0.57f, y - 0.55f));
                    return Math.Min(openRing, Tick(x, y, 0.32f, 0.49f, 0.46f, 0.36f, 0.82f, 0.74f, 0.064f));
                case Glyph.Active:
                case Glyph.ActiveGold:
                    float mast = Line(x, y, 0.29f, 0.18f, 0.29f, 0.80f, 0.058f);
                    float flag = Math.Min(Line(x, y, 0.29f, 0.77f, 0.74f, 0.68f, 0.055f),
                        Line(x, y, 0.74f, 0.68f, 0.29f, 0.48f, 0.055f));
                    return Math.Min(mast, flag);
                case Glyph.Future:
                    return Hourglass(x, y, 0.5f, 0.5f, 0.25f, 0.30f, 0.051f);
                case Glyph.FutureNonFir:
                    return Math.Min(Hourglass(x, y, 0.43f, 0.52f, 0.22f, 0.28f, 0.050f),
                        Disk(x, y, 0.79f, 0.23f, 0.075f));
                case Glyph.Squad:
                    float left = Ring(x, y, 0.35f, 0.50f, 0.16f, 0.065f);
                    float right = Ring(x, y, 0.65f, 0.50f, 0.16f, 0.065f);
                    return Math.Min(left, right);
                case Glyph.Enough:
                    return Math.Min(Tick(x, y, 0.23f, 0.55f, 0.42f, 0.42f, 0.76f, 0.76f, 0.076f),
                        Line(x, y, 0.24f, 0.22f, 0.76f, 0.22f, 0.052f));
                case Glyph.Collector:
                    float gem = Math.Abs(Diamond(x, y, 0.5f, 0.53f, 0.39f)) - 0.050f;
                    return Math.Min(gem, Line(x, y, 0.28f, 0.55f, 0.72f, 0.55f, 0.047f));
                case Glyph.TraderDone:
                    return Math.Min(Math.Abs(RoundedBox(x, y, 0.5f, 0.5f, 0.35f, 0.35f, 0.090f)) - 0.049f,
                        Tick(x, y, 0.31f, 0.49f, 0.44f, 0.36f, 0.68f, 0.63f, 0.056f));
                default: return 1f;
            }
        }

        private static float BadgeShape(Glyph glyph, float x, float y)
        {
            switch (glyph)
            {
                case Glyph.Found:
                    return Math.Max(Disk(x, y, 0.5f, 0.5f, 0.39f),
                        -Tick(x, y, 0.30f, 0.50f, 0.44f, 0.36f, 0.71f, 0.64f, 0.061f));
                case Glyph.Active:
                case Glyph.ActiveGold:
                    return Math.Max(RoundedBox(x, y, 0.50f, 0.50f, 0.38f, 0.33f, 0.12f),
                        -Math.Min(Line(x, y, 0.38f, 0.32f, 0.38f, 0.68f, 0.052f),
                            Math.Min(Line(x, y, 0.38f, 0.68f, 0.66f, 0.58f, 0.055f),
                                Line(x, y, 0.66f, 0.58f, 0.38f, 0.48f, 0.055f))));
                case Glyph.Future:
                    return Math.Max(RoundedBox(x, y, 0.5f, 0.5f, 0.32f, 0.39f, 0.19f),
                        -Hourglass(x, y, 0.50f, 0.5f, 0.17f, 0.235f, 0.045f));
                case Glyph.FutureNonFir:
                    float baseShape = RoundedBox(x, y, 0.42f, 0.54f, 0.28f, 0.35f, 0.13f);
                    float cut = Math.Max(baseShape, -Hourglass(x, y, 0.42f, 0.54f, 0.15f, 0.21f, 0.046f));
                    return Math.Min(cut, Disk(x, y, 0.81f, 0.22f, 0.083f));
                case Glyph.Squad:
                    float group = RoundedBox(x, y, 0.50f, 0.50f, 0.41f, 0.29f, 0.23f);
                    float portraits = Math.Min(Disk(x, y, 0.36f, 0.54f, 0.095f), Disk(x, y, 0.64f, 0.54f, 0.095f));
                    return Math.Max(group, -portraits);
                case Glyph.Enough:
                    float ticks = Math.Min(Tick(x, y, 0.25f, 0.48f, 0.35f, 0.37f, 0.59f, 0.62f, 0.045f),
                        Tick(x, y, 0.46f, 0.47f, 0.54f, 0.39f, 0.75f, 0.61f, 0.045f));
                    return Math.Max(Diamond(x, y, 0.5f, 0.5f, 0.56f), -ticks);
                case Glyph.Collector:
                    float u = Math.Abs(x - 0.5f), v = Math.Abs(y - 0.5f);
                    float star = Math.Min(2.35f * u + v - 0.245f, u + 2.35f * v - 0.245f) / 2.55f;
                    return Math.Max(RoundedBox(x, y, 0.50f, 0.50f, 0.37f, 0.37f, 0.11f), -star);
                case Glyph.TraderDone:
                    return Math.Max(RoundedBox(x, y, 0.50f, 0.50f, 0.42f, 0.31f, 0.20f),
                        -Tick(x, y, 0.26f, 0.49f, 0.42f, 0.34f, 0.74f, 0.66f, 0.063f));
                default: return 1f;
            }
        }

        private static float Hourglass(float x, float y, float cx, float cy, float w, float h, float stroke)
        {
            float top = Line(x, y, cx - w, cy + h, cx + w, cy + h, stroke);
            float bottom = Line(x, y, cx - w, cy - h, cx + w, cy - h, stroke);
            float slash = Line(x, y, cx - w * 0.78f, cy - h, cx + w * 0.78f, cy + h, stroke);
            float backslash = Line(x, y, cx - w * 0.78f, cy + h, cx + w * 0.78f, cy - h, stroke);
            return Math.Min(Math.Min(top, bottom), Math.Min(slash, backslash));
        }

        private static float Diamond(float x, float y, float cx, float cy, float diagonals)
        {
            return (Math.Abs(x - cx) + Math.Abs(y - cy) - diagonals) * 0.7071f;
        }

        private static float RoundedBox(float x, float y, float cx, float cy, float halfWidth, float halfHeight, float radius)
        {
            float dx = Math.Abs(x - cx) - halfWidth + radius;
            float dy = Math.Abs(y - cy) - halfHeight + radius;
            float ox = Math.Max(dx, 0), oy = Math.Max(dy, 0);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0) - radius;
        }
    }
}
