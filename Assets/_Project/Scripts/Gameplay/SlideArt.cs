using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Pictures for the meeting room screen: a title slide, a regular slide and memes. Drawn by code, without
    /// files in the project.
    /// </summary>
    public static class SlideArt
    {
        public const int Idle = 0;
        public const int Chart = 1;
        public const int FirstMeme = 2;
        public const int Count = 5;

        private const int Width = 192;
        private const int Height = 108;

        private static readonly Color Ink = new Color(0.12f, 0.13f, 0.17f);

        public static Texture2D Create(int slide)
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Slide" + slide,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[Width * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    pixels[y * Width + x] = Pixel(slide, x + 0.5f, y + 0.5f);
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>Colour of a point of a 192x108 slide, the origin is at the bottom left.</summary>
        public static Color Pixel(int slide, float x, float y)
        {
            switch (slide)
            {
                case Idle: return IdlePixel(x, y);
                case Chart: return ChartPixel(x, y);
                case FirstMeme: return CatPixel(x, y);
                case FirstMeme + 1: return CrashPixel(x, y);
                default: return ClownBossPixel(x, y);
            }
        }

        private static bool Disc(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        private static bool Rect(float x, float y, float x0, float y0, float x1, float y1)
        {
            return x >= x0 && x <= x1 && y >= y0 && y <= y1;
        }

        private static bool Segment(float x, float y, float ax, float ay, float bx, float by, float half)
        {
            float vx = bx - ax, vy = by - ay;
            float t = Mathf.Clamp01(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy));
            float dx = x - ax - vx * t, dy = y - ay - vy * t;
            return dx * dx + dy * dy <= half * half;
        }

        private static Color IdlePixel(float x, float y)
        {
            if (Disc(x, y, 96f, 58f, 20f, 20f) && !Disc(x, y, 96f, 58f, 13f, 13f)) return new Color(0.35f, 0.5f, 0.75f);
            if (Rect(x, y, 66f, 22f, 126f, 27f)) return new Color(0.3f, 0.36f, 0.48f);
            return new Color(0.1f, 0.13f, 0.2f);
        }

        private static Color ChartPixel(float x, float y)
        {
            if (Rect(x, y, 14f, 90f, 110f, 97f)) return new Color(0.18f, 0.37f, 0.6f);
            if (Rect(x, y, 20f, 14f, 176f, 16f) || Rect(x, y, 20f, 14f, 22f, 82f)) return Ink;
            if (Segment(x, y, 34f, 30f, 150f, 78f, 1.8f) || Segment(x, y, 150f, 78f, 138f, 79f, 1.8f) || Segment(x, y, 150f, 78f, 144f, 68f, 1.8f))
                return new Color(0.85f, 0.25f, 0.2f);
            for (int i = 0; i < 5; i++)
                if (Rect(x, y, 34f + i * 27f, 16f, 50f + i * 27f, 26f + i * 9f)) return new Color(0.3f, 0.65f, 0.45f);
            return new Color(0.96f, 0.97f, 0.98f);
        }

        /// <summary>A grumpy cat on a pink background.</summary>
        private static Color CatPixel(float x, float y)
        {
            float m = Mathf.Abs(x - 96f); // the face is symmetric
            Color fur = new Color(0.98f, 0.72f, 0.35f);

            if (Disc(m, y, 17f, 58f, 9f, 10f))
            {
                if (y > 62f) return Ink; // heavy eyelids
                return Disc(m, y, 15f, 56f, 3.5f, 5f) ? Ink : new Color(0.75f, 0.95f, 0.5f);
            }
            if (Disc(m, y, 0f, 45f, 4.5f, 3.2f)) return new Color(0.9f, 0.4f, 0.45f);
            if (Segment(m, y, 0f, 42f, 0f, 37f, 1f) || Segment(m, y, 0f, 37f, 12f, 30f, 1.5f)) return Ink;
            if (Segment(m, y, 22f, 42f, 52f, 47f, 0.8f) || Segment(m, y, 22f, 38f, 52f, 36f, 0.8f)) return Ink;
            if (Disc(m, y, 0f, 52f, 40f, 34f))
            {
                if (y > 72f && m < 14f && Mathf.Repeat(m + 2f, 8f) < 3.5f) return new Color(0.85f, 0.5f, 0.2f);
                return fur;
            }

            // Ears: triangles from the crown.
            float ear = (y - 70f) / 32f;
            if (ear > 0f && ear < 1f && m > 14f + ear * 12f && m < 40f - ear * 8f)
                return m > 20f + ear * 9f && m < 34f - ear * 5f && ear < 0.75f ? new Color(0.95f, 0.6f, 0.65f) : fur;

            return ((int)(x / 12f) + (int)(y / 12f)) % 2 == 0 ? new Color(0.98f, 0.62f, 0.8f) : new Color(0.95f, 0.54f, 0.74f);
        }

        /// <summary>A chart that falls through the floor, and a happy face.</summary>
        private static Color CrashPixel(float x, float y)
        {
            bool line = Segment(x, y, 14f, 84f, 48f, 92f, 4f) || Segment(x, y, 48f, 92f, 74f, 62f, 4f) || Segment(x, y, 74f, 62f, 94f, 72f, 4f)
                || Segment(x, y, 94f, 72f, 128f, 14f, 4f) || Segment(x, y, 128f, 14f, 110f, 22f, 4f) || Segment(x, y, 128f, 14f, 131f, 34f, 4f);
            if (line) return new Color(1f, 0.25f, 0.2f);

            if (Disc(x, y, 156f, 66f, 25f, 25f))
            {
                float m = Mathf.Abs(x - 156f);
                if (Disc(m, y, 9f, 73f, 3.5f, 5f)) return Ink;
                if (Disc(x, y, 156f, 62f, 16f, 14f) && y < 62f) return y < 53f ? new Color(0.9f, 0.35f, 0.35f) : Ink;
                return new Color(1f, 0.85f, 0.2f);
            }
            if (Mathf.Repeat(x, 24f) < 1f || Mathf.Repeat(y, 18f) < 1f) return new Color(0.16f, 0.26f, 0.4f);
            return new Color(0.07f, 0.12f, 0.22f);
        }

        /// <summary>A portrait of the boss with a clown nose and a wig.</summary>
        private static Color ClownBossPixel(float x, float y)
        {
            float m = Mathf.Abs(x - 96f);
            if (Disc(m, y, 0f, 53f, 7f, 7f)) return Disc(x, y, 94f, 56f, 2f, 2f) ? Color.white : new Color(0.93f, 0.12f, 0.15f);

            // Glasses, moustache, smile.
            bool rim = Disc(m, y, 13f, 65f, 9.5f, 8f);
            if (rim) return Disc(m, y, 13f, 65f, 7.5f, 6f) ? (Disc(m, y, 13f, 65f, 2.5f, 3f) ? Ink : Color.white) : Ink;
            if (m < 5f && y > 64f && y < 66.5f) return Ink;
            if (Disc(m, y, 8f, 44f, 10f, 3.5f)) return new Color(0.7f, 0.7f, 0.72f);
            if (Disc(x, y, 96f, 40f, 15f, 11f) && y < 38f) return y < 33f ? new Color(0.85f, 0.15f, 0.2f) : Color.white;
            if (Disc(m, y, 21f, 50f, 5f, 4f)) return new Color(0.98f, 0.5f, 0.5f);
            if (Disc(m, y, 0f, 55f, 29f, 33f)) return new Color(0.96f, 0.8f, 0.69f);

            // Wig: three fluffy balls on each side.
            if (Disc(m, y, 32f, 60f, 14f, 13f)) return new Color(0.25f, 0.75f, 0.95f);
            if (Disc(m, y, 28f, 78f, 14f, 13f)) return new Color(0.95f, 0.35f, 0.75f);
            if (Disc(m, y, 9f, 88f, 15f, 12f)) return new Color(0.4f, 0.85f, 0.4f);

            if (Disc(m, y, 0f, 2f, 48f, 24f))
                return m < 5f ? new Color(0.95f, 0.8f, 0.2f) : m < 13f ? Color.white : new Color(0.55f, 0.3f, 0.8f);

            // Rays in the background.
            float angle = Mathf.Atan2(y - 54f, x - 96f) * Mathf.Rad2Deg;
            return Mathf.Repeat(angle, 30f) < 15f ? new Color(1f, 0.86f, 0.3f) : new Color(1f, 0.72f, 0.2f);
        }
    }
}
