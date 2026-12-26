using System;
using UnityEngine;

namespace Medieval
{
    /// 橋：石拱橋與木棧橋。橋身座標 z 從一岸走到另一岸，兩端都埋進河岸裡
    public static partial class Structures
    {
        const float Water = 0f;

        public static SB Bridge(BridgeSeg s, int idx) { return s.kind == 1 ? TimberBridge(s, idx) : StoneBridge(s, idx); }

        static float Len2(BridgeSeg s) { var d = s.b - s.a; return (float)Math.Sqrt(d.x * d.x + d.z * d.z); }

        static SB StoneBridge(BridgeSeg s, int idx)
        {
            var b = new SB(); float L = Len2(s); var r = new Rng(idx * 31 + 5); const float W = 3.7f, Ab = 3.2f; // 半寬、橋台長
            float Y(float z) { return s.Y(Math.Max(0, Math.Min(1, z / L))) - s.a.y; }
            float wl = Water - s.a.y; int ns = Math.Max(1, (int)Math.Round((L - Ab * 2) / 12.5f)); float span = (L - Ab * 2) / ns; const float PW = 2.3f; const int K = 12;
            Vector3 P(float x, float y, float z) { return new Vector3(x, y, z); }
            // 橋面：分段順著拱起的弧度，中間石板、兩側水溝
            int dn = Math.Max(4, (int)(L / 2.5f)); for (int i = -1; i <= dn; i++)
            {
                float z0 = i < 0 ? -2.2f : i * L / dn, z1 = i < 0 ? 0 : i == dn ? L + 2.2f : (i + 1) * L / dn; float y0 = Y(z0), y1 = Y(z1); if (i < 0) y0 -= .05f; if (i == dn) y1 -= .05f;
                b.Tint(i % 2 == 0 ? 0xf0ece4 : 0xe4ddd2); b.Face(P(-W + .4f, y0, z0), P(-W + .4f, y1, z1), P(W - .4f, y1, z1), P(W - .4f, y0, z0), P(0, 1, 0), L_Cobble);
                for (int k = -1; k <= 1; k += 2)
                {   // 護牆：外側、內側、壓頂石
                    float xi = k * (W - .42f), xo = k * W; float h = 1.02f; b.White(); b.Face(P(xo, y0 - .9f, z0), P(xo, y0 + h, z0), P(xo, y1 + h, z1), P(xo, y1 - .9f, z1), P(k, 0, 0), L_Brick); b.Face(P(xi, y0 - .1f, z0), P(xi, y0 + h, z0), P(xi, y1 + h, z1), P(xi, y1 - .1f, z1), P(-k, 0, 0), L_Brick);
                    b.Tint(0xd8d2c6); float ci = xi - k * .09f, co = xo + k * .12f, h2 = h + .19f; b.Face(P(ci, y0 + h2, z0), P(co, y0 + h2, z0), P(co, y1 + h2, z1), P(ci, y1 + h2, z1), P(0, 1, 0), L_Cobble); b.solid = false; b.Face(P(ci, y0 + h, z0), P(ci, y0 + h2, z0), P(ci, y1 + h2, z1), P(ci, y1 + h, z1), P(-k, 0, 0), L_Cobble); b.Face(P(co, y0 + h, z0), P(co, y0 + h2, z0), P(co, y1 + h2, z1), P(co, y1 + h, z1), P(k, 0, 0), L_Cobble); b.Face(P(ci, y0 + h, z0), P(co, y0 + h, z0), P(co, y1 + h, z1), P(ci, y1 + h, z1), P(0, -1, 0), L_Cobble); b.solid = true;
                    // 橋面下方一道突出的石線
                    b.solid = false; b.Tint(0xc8c0b2); float so = xo + k * .14f; b.Face(P(so, y0 - .34f, z0), P(so, y0 - .12f, z0), P(so, y1 - .12f, z1), P(so, y1 - .34f, z1), P(k, 0, 0), L_Brick); b.Face(P(xo, y0 - .12f, z0), P(so, y0 - .12f, z0), P(so, y1 - .12f, z1), P(xo, y1 - .12f, z1), P(0, 1, 0), L_Brick); b.Face(P(xo, y0 - .34f, z0), P(so, y0 - .34f, z0), P(so, y1 - .34f, z1), P(xo, y1 - .34f, z1), P(0, -1, 0), L_Brick); b.solid = true;
                }
            }
            b.White();
            // 拱圈
            for (int i = 0; i < ns; i++)
            {
                float c = Ab + (i + .5f) * span, rad = (span - PW) / 2, spring = Math.Min(wl + .35f, Y(c) - 2.2f), crown = Y(c) - 1.15f, rise = Math.Max(.8f, crown - spring);
                float A(float z) { float u = Math.Max(-1, Math.Min(1, (z - c) / rad)); return spring + rise * (float)Math.Pow(1 - Math.Pow(Math.Abs(u), 2.15), .5); }
                for (int k = 0; k < K; k++)
                {
                    float a0 = (float)Math.PI * k / K, a1 = (float)Math.PI * (k + 1) / K, z0 = c - rad * (float)Math.Cos(a0), z1 = c - rad * (float)Math.Cos(a1), y0 = A(z0), y1 = A(z1);
                    b.Tint(0xb4aea4); b.Face(P(-W, y0, z0), P(-W, y1, z1), P(W, y1, z1), P(W, y0, z0), P(0, -1, (c - (z0 + z1) / 2) * .3f), L_Brick);
                    for (int q = -1; q <= 1; q += 2)
                    {
                        b.White(); b.Face(P(q * W, y0, z0), P(q * W, Y(z0) - .34f, z0), P(q * W, Y(z1) - .34f, z1), P(q * W, y1, z1), P(q, 0, 0), L_Brick);
                        // 拱石：一塊一塊的楔形石，深淺交錯
                        var n0 = new Vector3(0, rad * (float)Math.Sin(a0) + .2f, -rise * (float)Math.Cos(a0)).normalized; var n1 = new Vector3(0, rad * (float)Math.Sin(a1) + .2f, -rise * (float)Math.Cos(a1)).normalized; float th = k == K / 2 || k == K / 2 - 1 ? .78f : .62f, xo = q * (W + .10f);
                        var p0 = P(xo, y0, z0); var p1 = P(xo, y1, z1); var t0 = p0 + n0 * th; var t1 = p1 + n1 * th; t0.y = Math.Min(t0.y, Y(t0.z) - .36f); t1.y = Math.Min(t1.y, Y(t1.z) - .36f); b.solid = false; b.Tint(k % 2 == 0 ? 0xe2dccf : 0xcac3b5); b.Face(p0, t0, t1, p1, P(q, 0, 0), L_Cobble); var io = P(-q * .10f, 0, 0); b.Face(t0, t0 + io, t1 + io, t1, n0, L_Cobble); b.Face(p0, p0 + io, p1 + io, p1, n0 * -1, L_Cobble); b.solid = true;
                    }
                }
                // 拱腳兩側補到墩子
                foreach (int e in new[] { -1, 1 }) for (int q = -1; q <= 1; q += 2) { float z0 = c + e * rad, z1 = c + e * span / 2; b.White(); b.Face(P(q * W, spring - .2f, z0), P(q * W, Y(z0) - .34f, z0), P(q * W, Y(z1) - .34f, z1), P(q * W, spring - .2f, z1), P(q, 0, 0), L_Brick); }
            }
            // 橋墩：迎水面做成尖角，頂上斜石
            for (int i = 1; i < ns; i++)
            {
                float z = Ab + i * span, top = Math.Min(wl + .4f, Y(z) - 2f); b.Tint(0xc4beb2); b.BoxB(0, wl - 11, z, W * 2, top - wl + 11, PW, L_Brick); float hi = top + Math.Min(2.2f, (Y(z) - top) * .55f);
                for (int q = -1; q <= 1; q += 2) { var tip = P(q * (W + 1.7f), 0, z); Vector3 At(Vector3 v, float y) { v.y = y; return v; } var l0 = P(q * W, 0, z - PW / 2); var l1 = P(q * W, 0, z + PW / 2); float bo = wl - 11; b.Face(At(l0, bo), At(l0, hi - .9f), At(tip, hi - .9f), At(tip, bo), P(q, 0, -1), L_Brick); b.Face(At(l1, bo), At(l1, hi - .9f), At(tip, hi - .9f), At(tip, bo), P(q, 0, 1), L_Brick); b.Tint(0xd8d2c6); b.Tri(At(l0, hi - .9f), At(tip, hi - .9f), P(q * W, hi + .3f, z), P(q, 1, -1), L_Cobble); b.Tri(At(l1, hi - .9f), At(tip, hi - .9f), P(q * W, hi + .3f, z), P(q, 1, 1), L_Cobble); b.Tint(0xc4beb2); }
            }
            // 橋台與翼牆
            for (int e = 0; e < 2; e++)
            {
                float z = e == 0 ? 0 : L, dir = e == 0 ? 1 : -1, y = Y(z); b.White(); float mz = z + dir * (Ab / 2 - 1.4f); b.BoxB(0, y - 12, mz, W * 2 - .06f, 11.55f, Ab + 2.6f, L_Brick);
                for (int q = -1; q <= 1; q += 2)
                {
                    b.Push(Mat.T(q * (W - .15f), 0, z - dir * 2.0f) * Mat.RY(q * dir * -28)); b.BoxB(q * .1f, y - 7, -dir * 1.9f, .62f, 7.55f, 4.4f, L_Brick); b.Tint(0xd8d2c6); b.BoxB(q * .1f, y + .55f, -dir * 1.9f, .80f, .18f, 4.5f, L_Cobble); b.White(); b.Pop();
                    // 橋頭柱
                    b.Tint(0xdad4c8); b.BoxB(q * (W - .16f), y - 2.5f, z - dir * 1.9f, 1.12f, 4.35f, 1.12f, L_Brick); b.Tint(0xc8c0b2); b.BoxB(q * (W - .16f), y + 1.85f, z - dir * 1.9f, 1.36f, .22f, 1.36f, L_Cobble); b.Taper(P(q * (W - .16f), y + 2.07f, z - dir * 1.9f), P(q * (W - .16f), y + 2.65f, z - dir * 1.9f), 1.1f, 1.1f, .18f, .18f, L_Cobble); b.White();
                }
                // 只有橋頭右手邊那根柱子掛燈，燈在護牆外側，不擋路
                { float x = dir * (W - .16f), lz = z - dir * 1.9f, o = Math.Sign(x); b.solid = false; b.Tint(0x3c3e46); b.Box(x + o * .82f, y + 1.62f, lz, .55f, .07f, .07f, L_Metal); b.Box(x + o * 1.02f, y + 1.46f, lz, .05f, .28f, .05f, L_Metal); b.White(); HangingLight(b,x+o*1.02f,y+1.06f,lz,.58f); b.solid = true; b.Lamp(x + o * 1.02f, y + 1.1f, lz, 13, 1.25f, .8f, .4f); }
            }
            return b;
        }
        const int L_Cobble = L.Cobble, L_Brick = L.Brick, L_Metal = L.Metal, L_Fire = L.Fire;

