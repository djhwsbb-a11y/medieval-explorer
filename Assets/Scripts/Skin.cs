using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 蒙皮模型：由人體表面往外長出布料、皮革、鎖甲與板甲，並依骨架彎曲
    public class Skin
    {
        public readonly MB mb; public Func<int, int, int> paint; public Func<int, bool> skip; public readonly List<BoneWeight> w = new List<BoneWeight>(); public readonly BodyMesh m; public float bulk; public bool gripL, gripR, raw, hero; readonly List<(int a, int b)> neck = new List<(int, int)>(); int neck0;
        /// 標記脖子、肩膀周圍的零件：第一人稱時不顯示
        public void NeckBegin() { neck0 = mb.v.Count; } public void NeckEnd() { neck.Add((neck0, mb.v.Count)); }
        /// 第一人稱用的身體：拿掉肩頸與上臂，只留胸口以下和前臂
        public MB FirstPersonBody(out List<BoneWeight> ow)
        {
            var o = new MB { ts = 1f }; o.v.AddRange(mb.v); o.n.AddRange(mb.n); o.uv.AddRange(mb.uv); o.c.AddRange(mb.c); ow = new List<BoneWeight>(w); while (ow.Count < o.v.Count) ow.Add(new BoneWeight { weight0 = 1 }); var cut = new bool[mb.v.Count]; foreach (var (a, b) in neck) for (int i = a; i < b; i++) cut[i] = true;
            for (int i = 0; i < cut.Length; i++) { var p = mb.v[i]; float x = Math.Abs(p.x); if (p.y > 1.385f && x < Sh + .055f || p.y > 1.27f && x > .19f && x < Sh + .055f) cut[i] = true; }
            for (int i = 0; i < mb.t.Count; i += 3) { int a = mb.t[i], b = mb.t[i + 1], c = mb.t[i + 2]; if (cut[a] || cut[b] || cut[c]) continue; o.t.Add(a); o.t.Add(b); o.t.Add(c); }
            // 胸口開口封起來，低頭才不會看穿
            var r = Trunk(1.375f, .03f); int k0 = o.v.Count; Vector4 u = mb.uv.Count > 0 ? mb.uv[0] : default; for (int i = 0; i <= 24; i++) { float an = i * 6.28318f / 24; var q = i == 24 ? new Vector3(0, 1.365f, (r.y + r.z) / 2) : new Vector3((float)Math.Sin(an) * (r.x + .012f), 1.362f, (r.y + r.z) / 2 + (float)Math.Cos(an) * ((r.y - r.z) / 2 + .022f)); o.v.Add(q); o.n.Add(new Vector3(0, 1, 0)); o.uv.Add(new Vector4(q.x, q.z, L.Cloth, 0)); o.c.Add(new Color32(34, 31, 28, 0)); ow.Add(BW(Motion.Torso, 1)); }
            for (int i = 0; i < 24; i++) { o.t.Add(k0 + 24); o.t.Add(k0 + i); o.t.Add(k0 + (i + 1) % 24); } return o;
        }

        /// 換成整套模型（保留最前面的脖子皮膚）
        public int skinV; public void Replace(Mod q) { int n = skinV; mb.v.RemoveRange(n, mb.v.Count - n); mb.n.RemoveRange(n, mb.n.Count - n); mb.uv.RemoveRange(n, mb.uv.Count - n); mb.c.RemoveRange(n, mb.c.Count - n); if (w.Count > n) w.RemoveRange(n, w.Count - n); mb.t.RemoveAll(i => false); int k = 0; while (k + 2 < mb.t.Count && mb.t[k] < n && mb.t[k + 1] < n && mb.t[k + 2] < n) k += 3; mb.t.RemoveRange(k, mb.t.Count - k); mb.solidT.Clear(); neck.Clear(); Append(q); }
        public void Append(Mod q)
        {
            int o = mb.v.Count; while (w.Count < o) w.Add(default); var white = new Color32(255, 255, 255, 0); for (int i = 0; i < q.p.Length; i++) { var vertex=q.p[i];
                if(q.name=="c_paladin" || q.name=="c_darkknight")
                    vertex=m.Fit(vertex,q.b[i*3],q.w[i*3]/255f,q.b[i*3+1],q.w[i*3+1]/255f,q.b[i*3+2],q.w[i*3+2]/255f);
                mb.v.Add(vertex); mb.n.Add(q.n[i]); mb.uv.Add(q.uv[i]); mb.c.Add(white); w.Add(BW(q.b[i * 3], q.w[i * 3] / 255f, q.b[i * 3 + 1], q.w[i * 3 + 1] / 255f, q.b[i * 3 + 2], q.w[i * 3 + 2] / 255f)); }
            foreach (int t in q.t) mb.t.Add(o + t);
        }
        public float Sh, El, Wr; public Skin(BodyMesh b, float bulkOffset, MB into = null) { mb = into ?? new MB { ts = 1f }; m = b; bulk = bulkOffset; if (b.joint == null) return; Sh = Math.Abs(b.joint[Motion.ArmL].x); El = Math.Abs(b.joint[Motion.ForeL].x); Wr = Math.Abs(b.joint[Motion.HandL].x); }
        public static float S(float a, float b, float x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }
        public bool Arm(int i) { return m.reg[i] == 1 || m.reg[i] == 2; }
        public float Ax(int i) { return Math.Abs((m.pc ?? m.p)[i].x); }
        public Vector3 P(int i) { return m.p[i]; }
        static BoneWeight BW(int a, float wa, int b = 0, float wb = 0, int c = 0, float wc = 0) { return new BoneWeight { boneIndex0 = a, weight0 = wa, boneIndex1 = b, weight1 = wb, boneIndex2 = c, weight2 = wc }; }

        /// mask：在範圍內為正的距離，邊緣會切齊並收邊。rigid：整片固定在某根骨頭（板甲）
        public void Shell(Func<int, float> mask, Func<int, float> off, int layer, int tint, int rigid = -1, float floor = -1, int trim = -1, float trimW = 0.012f, bool rim = true, float shade = 0.42f, float band = 1e9f)
        {
            if (trim >= 0) { Shell(mask, i => off(i) + .0025f, layer == L.Mail ? L.Metal : layer, trim, rigid, floor, -1, 0, false, shade, trimW); trim = -1; }
            while (w.Count < mb.v.Count) w.Add(default);
            int n = m.p.Length; var k = new float[n]; for (int i = 0; i < n; i++) k[i] = mask(i); var map = new int[n]; for (int i = 0; i < n; i++) map[i] = -1; var edge = new Dictionary<long, int>();
            float tr = tint >> 16 & 255, tg = tint >> 8 & 255, tb = tint & 255; bool tm = false; float us = layer == L.Mail ? 2.2f : 1; float qr = trim >> 16 & 255, qg = trim >> 8 & 255, qb = trim & 255;
            bool dr = m.pc != null && !raw; Vector3 Pos(int i) { if (dr) return m.pc[i]; bool g = m.reg[i] == 1 ? gripL : m.reg[i] == 2 && gripR; return g ? m.p2[i] : m.p[i]; } Vector3 Nor(int i) { if (dr) return m.nc[i]; bool g = m.reg[i] == 1 ? gripL : m.reg[i] == 2 && gripR; return g ? m.n2[i] : m.n[i]; }
            int Add(Vector3 p, Vector3 nn, Vector2 uv, float ao, BoneWeight bw, float d, int src = -1)
            {
                if (paint != null && src >= 0) { int q = paint(src, tint); tr = q >> 16 & 255; tg = q >> 8 & 255; tb = q & 255; }
                if (floor > -0.5f && p.y < floor) { p.y = floor; } float f = 1 - shade + shade * ao; bool t = tm && d < trimW; mb.v.Add(p); mb.n.Add(nn); mb.uv.Add(new Vector4(uv.x * us, uv.y * us, layer, mb.emis)); mb.c.Add(new Color32((byte)Math.Min(255, (t ? qr : tr) * f), (byte)Math.Min(255, (t ? qg : tg) * f), (byte)Math.Min(255, (t ? qb : tb) * f), 0)); w.Add(bw); return mb.v.Count - 1;
            }
            BoneWeight Wt(int i) { return rigid >= 0 ? BW(rigid, 1) : BW(m.b[i, 0], m.w[i, 0], m.b[i, 1], m.w[i, 1], m.b[i, 2], m.w[i, 2]); }
            int Vx(int i) { if (map[i] < 0) { var nn = Nor(i); map[i] = Add(Pos(i) + nn * (off(i) + bulk * (Arm(i) && Ax(i) > Wr - .02f || m.reg[i] == 5 ? 0 : 1)), nn, m.uv[i], m.ao[i], Wt(i), k[i], i); } return map[i]; }
            int Ed(int a, int b, bool hi)
            {
                if (a > b) { int s = a; a = b; b = s; } float lv = hi ? band : 0; long key = (long)a << 20 | (uint)b | (hi ? 1L << 50 : 0); if (edge.TryGetValue(key, out int e)) return e; float u = (k[a] - lv) / (k[a] - k[b]); var nn = Nor(a) + (Nor(b) - Nor(a)) * u; nn = nn / (float)Math.Sqrt(nn.x * nn.x + nn.y * nn.y + nn.z * nn.z + 1e-9f); float o = off(a) + (off(b) - off(a)) * u + bulk * (m.reg[a] == 5 || Arm(a) && Ax(a) > Wr - .02f ? 0 : 1);
                e = Add(Pos(a) + (Pos(b) - Pos(a)) * u + nn * o, nn, m.uv[a] + (m.uv[b] - m.uv[a]) * u, m.ao[a] + (m.ao[b] - m.ao[a]) * u, Wt(u < 0.5f ? a : b), 0); edge[key] = e; if (rigid < 0) { var x = Wt(a); var y = Wt(b); w[e] = Lerp(x, y, u); } return e;
            }
            var seg = new List<(int, int, float)>(); var poly = new int[10]; int pn;
            for (int i = 0; i < m.t.Length; i += 3)
            {
                if (skip != null && (skip(m.t[i]) || skip(m.t[i + 1]) || skip(m.t[i + 2]))) continue;
                int e0 = -1; pn = 0; for (int q = 0; q < 3; q++)
                {
                    int a = m.t[i + q], b = m.t[i + (q + 1) % 3]; float ka = k[a], kb = k[b]; if (ka > 0 && ka < band) poly[pn++] = Vx(a); bool c0 = ka > 0 != kb > 0, c1 = ka < band != kb < band; if (!c0 && !c1) continue; bool up = kb > ka;
                    for (int z = 0; z < 2; z++) { bool hi = up ? z == 1 : z == 0; if (!(hi ? c1 : c0)) continue; int x = Ed(a, b, hi); poly[pn++] = x; if (!hi) { if (e0 < 0) e0 = x; else seg.Add((e0, x, off(a))); } }
                }
                for (int q = 2; q < pn; q++) T(poly[0], poly[q - 1], poly[q]);
            }
            // 收邊：把邊緣往內折，看起來有厚度
            if (rim) foreach (var (x, y, of) in seg) { int In(int e) { mb.v.Add(mb.v[e] - mb.n[e] * (of * 0.95f + 0.004f)); mb.n.Add(mb.n[e]); mb.uv.Add(mb.uv[e]); var c = mb.c[e]; mb.c.Add(new Color32((byte)(c.r * .55f), (byte)(c.g * .55f), (byte)(c.b * .55f), 0)); w.Add(w[e]); return mb.v.Count - 1; } int p = In(x), q = In(y); T(x, p, q); T(x, q, y); T(x, q, p); T(x, y, q); }
        }
        static BoneWeight Lerp(BoneWeight a, BoneWeight b, float u)
        {
            Span<float> f = stackalloc float[40]; f.Clear(); f[a.boneIndex0] += a.weight0 * (1 - u); f[a.boneIndex1] += a.weight1 * (1 - u); f[a.boneIndex2] += a.weight2 * (1 - u); f[b.boneIndex0] += b.weight0 * u; f[b.boneIndex1] += b.weight1 * u; f[b.boneIndex2] += b.weight2 * u;
            int i0 = 0, i1 = 0, i2 = 0; float w0 = -1, w1 = -1, w2 = -1; for (int i = 0; i < 40; i++) { float x = f[i]; if (x > w0) { w2 = w1; i2 = i1; w1 = w0; i1 = i0; w0 = x; i0 = i; } else if (x > w1) { w2 = w1; i2 = i1; w1 = x; i1 = i; } else if (x > w2) { w2 = x; i2 = i; } } float t = w0 + w1 + w2; return BW(i0, w0 / t, i1, w1 / t, i2, w2 / t);
        }
        void T(int a, int b, int c) { mb.t.Add(a); mb.t.Add(b); mb.t.Add(c); }

        /// 自由繪製（裙襬等），再依位置給權重
        public void Free(Action<MB> draw, Func<Vector3, BoneWeight> f) { draw(mb); while (w.Count < mb.v.Count) w.Add(f(mb.v[w.Count])); }
        public static BoneWeight Dress(Vector3 p) { float u = S(.98f, .55f, p.y) * .60f, k = S(-.17f, .17f, p.x); return BW(Motion.Hips, 1 - u, Motion.LegR, u * k, Motion.LegL, u * (1 - k)); }
        /// 裙襬：越低越跟著左右腿擺動
        public static BoneWeight Skirt(Vector3 p) { float u = S(.96f, .72f, p.y) * .74f, k = S(-.09f, .09f, p.x), lo = S(.50f, .12f, p.y) * .30f; u -= lo * .3f; return BW(Motion.Hips, 1 - u, Motion.LegR, u * k, Motion.LegL, u * (1 - k)); }

        public static Matrix4x4 BindOf(BodyMesh m, int b) { return Matrix4x4.TRS(m.joint[b], Motion.Bind[b], Vector3.one); }
        /// 固定在骨頭上的零件（護肩、扣環）併入同一個網格
        public void Rigid(MB s, int bone)
        {
            var q = Motion.Bind[bone]; var j = m.joint[bone]; int o = mb.v.Count; for (int i = 0; i < s.v.Count; i++) { mb.v.Add(q * s.v[i] + j); mb.n.Add(q * s.n[i]); mb.uv.Add(s.uv[i]); mb.c.Add(s.c[i]); w.Add(BW(bone, 1)); } foreach (int t in s.t) mb.t.Add(o + t);
        }
        Vector3[] Q { get { return m.pc ?? m.p; } }
        public float SurfZ(float x, float y) { var q = Q; float z = 0, b = 1e9f; for (int i = 0; i < q.Length; i++) { if (m.n[i].z < .2f) continue; float d = (q[i].x - x) * (q[i].x - x) + (q[i].y - y) * (q[i].y - y); if (d < b) { b = d; z = q[i].z; } } return z + bulk; }
        public float Front(float y) { var q = Q; float z = 0; for (int i = 0; i < q.Length; i++) if (Math.Abs(q[i].y - y) < .025f && Math.Abs(q[i].x) < .04f) z = Math.Max(z, q[i].z); return z + bulk; }
        /// 軀幹截面（不含腋下與手臂）：半寬、前緣、後緣
        public Vector3 Trunk(float y, float h = .022f)
        {
            var q = Q; float x = 0, f = -9, b = 9; for (int i = 0; i < q.Length; i++) { if (Arm(i) || m.reg[i] == 5 || Math.Abs(q[i].y - y) > h) continue; float a = 0; for (int k = 0; k < 3; k++) { int o = m.b[i, k]; if (o == Motion.ArmL || o == Motion.ArmR) a += m.w[i, k]; } float ax = Math.Abs(q[i].x); if (a < .25f) x = Math.Max(x, ax); if (ax < .09f) { f = Math.Max(f, q[i].z); b = Math.Min(b, q[i].z); } }
            return new Vector3(x + bulk, f + bulk, b - bulk);
        }
        /// 剛好包住這個高度身體截面的橢圓（寬、深、前後中心）
        public Vector3 Ring(float y, float h = .035f)
        {
            var q = Q; float x = 0, f = -9, b = 9; for (int i = 0; i < q.Length; i++) { if (Arm(i) || Math.Abs(q[i].y - y) > h) continue; x = Math.Max(x, Math.Abs(q[i].x)); f = Math.Max(f, q[i].z); b = Math.Min(b, q[i].z); }
            if (x == 0) return new Vector3(.3f, .25f, 0); float c = (f + b) / 2, d = (f - b) / 2, s = 1; for (int i = 0; i < q.Length; i++) { if (Arm(i) || Math.Abs(q[i].y - y) > h) continue; float u = q[i].x / x, v = (q[i].z - c) / d; s = Math.Max(s, (float)Math.Sqrt(u * u + v * v)); } return new Vector3((x * s + bulk) * 2, (d * s + bulk) * 2, c);
        }
    }
}
