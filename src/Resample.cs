using System;
using UnityEngine;

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    internal static class Resample
    {
        internal static Color32[] Enhance(Color32[] source, int sourceWidth, int sourceHeight,
            int width, int height, int scale)
        {
            var premultiplied = new Color[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                Color32 pixel = source[i];
                float opacity = pixel.a / 255f;
                premultiplied[i] = new Color(pixel.r * opacity, pixel.g * opacity, pixel.b * opacity, opacity);
            }

            var horizontal = new Color[width * sourceHeight];
            for (int x = 0; x < width; x++)
            {
                var sample = new Sample(x, width, sourceWidth);
                for (int y = 0; y < sourceHeight; y++)
                    horizontal[y * width + x] = sample.At(premultiplied, y * sourceWidth, 1);
            }

            // More output pixels don't call for a stronger edge curve. Keep its slope positive
            // at both endpoints so thin translucent strokes still contribute at 10x.
            float edgeContrast = Math.Min(scale - 10, 10) * 0.09f;
            var output = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                var sample = new Sample(y, height, sourceHeight);
                for (int x = 0; x < width; x++)
                {
                    Color pixel = sample.At(horizontal, x, width);
                    if (pixel.a <= 0) continue;
                    float opacity = Math.Min(1f, pixel.a);
                    float sharpened = opacity + edgeContrast * opacity * (1f - opacity) * (2f * opacity - 1f);
                    output[y * width + x] = new Color32(ToByte(pixel.r / pixel.a), ToByte(pixel.g / pixel.a),
                        ToByte(pixel.b / pixel.a), ToByte(sharpened * 255f));
                }
            }

            // Extend the edge colour into its transparent neighbours to avoid dark fringes.
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (output[index].a != 0) continue;
                Color32 neighbour = default(Color32);
                for (int row = Math.Max(0, y - 1); row <= Math.Min(height - 1, y + 1); row++)
                for (int col = Math.Max(0, x - 1); col <= Math.Min(width - 1, x + 1); col++)
                {
                    Color32 candidate = output[row * width + col];
                    if (candidate.a > neighbour.a) neighbour = candidate;
                }
                output[index] = new Color32(neighbour.r, neighbour.g, neighbour.b, 0);
            }
            return output;
        }

        private static byte ToByte(float value)
        {
            return (byte)(Math.Max(0f, Math.Min(255f, value)) + 0.5f);
        }

        // Catmull–Rom reconstruction keeps narrow strokes sharper than linear interpolation.
        private struct Sample
        {
            private readonly int a, b, c, d;
            private readonly float wa, wb, wc, wd;

            internal Sample(int position, int outputSize, int inputSize)
            {
                float positionInSource = (position + 0.5f) * inputSize / outputSize - 0.5f;
                int center = (int)Math.Floor(positionInSource);
                float t = positionInSource - center;
                float t2 = t * t;
                float t3 = t2 * t;
                a = Clamp(center - 1, inputSize);
                b = Clamp(center, inputSize);
                c = Clamp(center + 1, inputSize);
                d = Clamp(center + 2, inputSize);
                wa = -0.5f * t + t2 - 0.5f * t3;
                wb = 1f - 2.5f * t2 + 1.5f * t3;
                wc = 0.5f * t + 2f * t2 - 1.5f * t3;
                wd = -0.5f * t2 + 0.5f * t3;
            }

            internal Color At(Color[] pixels, int offset, int stride)
            {
                return pixels[offset + a * stride] * wa + pixels[offset + b * stride] * wb +
                       pixels[offset + c * stride] * wc + pixels[offset + d * stride] * wd;
            }

            private static int Clamp(int index, int size)
            {
                return Math.Max(0, Math.Min(size - 1, index));
            }
        }
    }
}
