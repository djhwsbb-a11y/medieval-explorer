using System;

namespace Medieval
{
    /// 自製雜訊：可在背景執行緒使用，每次產生的世界都相同。
    public static class Noise
    {
        public static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(s * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                return (h & 0xffffff) / 16777216f;
            }
        }

        public static float N(float x, float y, int s)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            fy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s);
            float c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            float t = a + (b - a) * fx;
            return t + (c + (d - c) * fx - t) * fy;
        }

        public static float Fbm(float x, float y, int oct, int s)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            for (int i = 0; i < oct; i++)
            {
                sum += N(x, y, s + i * 17) * amp;
                norm += amp;
                amp *= 0.5f;
                float nx = x * 1.62f - y * 1.18f + 11.3f;
                y = x * 1.18f + y * 1.62f + 5.7f;
                x = nx;
            }
            return sum / norm;
        }

        public static float Ridge(float x, float y, int oct, int s)
        {
            float sum = 0, amp = 0.5f, norm = 0, prev = 1;
            for (int i = 0; i < oct; i++)
            {
                float n = 1f - Math.Abs(N(x, y, s + i * 31) * 2f - 1f);
                n *= n;
                sum += n * amp * prev;
                norm += amp;
                prev = 0.35f + 0.65f * n;
                amp *= 0.5f;
                float nx = x * 1.62f - y * 1.18f + 3.1f;
                y = x * 1.18f + y * 1.62f + 9.2f;
                x = nx;
            }
            return sum / norm;
        }
    }

    /// 簡單的可重現亂數。
    public class Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)seed * 2654435761u + 12345u; if (s == 0) s = 1; Next(); Next(); }
        public float Next()
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xffffff) / 16777216f;
        }
        public float Range(float a, float b) { return a + (b - a) * Next(); }
        public int Int(int n) { return Math.Min(n - 1, (int)(Next() * n)); }
        public bool Chance(float p) { return Next() < p; }
    }
}
