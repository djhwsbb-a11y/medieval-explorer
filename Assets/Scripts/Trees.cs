using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 有枝幹與葉簇的樹：0 近（完整枝葉）、1 中、2 遠
    public static class Trees
    {
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static int Mix(int a, int b, float k) { int F(int s) { int x = a >> s & 255, y = b >> s & 255; return (int)(x + (y - x) * k) << s; } return F(16) | F(8) | F(0); }
        /// 一片葉簇：cen 中心、dir 外側方向；法線由樹冠中心向外，讓整團葉子受光柔和
        static void Card(SB b, Vector3 cen, Vector3 dir, float size, float roll, int layer, Vector3 heart, float soft)
        {
            dir = dir.normalized; var side = Vector3.Cross(Math.Abs(dir.y) > .9f ? V(1, 0, 0) : V(0, 1, 0), dir).normalized; var up = Vector3.Cross(dir, side); double a = roll; var s = side * (float)Math.Cos(a) + up * (float)Math.Sin(a); var u = up * (float)Math.Cos(a) - side * (float)Math.Sin(a); s = s * (size * .5f); u = u * (size * .5f); int i0 = b.v.Count; b.Double(cen - s - u, cen - s + u, cen + s + u, cen + s - u, layer, true); for (int i = i0; i < b.v.Count; i++) b.n[i] = ((b.v[i] - heart).normalized * soft + dir * (1 - soft) + V(0, .25f, 0)).normalized;
        }
        static void Branch(SB b, Vector3 p0, Vector3 p1, float r0, float r1, int sides, float bow, int layer = L.Bark) { var m = (p0 + p1) * .5f + V(0, -bow, 0); b.Loft(new[] { p0, m, p1 }, new[] { r0 * 2, (r0 + r1), r1 * 2 }, new[] { r0 * 2, (r0 + r1), r1 * 2 }, layer, sides, null, -1, 1, false, false); }
        static void Core(SB b, Vector3 c, Vector3 r, int sub, int seed, int col) { b.Tint(col); int i0 = b.v.Count; b.Blob(c.x, c.y, c.z, r.x, r.y, r.z, sub, .22f, seed, L.Leaf); for (int i = i0; i < b.v.Count; i++) { var d = b.v[i] - c; b.n[i] = (V(d.x / r.x, d.y / r.y, d.z / r.z).normalized + V(0, .15f, 0)).normalized; } }

        /// 最遠景用的極簡樹形：十幾個三角形，整片森林鋪到地平線
        public static SB Far(int kind)
        {
            var b = new SB(); b.solid = false; int lo = kind == 2 ? 0x8a3412 : kind == 3 ? 0xb87a90 : kind == 8 ? 0x4e6a28 : kind == 5 ? 0x8fa3b4 : kind == 4 ? 0x3e3a30 : kind == 1 ? 0x1c3a24 : 0x274a1c, hi = kind == 2 ? 0xc8661e : kind == 3 ? 0xeab4c4 : kind == 8 ? 0x86a040 : kind == 5 ? 0xe4ecf4 : kind == 4 ? 0x5a5444 : kind == 1 ? 0x2f5834 : 0x4c7a2c;
            if (kind == 1 || kind == 5) { b.Tint(lo); b.Cyl(0, .9f, 0, 2.3f, .9f, 3.6f, 5, L.Pine); b.Tint(hi); b.Cyl(0, 3.9f, 0, 1.75f, 0, 5.0f, 5, L.Pine, -1, .5f); }
            else if (kind == 4) { b.Tint(lo); b.Cyl(0, 0, 0, .35f, .10f, 4.6f, 4, L.Bark); b.Tint(hi); b.Cyl(0, 2.6f, 0, 1.5f, .3f, 1.6f, 4, L.Leaf); }
            else { float R = kind == 8 ? 1.55f : 2.6f, y = kind == 8 ? 2.6f : 2.0f, h = kind == 8 ? 5.4f : 4.2f; b.Tint(lo); b.Cyl(0, y, 0, R * .55f, R, h * .42f, 6, L.Leaf); b.Tint(hi); b.Cyl(0, y + h * .42f, 0, R, R * .35f, h * .50f, 6, L.Leaf, L.Leaf, .3f); b.Tint(0x4a3826); b.Cyl(0, 0, 0, .3f, .25f, y + .2f, 3, L.Bark); }
            return b;
        }
        public static SB Make(int kind, int lod)
        {
            var b = new SB { solid = false }; var r = new Rng(kind * 31 + 7);
            if (kind == 0 || kind == 2 || kind == 3) Broad(b, kind, lod, r); else if (kind == 8) BirchTree(b, lod, r); else if (kind == 1 || kind == 5) Conifer(b, kind == 5, lod, r); else if (kind == 4) Dead(b, lod, r); else if (kind == 6) Bush(b, lod, r); else Boulder(b, lod); return b;
        }
        static void Broad(SB b, int kind, int lod, Rng r)
        {
            int lo, mid, hi; if (kind == 0) { lo = 0x4a6a2e; mid = 0x68893c; hi = 0x90ac54; } else if (kind == 2) { lo = 0x9a3e1c; mid = 0xc8602a; hi = 0xeca044; } else { lo = 0xc88098; mid = 0xe8a8ba; hi = 0xfcd6de; }
            int bark = kind == 3 ? 0xa89088 : 0xffffff; float H = 5.6f, R = 3.3f, RY = 2.6f; var heart = V(0, H - .5f, 0); int sd = lod == 0 ? 9 : lod == 1 ? 6 : 4; b.Tint(bark); b.solid = true;
            if (lod < 2) b.Loft(new[] { V(0, -.7f, 0), V(.02f, .25f, .02f), V(.10f, 1.3f, -.04f), V(.02f, 2.5f, .06f), V(-.06f, 3.7f, .02f) }, new[] { 1.55f, 1.0f, .76f, .64f, .42f }, new[] { 1.55f, .96f, .74f, .62f, .40f }, L.Bark, sd, null, -1, 1, false, false); else b.Cyl(0, -.6f, 0, .45f, .26f, 4.2f, 4, L.Bark); b.solid = false;
            var tips = new List<Vector3>();
            if (lod == 0) for (int i = 0; i < 5; i++) { double a = i * 1.257 + r.Range(-.25f, .25f); float el = i == 4 ? 1.25f : r.Range(.45f, .8f); var d = V((float)(Math.Cos(a) * Math.Cos(el)), (float)Math.Sin(el), (float)(Math.Sin(a) * Math.Cos(el))); var p0 = V(0, 2.0f + i * .36f, 0); var p1 = p0 + d * r.Range(2.1f, 2.8f); b.Tint(bark); Branch(b, p0, p1, .20f, .075f, 6, .16f); tips.Add(p1); for (int k = -1; k <= 1; k += 2) { var q = (p0 * .42f + p1 * .58f); double a2 = a + k * r.Range(.5f, .9f); var e = q + V((float)Math.Cos(a2) * 1.25f, r.Range(.7f, 1.3f), (float)Math.Sin(a2) * 1.25f); Branch(b, q, e, .085f, .03f, 5, .07f); tips.Add(e); } }
            b.sway = 24; if (lod < 2) { Core(b, V(0, H, 0), V(R * .60f, RY * .60f, R * .60f), 1, 3, Mix(lo, 0x101a08, .42f)); } else { Core(b, V(0, H, 0), V(R * .78f, RY * .80f, R * .78f), 1, 5, Mix(lo, mid, .40f)); }
            int n = lod == 0 ? 58 : lod == 1 ? 22 : 9; float cs = lod == 0 ? 2.05f : lod == 1 ? 3.0f : 3.7f; b.sway = 34;
            for (int i = 0; i < n; i++)
            {
                float y = 1 - 2 * (i + .5f) / n; if (y < -.72f) y = -.72f + .3f * r.Next(); float q = (float)Math.Sqrt(1 - y * y); double a = i * 2.39996 + r.Range(-.2f, .2f); var d = V((float)Math.Cos(a) * q, y, (float)Math.Sin(a) * q); float o = lod == 2 ? .74f : r.Range(.70f, 1.0f); var c = V(d.x * R * o, H + d.y * RY * o, d.z * R * o); if (lod == 0 && i < tips.Count) c = tips[i] + V(0, .25f, 0);
                float k = Math.Max(0, Math.Min(1, (c.y - (H - RY)) / (2 * RY))); k = k * .8f + r.Range(-.12f, .22f); b.Tint(k < .5f ? Mix(lo, mid, Math.Max(0, k * 2)) : Mix(mid, hi, Math.Min(1, k * 2 - 1))); float roll = r.Range(0, 3.14f); var fc = (d + V(r.Range(-.5f, .5f), r.Range(-.35f, .35f), r.Range(-.5f, .5f))).normalized; Card(b, c, fc, cs * r.Range(.82f, 1.15f), roll, L.LeafCard, heart, .78f); if (lod < 2) Card(b, c, Vector3.Cross(fc, V(.3f, 1, .2f)).normalized, cs * r.Range(.8f, 1.05f), roll, L.LeafCard, heart, .78f);
            }
            b.sway = 0;
        }
        static void BirchTree(SB b, int lod, Rng r)
        {
            int lo = 0x64803a, mid = 0x8aa848, hi = 0xb4cc68; b.White(); b.solid = true; if (lod < 2) b.Loft(new[] { V(0, -.6f, 0), V(.03f, .3f, 0), V(.12f, 2.6f, .06f), V(.02f, 5.0f, .10f), V(-.05f, 7.6f, 0) }, new[] { .62f, .42f, .33f, .23f, .07f }, new[] { .62f, .42f, .33f, .23f, .07f }, L.Birch, lod == 0 ? 8 : 5, null, -1, 1, false, false); else b.Cyl(0, -.6f, 0, .2f, .09f, 7.4f, 4, L.Birch); b.solid = false;
            var heart = V(0, 5.4f, 0); b.sway = 30; Core(b, V(0, 5.8f, 0), lod < 2 ? V(.8f, 1.6f, .8f) : V(1.4f, 2.5f, 1.4f), 1, 6, Mix(lo, 0x141c08, lod < 2 ? .4f : .05f)); int n = lod == 0 ? 40 : lod == 1 ? 15 : 4; float cs = lod == 0 ? 1.45f : lod == 1 ? 2.1f : 3.2f;
            for (int i = 0; i < n; i++) { float t = (i + r.Next()) / n, y = 3.0f + 5.2f * t, q = 1.75f * (float)Math.Sin(Math.PI * Math.Min(1, .22f + t * .80f)) * r.Range(.55f, 1.05f); if (lod == 2) q *= .3f; double a = i * 2.39996; var c = V((float)Math.Cos(a) * q, y, (float)Math.Sin(a) * q); if (lod == 0 && i % 3 == 0) { b.White(); byte sw = b.sway; b.sway = 0; Branch(b, V(.05f, y - .7f, .05f), c, .045f, .015f, 4, .05f, L.Birch); b.sway = sw; } b.sway = 38; b.Tint(t < .5f ? Mix(lo, mid, t * 2 * r.Range(.6f, 1.2f)) : Mix(mid, hi, (t * 2 - 1) * r.Range(.6f, 1.1f))); var d = (c - V(0, y - .2f, 0)); if (d.sqrMagnitude < .01f) d = V(1, .2f, 0); Card(b, c, d + V(0, r.Range(-.3f, .5f), 0), cs * r.Range(.85f, 1.2f), r.Range(0, 3.1f), L.LeafCard, heart, .75f); if (lod < 2) Card(b, c, Vector3.Cross(d, V(0, 1, .2f)), cs, r.Range(0, 3.1f), L.LeafCard, heart, .75f); } b.sway = 0;
        }
        static void Conifer(SB b, bool snow, int lod, Rng r)
        {
            int lo = snow ? 0x3e5e50 : 0x3a5a34, mid = snow ? 0x527464 : 0x4e7442, hi = snow ? 0x6a8a7c : 0x6a9052; const float H = 9.4f; b.Tint(0xd8c4b0); b.solid = true; if (lod < 2) b.Loft(new[] { V(0, -.7f, 0), V(0, .3f, 0), V(.04f, 4, .03f), V(0, H - .2f, 0) }, new[] { .95f, .62f, .40f, .05f }, new[] { .95f, .62f, .40f, .05f }, L.Bark, lod == 0 ? 7 : 5, null, -1, 1, false, false); else b.Cyl(0, -.6f, 0, .3f, .1f, 5, 4, L.Bark); b.solid = false; b.sway = 16;
            int core = Mix(lo, 0x0c140c, .25f); b.Tint(core); if (lod < 2) for (int i = 0; i < 3; i++) b.Cyl(0, 2.0f + i * 2.2f, 0, 1.05f - i * .30f, i == 2 ? 0 : .18f, 2.9f, 6, L.Pine, -1, i);
            else for (int i = 0; i < 4; i++) { float q = 2.35f - i * .52f; b.Tint(snow ? Mix(Mix(lo, hi, i * .3f), 0xe8f0fa, .40f + i * .06f) : Mix(lo, hi, .2f + i * .22f)); b.Cyl(0, 1.3f + i * 1.75f, 0, q, i == 3 ? 0 : q * .22f, 2.9f, 6, L.Pine, -1, i * .5f); }
            int nb = lod == 0 ? 60 : lod == 1 ? 26 : 0;
            for (int i = 0; i < nb; i++)
            {
                // 枝條沿樹幹螺旋而上：下層長而下垂，上層短而上揚
                float t = (i + .5f * r.Next()) / nb; t = (float)Math.Pow(t, .88f); float y = 1.5f + (H - 2.1f) * t, len = 2.75f * (float)Math.Pow(1 - t, .80f) + .42f; if (lod == 1) len *= 1.12f; double a = i * 2.39996 + r.Range(-.3f, .3f); float l = len * r.Range(.78f, 1.14f), droop = (.62f - .95f * t) * r.Range(.75f, 1.25f); var o = V((float)Math.Cos(a), 0, (float)Math.Sin(a)); var s = V(-o.z, 0, o.x); var p0 = V(0, y + .30f, 0) + o * .06f; var p1 = p0 + (o + V(0, -droop, 0)).normalized * l; float w = l * (lod == 1 ? .66f : .50f); int c = Mix(Mix(lo, mid, r.Next()), hi, t * .55f); int i0 = b.v.Count; var fold = V(0, -w * .42f, 0);
                for (int sdn = -1; sdn <= 1; sdn += 2) { b.Tint(snow ? Mix(c, 0xf2f7ff, r.Range(.45f, .85f)) : c); HalfCard(b, p0, p1, s * (sdn * w), fold, true); b.Tint(Mix(c, 0x0c140c, .22f)); HalfCard(b, p0, p1, s * (sdn * w), fold, false); }
                // 垂掛的小枝，從側面看也有厚度
                { var hang = V(0, -l * .34f, 0); int j0 = b.v.Count; b.Tint(snow ? Mix(c, 0xf2f7ff, r.Range(.10f, .45f)) : Mix(c, 0x0c140c, .08f)); b.Double(p0 + hang, p1 + hang * .45f, p1 - hang * .32f, p0 - hang * .55f, L.PineCard, true); for (int q = j0; q < b.v.Count; q += 4) for (int z = 0; z < 4; z++) { var v = b.v[q + z]; bool tip = (v - p1).sqrMagnitude < (v - p0).sqrMagnitude; bool lower = v.y < (tip ? p1.y : p0.y); var u = b.uv[q + z]; b.uv[q + z] = new Vector4(lower ? .06f : .94f, tip ? 1 : 0, u.z, u.w); } }
                for (int q = i0; q < b.v.Count; q++) b.n[q] = (o * .75f + V(0, .55f, 0)).normalized;
            }
            if (lod < 2) for (int k = 0; k < 2; k++) { b.Tint(snow ? Mix(hi, 0xf2f7ff, .7f) : hi); double a = k * 1.57; var s = V((float)Math.Cos(a), 0, (float)Math.Sin(a)) * .55f; int i0 = b.v.Count; b.Double(V(0, H - 1.9f, 0) - s, V(0, H + .35f, 0) - s, V(0, H + .35f, 0) + s, V(0, H - 1.9f, 0) + s, L.PineCard, true); for (int q = i0; q < b.v.Count; q++) b.n[q] = V(0, 1, 0); } b.sway = 0;
        }
        /// 半片枝葉：貼圖中線貼著枝條，外緣下折
        static void HalfCard(SB b, Vector3 p0, Vector3 p1, Vector3 side, Vector3 fold, bool top)
        {
            var a = p0; var c = p1; var d = p1 + side + fold; var e = p0 + side + fold; int i = b.v.Count; bool flip = Vector3.Cross(c - a, d - a).y < 0; if (flip == top) b.Quad(e, d, c, a, L.PineCard, true); else b.Quad(a, c, d, e, L.PineCard, true); float sgn = 1; for (int q = i; q < i + 4; q++) { var v = b.v[q]; bool mid = Near(v, b.m.P(a)) || Near(v, b.m.P(c)), tip = Near(v, b.m.P(c)) || Near(v, b.m.P(d)); var u = b.uv[q]; b.uv[q] = new Vector4(mid ? .5f : .5f + .5f * sgn, tip ? 1 : 0, u.z, u.w); }
        }
        static bool Near(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 1e-6f; }
        static void Dead(SB b, int lod, Rng r)
        {
            b.Tint(0xb0a898); b.solid = true; b.Loft(new[] { V(0, -.8f, 0), V(.05f, .4f, 0), V(.28f, 2.2f, .1f), V(.02f, 4.2f, .3f) }, new[] { 1.3f, .8f, .52f, .24f }, new[] { 1.3f, .8f, .5f, .24f }, L.Bark, lod == 0 ? 8 : 5, null, -1, 1, false, false); b.solid = false;
            for (int i = 0; i < (lod == 2 ? 4 : 8); i++) { double a = i * 2.2; var p0 = V(.2f - i * .02f, 1.7f + i * .32f, .08f + i * .02f); var p1 = p0 + V((float)Math.Cos(a) * r.Range(1.2f, 2f), r.Range(.5f, 1.4f), (float)Math.Sin(a) * r.Range(1.2f, 2f)); Branch(b, p0, p1, .12f, .04f, 5, -.12f); if (lod < 2) for (int k = -1; k <= 1; k += 2) Branch(b, (p0 + p1) * .5f, p1 + V((float)Math.Cos(a + k) * .8f, r.Range(-.2f, .7f), (float)Math.Sin(a + k) * .8f), .05f, .015f, 4, .06f); if (lod == 0 && i % 2 == 0) { b.sway = 30; b.Tint(0x8a9a6a); var m = p0 * .3f + p1 * .7f; var s = V((float)Math.Cos(a), 0, (float)Math.Sin(a)) * .4f; b.Double(m - s + V(0, -1.3f, 0), m - s, m + s, m + s + V(0, -1.3f, 0), L.Reed, true); b.sway = 0; b.Tint(0xb0a898); } }
        }
        static void Bush(SB b, int lod, Rng r)
        {
            b.sway = 16; Core(b, V(0, .5f, 0), V(.72f, .55f, .68f), lod == 0 ? 1 : 0, 2, 0x34481f); int n = lod == 0 ? 15 : lod == 1 ? 7 : 3; var h = V(0, .2f, 0); for (int i = 0; i < n; i++) { double a = i * 2.39996; float y = .25f + .75f * (i / (float)n), q = .85f * (float)Math.Sqrt(1 - .8f * i / n); b.Tint(Mix(0x567534, 0x8aa650, i / (float)n * r.Range(.6f, 1.2f))); var c = V((float)Math.Cos(a) * q, y, (float)Math.Sin(a) * q); Card(b, c, c - h, lod == 0 ? 1.0f : 1.6f, r.Range(0, 3), L.LeafCard, h, .7f); if (lod == 0) Card(b, c, Vector3.Cross(c - h, V(0, 1, .1f)), .95f, r.Range(0, 3), L.LeafCard, h, .7f); } b.sway = 0;
        }
        static void Boulder(SB b, int lod)
        {
            b.solid = true; b.White(); int s = lod == 0 ? 2 : lod == 1 ? 1 : 0; int i0 = b.v.Count; b.Blob(0, .25f, 0, 1.35f, .95f, 1.15f, s, .20f, 4, L.Rock, lod > 0); if (lod < 2) { b.Blob(.85f, .02f, .45f, .72f, .5f, .62f, s > 0 ? s - 1 : 0, .2f, 9, L.Rock, true); b.solid = false; b.Tint(0x9aa86a); b.Blob(-.15f, .62f, -.05f, .95f, .55f, .82f, s > 0 ? s - 1 : 0, .16f, 6, L.Grass); b.White(); } b.solid = true;
        }
    }
}