        static SB TimberBridge(BridgeSeg s, int idx)
        {
            var b = new SB(); float ln = Len2(s); var r = new Rng(idx * 17 + 3); const float W = 2.9f; float Y(float z) { return s.Y(Math.Max(0, Math.Min(1, z / ln))) - s.a.y; } float wl = Water - s.a.y; Vector3 P(float x, float y, float z) { return new Vector3(x, y, z); }
            // 橋底只遮住板縫。碰撞沿板面連續鋪到兩岸，避免腳踩進板縫或陷到橋底。
            const float plankCenter = -.05f, thickness = .12f, top = plankCenter + thickness / 2;
            b.solid = false;
            b.Tint(0x4a3828);
            b.proxy = new MB();
            int dn = Math.Max(1, (int)(ln / 2.5f));
            for (int i = -1; i <= dn; i++)
            {
                float z0 = i < 0 ? -2 : i * ln / dn, z1 = i == dn ? ln + 2 : (i + 1) * ln / dn;
                float y0 = Y(z0), y1 = Y(z1);
                b.Face(P(-W, y0 - .10f, z0), P(-W, y1 - .10f, z1),
                    P(W, y1 - .10f, z1), P(W, y0 - .10f, z0), Vector3.up, L.Plank);
                b.proxy.Face(P(-W, y0 + top, z0), P(-W, y1 + top, z1),
                    P(W, y1 + top, z1), P(W, y0 + top, z0), Vector3.up, L.Plank);
            }
            // 一片一片的橋板，長短與顏色都不同
            int pc = (int)((ln + 3) / .46f);
            for (int i = 0; i < pc; i++)
            {
                float z = -1.4f + i * .46f, y = Y(z);
                int sh = 150 + r.Int(60);
                b.tint = new Color32((byte)sh, (byte)(sh * .80f), (byte)(sh * .60f), 255);
                float tilt = (Y(z + .2f) - Y(z - .2f)) / .4f;
                b.Push(Mat.T(r.Range(-.08f, .08f), y + plankCenter, z) * Mat.RX(-tilt * 57.3f) * Mat.RY(r.Range(-1.2f, 1.2f)));
                b.Box(0, 0, 0, W * 2 + r.Range(.1f, .4f), thickness, .42f, L.Plank);
                b.Pop();
            }
            b.solid = true;
            int nb = Math.Max(2, (int)Math.Round(ln / 6.5f)); for (int i = 0; i < nb; i++) for (int k = -1; k <= 1; k++) { float z0 = i * ln / nb, z1 = (i + 1) * ln / nb; b.solid = false; b.Tint(0x6a4a30); b.Limb(P(k * 2.2f, Y(z0) - .36f, z0 - .1f), P(k * 2.2f, Y(z1) - .36f, z1 + .1f), .30f, .36f, .30f, .36f, L.Bark); b.solid = true; }
            for (int i = 0; i <= nb; i++)
            {
                float z = i * ln / nb, y = Y(z); b.Tint(0x7a5636); bool end = i == 0 || i == nb;
                for (int k = -1; k <= 1; k += 2) { b.Push(Mat.T(k * 2.35f, wl - 7, z) * Mat.RZ(k * (end ? 0 : 3.2f))); b.Cyl(k * (end ? 0 : .42f), 0, 0, .25f, .22f, y - wl + 7 - .30f, 8, L.Bark, L.Plank); b.Pop(); b.Tint(0x86603c); b.BoxB(k * (W - .06f), y - .5f, z, .20f, 1.72f, .20f, L.Plank); b.solid = false; b.BoxB(k * (W - .06f), y + 1.22f, z, .28f, .10f, .28f, L.Plank); b.solid = true; b.Tint(0x7a5636); }
                b.solid = false; b.Limb(P(-2.9f, y - .58f, z), P(2.9f, y - .58f, z), .28f, .28f, .28f, .28f, L.Bark); if (!end) { b.Tint(0x6a4a30); b.Limb(P(-2.5f, wl + .5f, z + .24f), P(2.3f, y - .8f, z + .24f), .16f, .12f, .16f, .12f, L.Plank); b.Limb(P(2.5f, wl + .5f, z - .24f), P(-2.3f, y - .8f, z - .24f), .16f, .12f, .16f, .12f, L.Plank); } b.solid = true;
                if (i < nb) { float z1 = (i + 1) * ln / nb, y1 = Y(z1), zm = (z + z1) / 2, ym = Y(zm); b.Tint(0x8a6440); for (int k = -1; k <= 1; k += 2) { float x = k * (W - .06f); b.Limb(P(x, y + 1.05f, z), P(x, y1 + 1.05f, z1), .13f, .15f, .13f, .15f, L.Plank); b.Limb(P(x, y + .50f, z), P(x, y1 + .50f, z1), .09f, .12f, .09f, .12f, L.Plank); b.Limb(P(x, y - .55f, z), P(x + k * .0f, ym - .50f, zm), .15f, .15f, .15f, .15f, L.Plank); } }
            }
            // 橋頭石座
            b.White(); for (int e = 0; e < 2; e++) { float z = e == 0 ? -.4f : ln + .4f; b.BoxB(0, Y(z) - 8, z, W * 2 + 1.2f, 7.72f, 2.4f, L_Brick); }
            for (int e = 0; e < 2; e++) { float dir = e == 0 ? 1 : -1, x = dir * (W + .22f), z = e == 0 ? -.7f : ln + .7f, y = Y(z), o = Math.Sign(x); b.Tint(0x6b4a30); b.BoxB(x, y - 1.5f, z, .24f, 4.4f, .24f, L.Plank); b.solid = false; b.Box(x + o * .34f, y + 2.74f, z, .80f, .12f, .12f, L.Plank); b.Limb(P(x, y + 2.2f, z), P(x + o * .5f, y + 2.70f, z), .08f, .08f, .08f, .08f, L.Plank); b.White(); HangingLight(b,x+o*.64f,y+2.32f,z,.69f); b.solid = true; b.Lamp(x + o * .64f, y + 2.3f, z, 13, 1.25f, .8f, .4f); }
            return b;
        }
    }
}
