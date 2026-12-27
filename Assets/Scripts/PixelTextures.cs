using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 貼圖陣列中的圖層編號
    public static class L
    {
        public const int Grass = 0, Dirt = 1, Sand = 2, Rock = 3, Snow = 4, Autumn = 5, Swamp = 6, Wheat = 7, Cobble = 8,
            Brick = 9, DarkBrick = 10, Plaster = 11, Plank = 12, Bark = 13, Thatch = 14, Tile = 15, Leaf = 16, Pine = 17,
            Window = 18, Door = 19, Cloth = 20, Metal = 21, Flat = 22, Fur = 23, Scale = 24, Tuft = 25, Flower = 26,
            WheatTuft = 27, Reed = 28, Fire = 29, Membrane = 30, Rune = 31, Mail = 32, Leather = 33, LeafCard = 34, PineCard = 35, Birch = 36, Rag = 37, Quilt = 38, Etch = 39, Count = 40;
        public static bool Cut(int l) { return l >= Tuft && l <= Reed || l == LeafCard || l == PineCard || l == Rag; }
    }

    /// 所有 32x32 像素貼圖都由程式繪製（每 2 公尺一格，等於每公尺 16 個像素）。
    public static class PixelTextures
    {
        public const int S = 32;

        static Color32 C(int hex, byte a = 255)
        {
            return new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, a);
        }
        static Color32 Mul(Color32 c, float f)
        {
            return new Color32((byte)Math.Max(0, Math.Min(255, c.r * f)), (byte)Math.Max(0, Math.Min(255, c.g * f)),
                (byte)Math.Max(0, Math.Min(255, c.b * f)), c.a);
        }
        static float TN(int x, int y, int cell, int seed)
        {
            // 可無縫拼接的雜訊
            int n = S / cell;
            float fx = (float)x / cell, fy = (float)y / cell;
            int xi = (int)fx, yi = (int)fy;
            float tx = fx - xi, ty = fy - yi;
            tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
            float a = Noise.Hash(xi % n, yi % n, seed), b = Noise.Hash((xi + 1) % n, yi % n, seed);
            float c = Noise.Hash(xi % n, (yi + 1) % n, seed), d = Noise.Hash((xi + 1) % n, (yi + 1) % n, seed);
            float t = a + (b - a) * tx;
            return t + (c + (d - c) * tx - t) * ty;
        }
        static Color32 Pick(Color32[] p, float t)
        {
            return p[Math.Max(0, Math.Min(p.Length - 1, (int)(t * p.Length)))];
        }

        static Color32[] Speckle(int seed, int cell, float grain, params int[] pal)
        {
            var p = new Color32[pal.Length];
            for (int i = 0; i < p.Length; i++) p[i] = C(pal[i]);
            var o = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float t = TN(x, y, cell, seed) * 0.65f + TN(x, y, 2, seed + 5) * 0.35f;
                    t = (t - 0.5f) * 1.5f + 0.5f + (Noise.Hash(x, y, seed + 9) - 0.5f) * grain;
                    o[y * S + x] = Pick(p, t);
                }
            return o;
        }

        static Color32[] Bricks(int seed, int bw, int bh, int mortar, params int[] pal)
        {
            var o = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int row = y / bh;
                    int xo = (x + (row % 2) * (bw / 2)) % S;
                    int col = xo / bw;
                    int lx = xo % bw, ly = y % bh;
                    if (lx == 0 || ly == 0) { o[y * S + x] = C(mortar); continue; }
                    var c = C(pal[(int)(Noise.Hash(col, row, seed) * pal.Length)]);
                    if (ly == bh - 1) c = Mul(c, 1.13f);
                    else if (ly == 1) c = Mul(c, 0.86f);
                    if (Noise.Hash(x, y, seed + 3) > 0.9f) c = Mul(c, 0.88f);
                    o[y * S + x] = c;
                }
            return o;
        }

        public static Color32[][] Generate()
        {
            var t = new Color32[L.Count][];
            t[L.Grass] = Speckle(1, 8, 0.45f, 0x54853f, 0x5f9346, 0x6c9f4d, 0x7bab57);
            t[L.Dirt] = Speckle(2, 8, 0.5f, 0x7a5836, 0x8c6840, 0x9b764a, 0xaa8556);
            t[L.Sand] = Speckle(3, 16, 0.4f, 0xbfa66e, 0xccb47c, 0xd8c28c);
            t[L.Rock] = Speckle(4, 8, 0.3f, 0x62646f, 0x74767f, 0x868890, 0x9a9ba0);
            t[L.Snow] = Speckle(5, 16, 0.25f, 0xc2cfe2, 0xd0dbea, 0xdde5f0);
            t[L.Autumn] = Speckle(6, 8, 0.55f, 0x8f7a34, 0xa88a3a, 0xbb8a38, 0xcb7434);
            t[L.Swamp] = Speckle(7, 8, 0.45f, 0x46523a, 0x525f3e, 0x5f6c44, 0x6e7446);
            t[L.Wheat] = Speckle(8, 4, 0.5f, 0xb98f34, 0xcfa43f, 0xdfb84c, 0xedcb62);
            for (int y = 0; y < S; y++) if (y % 8 < 2) for (int x = 0; x < S; x++) t[L.Wheat][y * S + x] = Mul(t[L.Wheat][y * S + x], 0.8f);

            // 鵝卵石
            {
                var o = new Color32[S * S];
                int[] pal = { 0x85827e, 0x94918b, 0xa39f97, 0x787672 };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float b1 = 99, b2 = 99; int id = 0;
                        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                            {
                                int cx = x / 8 + i, cy = y / 8 + j;
                                int wx = (cx + 4) % 4, wy = (cy + 4) % 4;
                                float px = cx * 8 + 1.5f + Noise.Hash(wx, wy, 71) * 5f, py = cy * 8 + 1.5f + Noise.Hash(wx, wy, 72) * 5f;
                                float d = Math.Abs(px - x) * 0.6f + Math.Abs(py - y) * 0.6f + (float)Math.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) * 0.5f;
                                if (d < b1) { b2 = b1; b1 = d; id = wx + wy * 4; } else if (d < b2) b2 = d;
                            }
                        o[y * S + x] = b2 - b1 < 1.1f ? C(0x5b574f) : Mul(C(pal[(id * 7 + id / 3) % 4]), Noise.Hash(x, y, 73) > 0.85f ? 1.08f : 1f);
                    }
                t[L.Cobble] = o;
            }

            t[L.Brick] = Bricks(9, 16, 8, 0x6f6a66, 0xa7a19a, 0x9a958f, 0xb3aca3, 0x8f8b88);
            t[L.DarkBrick] = Bricks(10, 16, 8, 0x3f4442, 0x6c7270, 0x626866, 0x78807a, 0x66705f);
            for (int i = 0; i < S * S; i++) if (TN(i % S, i / S, 8, 88) > 0.68f && Noise.Hash(i, 3, 5) > 0.35f) t[L.DarkBrick][i] = C(Noise.Hash(i, 4, 5) > 0.5f ? 0x5c7a44 : 0x4d6a3c);

            t[L.Plaster] = Speckle(11, 16, 0.3f, 0xd8c8a6, 0xe3d5b5, 0xece0c4);
            // 木板
            {
                var o = new Color32[S * S];
                int[] pal = { 0x8a5f38, 0x7d5431, 0x966a40, 0x84593a };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        int r = y / 8;
                        var c = C(pal[r % 4]);
                        float g = TN((x + r * 11) % S, (y * 4) % S, 8, 12 + r);
                        c = Mul(c, 0.86f + g * 0.3f);
                        if (y % 8 == 0) c = C(0x4a3120);
                        else if ((x + r * 13) % 32 == 0) c = C(0x553a26);
                        o[y * S + x] = c;
                    }
                t[L.Plank] = o;
            }
            // 樹皮
            {
                var o = new Color32[S * S];
                int[] pal = { 0x4b3524, 0x5d432d, 0x6d5036, 0x7b5c40 };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float g = TN(x, (y / 4 + x * 5) % S, 4, 13) * 0.4f + Noise.Hash(x, y / 6, 14) * 0.6f;
                        o[y * S + x] = C(pal[Math.Min(3, (int)(g * 4))]);
                    }
                t[L.Bark] = o;
            }
            // 茅草屋頂
            {
                var o = new Color32[S * S];
                int[] pal = { 0x9c7a3a, 0xb28c44, 0xc49d50, 0xd2ae60 };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float g = Noise.Hash(x, (y + (x * 3) % 5) / 6, 15) * 0.8f + Noise.Hash(x, y, 16) * 0.2f;
                        var c = C(pal[Math.Min(3, (int)(g * 4))]);
                        int k = (y + (int)(Noise.Hash(x, y / 8, 17) * 3)) % 8;
                        if (k == 0) c = C(0x74592a);
                        o[y * S + x] = c;
                    }
                t[L.Thatch] = o;
            }
            // 屋瓦（近白色，可染色）
            {
                var o = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        int r = y / 8; int xo = (x + (r % 2) * 4) % S; int lx = xo % 8, ly = y % 8;
                        float f = 0.78f + Noise.Hash(xo / 8, r, 18) * 0.2f;
                        if (ly == 0 || (ly == 1 && (lx == 0 || lx == 7))) f = 0.45f;
                        else if (lx == 0) f *= 0.72f;
                        else if (ly == 2) f *= 1.12f;
                        byte v = (byte)Math.Min(255, 255 * f);
                        o[y * S + x] = new Color32(v, v, v, 255);
                    }
                t[L.Tile] = o;
            }
            t[L.Leaf] = Speckle(19, 4, 0.9f, 0x8c8c8c, 0xb0b0b0, 0xd2d2d2, 0xf4f4f4);
            t[L.Pine] = Speckle(20, 4, 0.8f, 0x808080, 0xa8a8a8, 0xc8c8c8, 0xe8e8e8);
            // 窗戶
            {
                var o = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        bool fr = x < 4 || x > 27 || y < 4 || y > 27 || (x > 13 && x < 18) || (y > 13 && y < 18);
                        o[y * S + x] = fr ? C(0x5a3d26, 0) : C((x + y) % 13 < 3 ? 0xffe9a8 : 0xf0c266);
                        if (fr) o[y * S + x].a = 254; // 254 = 不發光
                    }
                t[L.Window] = o;
            }
            // 門
            {
                var o = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        var c = Mul(C(0x74492a), 0.85f + Noise.Hash(x / 5, 0, 21) * 0.3f);
                        if (x % 5 == 0) c = C(0x46291a);
                        if (x < 2 || x > 29 || y > 29) c = C(0x3a2417);
                        if ((y > 5 && y < 9) || (y > 22 && y < 26)) c = C(0x55565c);
                        if (x > 23 && x < 27 && y > 13 && y < 18) c = C(0xd9b24c);
                        o[y * S + x] = c;
                    }
                t[L.Door] = o;
            }
            t[L.Cloth] = new Color32[S * S];
            t[L.Metal] = new Color32[S * S];
            t[L.Flat] = new Color32[S * S];
            t[L.Fur] = Speckle(23, 4, 0.7f, 0xc4c4c4, 0xd8d8d8, 0xe8e8e8, 0xf6f6f6);
            t[L.Scale] = new Color32[S * S];
            t[L.Membrane] = new Color32[S * S];
            t[L.Rune] = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = y * S + x;
                    byte v = (byte)(((x + y) % 2 == 0 ? 236 : 218) + (int)(TN(x, y, 8, 24) * 18));
                    t[L.Cloth][i] = new Color32(v, v, v, 255);
                    v = (byte)(190 + (int)(TN(x, y, 4, 25) * 50) + ((x + y * 2) % 11 == 0 ? 15 : 0));
                    t[L.Metal][i] = new Color32(v, v, (byte)Math.Min(255, v + 6), 255);
                    v = (byte)(240 + (int)(Noise.Hash(x, y, 26) * 15));
                    t[L.Flat][i] = new Color32(v, v, v, 255);
                    int r = y / 4, lx = (x + (r % 2) * 2) % 4, ly = y % 4;
                    v = (byte)(ly == 0 ? 150 : lx == 0 ? 176 : ly == 3 ? 250 : 220);
                    t[L.Scale][i] = new Color32(v, v, v, 255);
                    v = (byte)(200 + (int)(TN(x, y, 8, 27) * 45) - (x % 16 == 0 ? 40 : 0));
                    t[L.Membrane][i] = new Color32(v, v, v, 255);
                    bool g = (x > 13 && x < 18 && y > 4 && y < 28) || (Math.Abs(x - 15.5f) + Math.Abs(y - 16) > 7 && Math.Abs(x - 15.5f) + Math.Abs(y - 16) < 10);
                    t[L.Rune][i] = g ? C(0x8ff4ff) : new Color32(98, 102, 114, 254);
                    float f = TN(x, y, 8, 30);
                    if (t[L.Fire] == null) t[L.Fire] = new Color32[S * S];
                    t[L.Fire][i] = f > 0.6f ? C(0xfff2a0) : f > 0.38f ? C(0xffb43c) : C(0xf4702a);
                }
            // 舊鎖甲槽改用霧面鍛鋼，保留裝備與存檔的材質編號。
            t[L.Mail] = new Color32[S * S]; t[L.Leather] = new Color32[S * S]; t[L.Rag] = t[L.Quilt] = t[L.Cloth]; t[L.Etch] = t[L.Metal];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    byte v = (byte)(162 + 14 * TN(x, y, 8, 74));
                    t[L.Mail][y * S + x] = new Color32(v, v, (byte)(v + 2), 255);
                    float g = TN(x, y, 4, 61) * 0.6f + Noise.Hash(x, y, 62) * 0.4f;
                    v = (byte)(176 + g * 70); if (y % 16 == 0 || x % 16 == 0) v = 120; else if ((y % 16 == 2 && x % 2 == 0) || (x % 16 == 2 && y % 2 == 0)) v = 244;
                    t[L.Leather][y * S + x] = new Color32(v, v, v, 255);
                }
            t[L.Tuft] = Blades(40, 17, 0x5f9346, 0x6c9f4d, 0x8dbb62, 0);
            t[L.Flower] = Blades(41, 8, 0x5f9346, 0x6c9f4d, 0x7bab57, 1);
            t[L.WheatTuft] = Blades(42, 13, 0xb98f34, 0xd9b04a, 0xf0d070, 2);
            t[L.Reed] = Blades(43, 9, 0x55663a, 0x6d7a44, 0x8a8c50, 3);
            t[L.LeafCard] = t[L.Leaf]; t[L.PineCard] = t[L.Pine]; t[L.Birch] = t[L.Plaster];
            return t;
        }

        static Color32[] Blades(int seed, int count, int dark, int mid, int light, int kind)
        {
            var o = new Color32[S * S];
            var baseC = C(mid, 0);
            for (int i = 0; i < o.Length; i++) o[i] = baseC;
            var r = new Rng(seed);
            for (int b = 0; b < count; b++)
            {
                float x = 2 + r.Next() * 27;
                float h = kind == 0 ? r.Range(9, 24) : kind == 1 ? r.Range(12, 25) : r.Range(20, 30);
                float lean = r.Range(-0.25f, 0.25f);
                var c = r.Next();
                for (int y = 0; y < h; y++)
                {
                    int px = (int)(x + lean * y * y / h);
                    if (px < 0 || px >= S - 1) continue;
                    var col = y < h * 0.35f ? C(dark) : y < h * 0.75f ? C(mid) : C(light);
                    o[y * S + px] = col;
                    if (y < h * 0.6f) o[y * S + px + 1] = Mul(col, 0.9f);
                }
                int tx = (int)(x + lean * h), ty = (int)h;
                if (kind == 1)
                {
                    int fc = c < 0.36f ? 0xf4f0ff : c < 0.62f ? 0xf4d45a : c < 0.84f ? 0x9a86d8 : 0xd8606e;
                    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                            if (tx + i >= 0 && tx + i < S && ty + j >= 0 && ty + j < S)
                                o[(ty + j) * S + tx + i] = i == 0 && j == 0 ? C(0xffb52e) : C(fc);
                }
                if (kind == 2 || kind == 3)
                    for (int j = -6; j <= 0; j++) for (int i = 0; i <= 1; i++)
                            if (tx + i >= 0 && tx + i < S && ty + j >= 0 && ty + j < S)
                                o[(ty + j) * S + tx + i] = kind == 2 ? C((j + i) % 2 == 0 ? 0xf0d070 : 0xc99c3c) : C(0x6a4226);
            }
            return o;
        }

        /// 由顏色推算凹凸、光滑度與金屬度：RG 法線、B 光滑、A 金屬
        public static Color32[][] Materials(Color32[][] tex)
        {
            var o = new Color32[L.Count][];
            float[] bump = new float[L.Count], sm = new float[L.Count], me = new float[L.Count];
            for (int i = 0; i < L.Count; i++) { bump[i] = 0.8f; sm[i] = 0.12f; }
            void Set(int l, float b, float s, float m) { bump[l] = b; sm[l] = s; me[l] = m; }
            Set(L.Grass, 0.9f, 0.16f, 0); Set(L.Dirt, 1.1f, 0.10f, 0); Set(L.Sand, 0.6f, 0.26f, 0); Set(L.Rock, 1.9f, 0.30f, 0); Set(L.Snow, 0.7f, 0.50f, 0); Set(L.Autumn, 0.9f, 0.14f, 0);
            Set(L.Swamp, 1.0f, 0.42f, 0); Set(L.Wheat, 0.9f, 0.18f, 0); Set(L.Cobble, 2.4f, 0.40f, 0); Set(L.Brick, 2.6f, 0.26f, 0); Set(L.DarkBrick, 2.4f, 0.34f, 0); Set(L.Plaster, 1.0f, 0.14f, 0);
            Set(L.Plank, 1.9f, 0.34f, 0); Set(L.Bark, 2.2f, 0.16f, 0); Set(L.Thatch, 1.6f, 0.18f, 0); Set(L.Tile, 1.7f, 0.50f, 0); Set(L.Leaf, 0.9f, 0.34f, 0); Set(L.Pine, 0.9f, 0.28f, 0);
            Set(L.Window, 0.5f, 0.94f, 0); Set(L.Door, 1.7f, 0.36f, 0); Set(L.Cloth, 0.8f, 0.03f, 0); Set(L.Metal, 0.30f, 0.80f, 1); Set(L.Flat, 0.3f, 0.05f, 0); Set(L.Fur, 0.7f, 0.0f, 0);
            Set(L.Scale, 1.3f, 0.30f, 0); Set(L.Membrane, 0.5f, 0.08f, 0); Set(L.Rune, 1.0f, 0.60f, 0); Set(L.Mail, .18f, .38f, .86f); Set(L.Leather, 1.0f, 0.26f, 0); Set(L.Etch, 0.3f, 0.6f, 1); Set(L.Rag, 0.8f, 0.03f, 0); Set(L.Quilt, 0.8f, 0.03f, 0);
            for (int l = 0; l < L.Count; l++)
            {
                var c = tex[l]; var m = new Color32[S * S];
                float H(int x, int y) { var q = c[((y + S) % S) * S + (x + S) % S]; return (q.r * 0.3f + q.g * 0.59f + q.b * 0.11f) / 255f; }
                bool cut = l >= L.Tuft && l <= L.Reed || l == L.Fire;
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = cut ? 0 : (H(x - 1, y) - H(x + 1, y)) * bump[l], dy = cut ? 0 : (H(x, y - 1) - H(x, y + 1)) * bump[l];
                        float inv = 1f / (float)Math.Sqrt(dx * dx + dy * dy + 1); var q = c[y * S + x];
                        float s = sm[l] * (0.72f + 0.42f * H(x, y)), mt = me[l];
                        if (l == L.Window && q.a < 255) { s = 0.3f; }
                        if (l == L.Door && Math.Abs(q.r - q.b) < 12 && q.r > 70) { s = 0.7f; mt = 1; }
                        m[y * S + x] = new Color32((byte)(127.5f + 127 * dx * inv), (byte)(127.5f + 127 * dy * inv), (byte)Math.Min(255, 255 * s), (byte)(255 * mt));
                    }
                o[l] = m;
            }
            return o;
        }

        // ---------------- 實拍素材烘成的高解析圖層 ----------------
        public static int Drop; public const int T = 256; static byte[] baked;
        // TEX2 stores two consecutive RGBA blocks per layer: colour first, then
        // tangent normal XY / smoothness / metal (height on paving layer 8).
        public static void Load(byte[] d) { baked = d; }
        /// 把 32x32 的程式貼圖放大成 256，並換上烘好的圖層
        public static Color32[][] Expand(Color32[][] src, bool data)
        {
            const int k = T / S; var o = new Color32[L.Count][];
            for (int l = 0; l < L.Count; l++) { var q = new Color32[T * T]; var c = src[l]; for (int y = 0; y < T; y++) for (int x = 0; x < T; x++) q[y * T + x] = c[y / k * S + x / k]; o[l] = q; }
            // 新材質覆寫色彩、法線、光澤與金屬度，不再取用舊烘焙的環孔。
            SatinSteel(o[L.Mail], data);
            if (baked == null) return o; int n = baked[6] | baked[7] << 8, p = 8; bool v2 = baked[3] == (byte)'2'; int s0 = baked[4] | baked[5] << 8;
            for (int i = 0; i < n; i++) { int l = baked[p] | baked[p + 1] << 8, s = s0; p += 2; if (v2) { s = baked[p] | baked[p + 1] << 8; p += 2; } int sz = s * s * 4, b0 = p + (data ? sz : 0), f = T / s; p += sz * 2; if (l >= L.Count || l == L.Mail) continue; var q = o[l]; for (int y = 0; y < T; y++) for (int x = 0; x < T; x++) { int b = b0 + (y / f * s + x / f) * 4; q[y * T + x] = new Color32(baked[b], baked[b + 1], baked[b + 2], baked[b + 3]); } }
            return o;
        }

        static void SatinSteel(Color32[] pixels, bool data)
        {
            // 緩慢變化的鍛面與細拉絲。更細的刮痕交給近距離共用著色器。
            for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
            {
                float grain = Noise.Hash(x / 8, y, 627) - .5f;
                float a = x * (2f * Mathf.PI / T), b = y * (2f * Mathf.PI / T);
                float forge = .55f * Mathf.Sin(3*a + 2*b + Mathf.Sin(5*b))
                            + .45f * Mathf.Sin(4*b - 2*a + Mathf.Cos(7*a));
                byte v = (byte)(170 + 9*forge + 6*grain);
                pixels[y*T+x] = data
                    ? new Color32((byte)(128+2*forge), (byte)(128+5*grain),
                        (byte)(98+10*forge+9*grain), 221)
                    : new Color32(v, v, (byte)(v+2), 255);
            }
        }

        // 共用微表面：RG 為切線擾動、B 為鍛面粗糙度、A 為細磨痕。
        // 只在載入時生成，設計成可循環的 UV，角色移動時紋理不會滑動。
        public static Texture2D FinishMap()
        {
            const int n=256, mask=n-1;
            var rng=new System.Random(8519);
            float Rand() => (float)rng.NextDouble()-.5f;
            var heights=new float[n*n];
            var grain=new float[n*n];
            var wear=new float[n*n];
            int Id(int x,int y) => (y&mask)*n+(x&mask);
            void Layer(int w,int h,float weight)
            {
                var nodes=new float[w*h];
                for(int i=0;i<nodes.Length;i++)nodes[i]=Rand();
                float At(int x,int y) => nodes[(y%h)*w+x%w];
                for(int y=0;y<n;y++)
                for(int x=0;x<n;x++)
                {
                    float u=x*w/(float)n,v=y*h/(float)n;
                    int a=(int)u,b=(int)v;
                    u-=a;v-=b;u=u*u*(3-2*u);v=v*v*(3-2*v);
                    grain[Id(x,y)]+=weight*Mathf.Lerp(
                        Mathf.Lerp(At(a,b),At(a+1,b),u),Mathf.Lerp(At(a,b+1),At(a+1,b+1),u),v);
                }
            }
            Layer(7,7,.69f);Layer(19,17,.36f);Layer(44,38,.22f);Layer(10,164,.33f);
            for(int i=0;i<470;i++)
            {
                int x=rng.Next(n),y=rng.Next(n),len=rng.Next(5,58);
                float slope=Rand()*(i%9==0?1.6f:.13f),depth=.14f+.68f*(float)rng.NextDouble();
                for(int j=0;j<len;j++)
                {
                    float v=y+slope*j;
                    int row=Mathf.FloorToInt(v);
                    float s=depth*Mathf.Sin(Mathf.PI*j/len);
                    wear[Id(x+j,row)]+=s*(1-(v-row));
                    wear[Id(x+j,row+1)]+=s*(v-row);
                }
            }
            for(int i=0;i<heights.Length;i++)heights[i]=grain[i]-.35f*wear[i]+.077f*Rand();
            var pixels=new Color32[n*n];
            byte Pack(float v)=>(byte)Mathf.RoundToInt(255*Mathf.Clamp01(v));
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                int i=Id(x,y);
                pixels[i]=new Color32(Pack(.5f+heights[Id(x-1,y)]-heights[Id(x+1,y)]),
                    Pack(.5f+heights[Id(x,y-1)]-heights[Id(x,y+1)]),Pack(.5f+grain[i]),Pack(wear[i]));
            }
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true) {
                name="ForgedFinish",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear };
            tex.SetPixels32(pixels);tex.Apply(true,true);
            return tex;
        }

        public static Texture2DArray BuildArray(Color32[][] layers, bool data = false)
        {
            var arr = new Texture2DArray(T>>Drop, T>>Drop, L.Count, TextureFormat.RGBA32, true, data) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat, anisoLevel = 2, name = "PixelAtlas" }; var res = new List<Color32[]>[L.Count];
            System.Threading.Tasks.Parallel.For(0, L.Count, l =>
            {
                var mips = new List<Color32[]>(); var cur = layers[l]; int size = T; bool cut = !data && L.Cut(l); float cover = 0; if (cut) { foreach (var c in cur) if (c.a > 127) cover++; cover /= cur.Length; }
                while (true)
                {
                    mips.Add(cur); if (size == 1) break; int ns = size / 2; var nx = new Color32[ns * ns];
                    for (int y = 0; y < ns; y++) for (int x = 0; x < ns; x++)
                        {
                            Color32 a = cur[y * 2 * size + x * 2], b = cur[y * 2 * size + x * 2 + 1], c = cur[(y * 2 + 1) * size + x * 2], d = cur[(y * 2 + 1) * size + x * 2 + 1];
                            nx[y * ns + x] = new Color32((byte)((a.r + b.r + c.r + d.r + 2) / 4), (byte)((a.g + b.g + c.g + d.g + 2) / 4), (byte)((a.b + b.b + c.b + d.b + 2) / 4), (byte)((a.a + b.a + c.a + d.a + 2) / 4));
                        }
                    if (cut && ns > 1)
                    {
                        // 鏤空貼圖縮小時保留原本的疏密
                        var al = new int[256]; foreach (var c in nx) al[c.a]++; int need = (int)(cover * nx.Length), th = 255, sum = 0; while (th > 1 && sum < need) { sum += al[th]; th--; } float k = 128f / Mathf.Max(1, th + 1); var sc = new Color32[nx.Length]; for (int i = 0; i < nx.Length; i++) { sc[i] = nx[i]; sc[i].a = (byte)Mathf.Clamp(nx[i].a * k, 0, 255); } mips.Add(null); cur = nx; size = ns; mips[mips.Count - 1] = sc; if (size == 1) break; cutNext(ref cur, ref size, mips, cover); break;
                    }
                    cur = nx; size = ns;
                }
                res[l] = mips;
            });
            for (int l = 0; l < L.Count; l++) for (int m = Drop; m < res[l].Count; m++) arr.SetPixels32(res[l][m], l, m-Drop);
            arr.Apply(false, true); return arr;
        }
        static void cutNext(ref Color32[] cur, ref int size, List<Color32[]> mips, float cover)
        {
            while (size > 1)
            {
                int ns = size / 2; var nx = new Color32[ns * ns]; for (int y = 0; y < ns; y++) for (int x = 0; x < ns; x++) { Color32 a = cur[y * 2 * size + x * 2], b = cur[y * 2 * size + x * 2 + 1], c = cur[(y * 2 + 1) * size + x * 2], d = cur[(y * 2 + 1) * size + x * 2 + 1]; nx[y * ns + x] = new Color32((byte)((a.r + b.r + c.r + d.r + 2) / 4), (byte)((a.g + b.g + c.g + d.g + 2) / 4), (byte)((a.b + b.b + c.b + d.b + 2) / 4), (byte)((a.a + b.a + c.a + d.a + 2) / 4)); }
                var al = new int[256]; foreach (var c in nx) al[c.a]++; int need = Math.Max(1, (int)(cover * nx.Length)), th = 255, sum = 0; while (th > 1 && sum < need) { sum += al[th]; th--; } float k = 128f / Mathf.Max(1, th + 1); var sc = new Color32[nx.Length]; for (int i = 0; i < nx.Length; i++) { sc[i] = nx[i]; sc[i].a = (byte)Mathf.Clamp(nx[i].a * k, 0, 255); } mips.Add(sc); cur = nx; size = ns;
            }
        }
    }
}
