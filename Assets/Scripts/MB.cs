using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 輕量矩陣（純 C#，可在背景執行緒使用）
    public struct Mat
    {
        public Vector3 x, y, z, t;
        public static Mat I { get { return new Mat { x = new Vector3(1, 0, 0), y = new Vector3(0, 1, 0), z = new Vector3(0, 0, 1) }; } }
        public Vector3 P(Vector3 p) { return x * p.x + y * p.y + z * p.z + t; }
        public Vector3 D(Vector3 p) { return x * p.x + y * p.y + z * p.z; }
        public static Mat operator *(Mat a, Mat b) { return new Mat { x = a.D(b.x), y = a.D(b.y), z = a.D(b.z), t = a.P(b.t) }; }
        public static Mat T(float x, float y, float z) { var m = I; m.t = new Vector3(x, y, z); return m; }
        public static Mat T(Vector3 v) { var m = I; m.t = v; return m; }
        public static Mat S(float s) { return S(s, s, s); }
        public static Mat S(float x, float y, float z) { return new Mat { x = new Vector3(x, 0, 0), y = new Vector3(0, y, 0), z = new Vector3(0, 0, z) }; }
        static void SC(float d, out float s, out float c) { s = (float)Math.Sin(d * Math.PI / 180); c = (float)Math.Cos(d * Math.PI / 180); }
        public static Mat RY(float d) { SC(d, out var s, out var c); return new Mat { x = new Vector3(c, 0, -s), y = new Vector3(0, 1, 0), z = new Vector3(s, 0, c) }; }
        public static Mat RX(float d) { SC(d, out var s, out var c); return new Mat { x = new Vector3(1, 0, 0), y = new Vector3(0, c, s), z = new Vector3(0, -s, c) }; }
        public static Mat RZ(float d) { SC(d, out var s, out var c); return new Mat { x = new Vector3(c, s, 0), y = new Vector3(-s, c, 0), z = new Vector3(0, 0, 1) }; }
        public float Det { get { return Vector3.Dot(Vector3.Cross(x, y), z); } }
        public Matrix4x4 ToUnity()
        {
            var m = new Matrix4x4();
            m.m00 = x.x; m.m10 = x.y; m.m20 = x.z; m.m01 = y.x; m.m11 = y.y; m.m21 = y.z;
            m.m02 = z.x; m.m12 = z.y; m.m22 = z.z; m.m03 = t.x; m.m13 = t.y; m.m23 = t.z; m.m33 = 1;
            return m;
        }
    }

    /// 網格建造器：用方塊、斜頂、圓柱、樹叢等基本形狀組出模型。
    public class MB
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector4> uv = new List<Vector4>();
        public readonly List<Color32> c = new List<Color32>();
        public readonly List<int> t = new List<int>();
        public readonly List<int> solidT = new List<int>();
        public Mat m = Mat.I;
        readonly Stack<Mat> stack = new Stack<Mat>();
        public Color32 tint = new Color32(255, 255, 255, 255);
        public float emis;      // 0 無, 0~1 夜晚發光, 2 永遠發光
        public byte sway;       // 隨風擺動
        public float ts = 0.5f; // 每公尺貼圖格數
        public bool solid = true; public int fine = 1; // 曲面細分

        public MB Push(Mat x) { stack.Push(m); m = m * x; return this; }
        public MB Pop() { m = stack.Pop(); return this; }
        public MB Tint(int hex) { tint = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255); return this; }
        public MB White() { return Tint(0xffffff); }

        int Vert(Vector3 p, Vector3 nn, float u, float w, int layer)
        {
            v.Add(p); n.Add(nn); uv.Add(new Vector4(u, w, layer, emis));
            c.Add(new Color32(tint.r, tint.g, tint.b, sway));
            return v.Count - 1;
        }
        /// 放入一個現成模型，套用目前的位置與染色；sc 為大小
        public MB Put(string k, float x = 0, float y = 0, float z = 0, float yaw = 0, float sc = 1) { return Put(Mod.Get(k), Mat.T(x, y, z) * Mat.RY(yaw) * Mat.S(sc)); }
        public MB Put(Mod q, Mat at)
        {
            var g = m * at; bool flip = g.Det < 0; int o = v.Count; for (int i = 0; i < q.p.Length; i++) { v.Add(g.P(q.p[i])); n.Add(Norm(g.D(q.n[i]))); var u = q.uv[i]; if (emis != 0) u.w = emis; uv.Add(u); c.Add(new Color32(tint.r, tint.g, tint.b, sway)); }
            for (int i = 0; i < q.t.Length; i += 3) { if (flip) Tr(o + q.t[i], o + q.t[i + 2], o + q.t[i + 1]); else Tr(o + q.t[i], o + q.t[i + 1], o + q.t[i + 2]); } return this;
        }
        void Tr(int a, int b, int d)
        {
            t.Add(a); t.Add(b); t.Add(d);
            if (solid) { solidT.Add(a); solidT.Add(b); solidT.Add(d); }
        }
        static Vector3 Norm(Vector3 x)
        {
            float l = (float)Math.Sqrt(x.x * x.x + x.y * x.y + x.z * x.z);
            return l < 1e-7f ? new Vector3(0, 1, 0) : x / l;
        }
        static float Len(Vector3 x) { return (float)Math.Sqrt(x.x * x.x + x.y * x.y + x.z * x.z); }

        /// a 左下, b 左上, c 右上, d 右下（從正面看順時針）
        public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, int layer, bool fit = false)
        {
            a = m.P(a); b = m.P(b); cc = m.P(cc); d = m.P(d);
            if (m.Det < 0) { var q = a; a = d; d = q; q = b; b = cc; cc = q; }
            var nn = Norm(Vector3.Cross(b - a, cc - a) + Vector3.Cross(cc - a, d - a));
            float w = fit ? 1 : Math.Max(Len(d - a), Len(cc - b)) * ts, h = fit ? 1 : Math.Max(Len(b - a), Len(cc - d)) * ts;
            float w0 = fit ? 0 : (w - Len(d - a) * ts) / 2, w1 = fit ? 0 : (w - Len(cc - b) * ts) / 2;
            int i = Vert(a, nn, w0, 0, layer); Vert(b, nn, w1, h, layer); Vert(cc, nn, w - w1, h, layer); Vert(d, nn, w - w0, 0, layer);
            Tr(i, i + 1, i + 2); Tr(i, i + 2, i + 3);
        }
        /// 自動朝向 outDir 的面
        public void Face(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 outDir, int layer, bool fit = false)
        {
            var nn = Vector3.Cross(b - a, cc - a) + Vector3.Cross(cc - a, d - a);
            if (Vector3.Dot(nn, outDir) < 0) Quad(d, cc, b, a, layer, fit); else Quad(a, b, cc, d, layer, fit);
        }
        public void Double(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, int layer, bool fit = false)
        {
            Quad(a, b, cc, d, layer, fit); Quad(d, cc, b, a, layer, fit);
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 cc, Vector3 outDir, int layer)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, cc - a), outDir) < 0) { var q = b; b = cc; cc = q; }
            a = m.P(a); b = m.P(b); cc = m.P(cc);
            if (m.Det < 0) { var q = b; b = cc; cc = q; }
            var nn = Norm(Vector3.Cross(b - a, cc - a));
            // 依主要方向投影貼圖
            float ax = Math.Abs(nn.x), ay = Math.Abs(nn.y), az = Math.Abs(nn.z);
            Func<Vector3, Vector2> pr = p => ay > ax && ay > az ? new Vector2(p.x, p.z) : ax > az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
            Vector2 ua = pr(a) * ts, ub = pr(b) * ts, uc = pr(cc) * ts;
            int i = Vert(a, nn, ua.x, ua.y, layer); Vert(b, nn, ub.x, ub.y, layer); Vert(cc, nn, uc.x, uc.y, layer);
            Tr(i, i + 1, i + 2);
        }

        public void Box(float x, float y, float z, float w, float h, float d, int layer, int top = -1)
        {
            Taper(new Vector3(x, y - h / 2, z), new Vector3(x, y + h / 2, z), w, d, w, d, layer, top);
        }
        /// 底面中心在 (x,y,z) 的方塊
        public void BoxB(float x, float y, float z, float w, float h, float d, int layer, int top = -1) { Box(x, y + h / 2, z, w, h, d, layer, top); }

        /// 垂直方向的錐台
        public void Taper(Vector3 p0, Vector3 p1, float w0, float d0, float w1, float d1, int layer, int top = -1)
        {
            Vector3 A(float sx, float sz) { return p0 + new Vector3(sx * w0 / 2, 0, sz * d0 / 2); }
            Vector3 B(float sx, float sz) { return p1 + new Vector3(sx * w1 / 2, 0, sz * d1 / 2); }
            if (top < 0) top = layer;
            Quad(A(-1, -1), B(-1, -1), B(1, -1), A(1, -1), layer);
            Quad(A(1, 1), B(1, 1), B(-1, 1), A(-1, 1), layer);
            Quad(A(-1, 1), B(-1, 1), B(-1, -1), A(-1, -1), layer);
            Quad(A(1, -1), B(1, -1), B(1, 1), A(1, 1), layer);
            Quad(B(-1, -1), B(-1, 1), B(1, 1), B(1, -1), top);
            Quad(A(-1, 1), A(-1, -1), A(1, -1), A(1, 1), layer);
        }

        /// 任意方向的肢體：從 p0 到 p1，w 為左右寬、h 為上下厚
        public void Limb(Vector3 p0, Vector3 p1, float w0, float h0, float w1, float h1, int layer)
        {
            var f = Norm(p1 - p0);
            var up = Math.Abs(f.y) > 0.9f ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0);
            var r = Norm(Vector3.Cross(up, f));
            up = Vector3.Cross(f, r);
            Push(new Mat { x = r, y = f, z = up * -1f, t = p0 });
            Taper(new Vector3(0, 0, 0), new Vector3(0, Len(p1 - p0), 0), w0, h0, w1, h1, layer);
            Pop();
        }

        public void Cyl(float x, float y, float z, float r0, float r1, float h, int sides, int layer, int cap = -1, float rot = 0)
        {
            float U = 6.28318f / sides;
            for (int i = 0; i < sides; i++)
            {
                float a0 = rot + i * U, a1 = rot + (i + 1) * U;
                var d0 = new Vector3((float)Math.Cos(a0), 0, (float)Math.Sin(a0));
                var d1 = new Vector3((float)Math.Cos(a1), 0, (float)Math.Sin(a1));
                var b = new Vector3(x, y, z); var tp = new Vector3(x, y + h, z);
                if (r1 > 0.001f)
                {
                    Face(b + d0 * r0, tp + d0 * r1, tp + d1 * r1, b + d1 * r0, d0 + d1, layer);
                    if (cap >= 0) Tri(tp, tp + d0 * r1, tp + d1 * r1, new Vector3(0, 1, 0), cap);
                }
                else Tri(b + d0 * r0, tp, b + d1 * r0, d0 + d1 + new Vector3(0, 0.1f, 0), layer);
                if (cap >= 0) Tri(b, b + d0 * r0, b + d1 * r0, new Vector3(0, -1, 0), cap);
            }
        }

        /// 雙斜屋頂（屋脊沿 X 軸）
        public void Gable(float x, float y, float z, float w, float d, float h, float over, int roof, int wall, Color32 roofTint, Color32 wallTint)
        {
            float k = over * h / (d / 2);
            float x0 = x - w / 2 - over, x1 = x + w / 2 + over;
            var save = tint;
            for (int s = -1; s <= 1; s += 2)
            {
                tint = roofTint;
                var e0 = new Vector3(x0, y - k, z + s * (d / 2 + over)); var e1 = new Vector3(x1, y - k, z + s * (d / 2 + over));
                var r0 = new Vector3(x0, y + h, z); var r1 = new Vector3(x1, y + h, z);
                var th = new Vector3(0, 0.22f, 0);
                Face(e0 + th, r0 + th, r1 + th, e1 + th, new Vector3(0, 1, s), roof);
                tint = new Color32(120, 90, 60, 255);
                Face(e0, r0, r1, e1, new Vector3(0, -1, -s), L.Plank);
                Face(e0, e0 + th, e1 + th, e1, new Vector3(0, 0, s), L.Plank);
                Face(e0, e0 + th, r0 + th, r0, new Vector3(-1, 0, 0), L.Plank);
                Face(e1, e1 + th, r1 + th, r1, new Vector3(1, 0, 0), L.Plank);
            }
            tint = wallTint;
            for (int s = -1; s <= 1; s += 2)
                Tri(new Vector3(x + s * w / 2, y, z - d / 2), new Vector3(x + s * w / 2, y + h, z), new Vector3(x + s * w / 2, y, z + d / 2), new Vector3(s, 0, 0), wall);
            tint = save;
        }

        static readonly float G = 1.618034f;
        static readonly Vector3[] ico = {
            new Vector3(-1,G,0),new Vector3(1,G,0),new Vector3(-1,-G,0),new Vector3(1,-G,0),new Vector3(0,-1,G),new Vector3(0,1,G),
            new Vector3(0,-1,-G),new Vector3(0,1,-G),new Vector3(G,0,-1),new Vector3(G,0,1),new Vector3(-G,0,-1),new Vector3(-G,0,1)};
        static readonly int[] icoT = { 0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1 };

        /// 曲面放樣：沿著一串橢圓截面長出平滑的身體、四肢、頸部
        /// under：朝下的面混入的顏色（腹部淺色），arc0/arc1：只畫部分圓周（0 = 頂端）
        public void Loft(Vector3[] p, float[] w, float[] h, int layer, int sides = 10, int[] tints = null, int under = -1, float underK = 1, bool capA = true, bool capB = true, float arc0 = 0, float arc1 = 1, float square = 0.12f)
        {
            if (fine > 1 && p.Length > 2)
            {
                int f = fine, m0 = p.Length, m2 = (m0 - 1) * f + 1; var pp = new Vector3[m2]; var ww = new float[m2]; var hh = new float[m2]; var tt = tints != null ? new int[m2] : null; float C(float a, float b0, float c0, float e, float u) { return 0.5f * (2 * b0 + (c0 - a) * u + (2 * a - 5 * b0 + 4 * c0 - e) * u * u + (3 * b0 - a - 3 * c0 + e) * u * u * u); }
                for (int i = 0; i < m2; i++) { int k = Math.Min(i / f, m0 - 2); float u = i / (float)f - k; int a = Math.Max(0, k - 1), e = Math.Min(m0 - 1, k + 2); pp[i] = new Vector3(C(p[a].x, p[k].x, p[k + 1].x, p[e].x, u), C(p[a].y, p[k].y, p[k + 1].y, p[e].y, u), C(p[a].z, p[k].z, p[k + 1].z, p[e].z, u)); float lo = Math.Min(w[k], w[k + 1]), lh = Math.Min(h[k], h[k + 1]); ww[i] = Math.Max(lo * .9f, C(w[a], w[k], w[k + 1], w[e], u)); hh[i] = Math.Max(lh * .9f, C(h[a], h[k], h[k + 1], h[e], u)); if (tt != null) tt[i] = tints[u < .5f ? k : k + 1]; }
                p = pp; w = ww; h = hh; tints = tt; sides = sides * 3 / 2;
            }
            int n = p.Length; var pts = new List<Vector3>(p); var ws = new List<float>(w); var hs = new List<float>(h); var ts0 = tints != null ? new List<int>(tints) : null;
            Vector3 Up(Vector3 f) { return Math.Abs(f.y) > 0.86f ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0); }
            if (capA) { var f = Norm(pts[0] - pts[1]); float r = Math.Min(ws[0], hs[0]) * 0.5f; pts.Insert(0, pts[0] + f * (r * 0.42f)); ws.Insert(0, ws[0] * 0.66f); hs.Insert(0, hs[0] * 0.66f); if (ts0 != null) ts0.Insert(0, ts0[0]); }
            if (capB) { int e = pts.Count - 1; var f = Norm(pts[e] - pts[e - 1]); float r = Math.Min(ws[e], hs[e]) * 0.5f; pts.Add(pts[e] + f * (r * 0.42f)); ws.Add(ws[e] * 0.66f); hs.Add(hs[e] * 0.66f); if (ts0 != null) ts0.Add(ts0[ts0.Count - 1]); }
            n = pts.Count; bool full = arc1 - arc0 > 0.999f; int m1 = sides + 1; var g = new Vector3[n * m1]; var dirs = new Vector3[n]; var len = new float[n];
            for (int i = 0; i < n; i++) { dirs[i] = Norm(pts[Math.Min(n - 1, i + 1)] - pts[Math.Max(0, i - 1)]); if (i > 0) len[i] = len[i - 1] + Len(pts[i] - pts[i - 1]); }
            var up0 = Up(Norm(pts[n - 1] - pts[0]));
            for (int i = 0; i < n; i++)
            {
                var r = Norm(Vector3.Cross(up0, dirs[i])); var u = Vector3.Cross(dirs[i], r);
                for (int k = 0; k < m1; k++)
                {
                    double a = (arc0 + (arc1 - arc0) * k / sides) * Math.PI * 2; float c1 = (float)Math.Sin(a), s1 = (float)Math.Cos(a);
                    float q = 1 + square * (float)Math.Pow(Math.Abs(2 * c1 * s1), 1.5); g[i * m1 + k] = pts[i] + r * (c1 * q * ws[i] * 0.5f) + u * (s1 * q * hs[i] * 0.5f);
                }
            }
            var save = tint; int i0 = v.Count; bool flip = m.Det < 0;
            for (int i = 0; i < n; i++)
                for (int k = 0; k < m1; k++)
                {
                    int kp = k + 1 < m1 ? k + 1 : full ? 1 : k, km = k > 0 ? k - 1 : full ? sides - 1 : 0; var tu = g[i * m1 + kp] - g[i * m1 + km]; var tv = g[Math.Min(n - 1, i + 1) * m1 + k] - g[Math.Max(0, i - 1) * m1 + k];
                    var nn = Norm(Vector3.Cross(tv, tu)); var o = g[i * m1 + k] - pts[i]; if (Vector3.Dot(nn, o) < 0) nn = nn * -1f;
                    var wn = Norm(m.D(nn)); Color32 cc = save; if (ts0 != null) { int hx = ts0[i]; cc = new Color32((byte)(hx >> 16), (byte)(hx >> 8), (byte)hx, 255); }
                    float dn = -nn.y; if (under >= 0) { float b = Math.Max(0, Math.Min(1, (dn - 0.05f) * 1.8f)) * underK; cc = new Color32((byte)(cc.r + ((under >> 16 & 255) - cc.r) * b), (byte)(cc.g + ((under >> 8 & 255) - cc.g) * b), (byte)(cc.b + ((under & 255) - cc.b) * b), 255); }
                    float ao = 1 - 0.16f * Math.Max(0, dn); tint = new Color32((byte)(cc.r * ao), (byte)(cc.g * ao), (byte)(cc.b * ao), 255);
                    float girth = (ws[i] + hs[i]) * 1.6f; float mw = 0; for (int z = 0; z < n; z++) mw = Math.Max(mw, (ws[z] + hs[z]) * 1.6f); girth = mw;
                    Vert(m.P(g[i * m1 + k]), wn, (arc0 + (arc1 - arc0) * k / sides) * girth * ts, len[i] * ts, layer);
                }
            tint = save;
            void T3(int a, int b, int c0) { if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c0] - v[a]), n_(a) + n_(b) + n_(c0)) < 0) Tr(a, c0, b); else Tr(a, b, c0); }
            for (int i = 0; i + 1 < n; i++) for (int k = 0; k < sides; k++) { int a = i0 + i * m1 + k; T3(a, a + m1, a + m1 + 1); T3(a, a + m1 + 1, a + 1); }
            if (full)
            {
                for (int e = 0; e < 2; e++)
                {
                    if (e == 0 && !capA || e == 1 && !capB) continue; int row = i0 + (e == 0 ? 0 : n - 1) * m1; var dn = e == 0 ? dirs[0] * -1f : dirs[n - 1]; tint = c[row]; tint.a = 255; int ci = Vert(m.P(pts[e == 0 ? 0 : n - 1] + dn * (Math.Min(ws[e == 0 ? 0 : n - 1], hs[e == 0 ? 0 : n - 1]) * 0.16f)), Norm(m.D(dn)), 0, 0, layer); tint = save;
                    for (int k = 0; k < sides; k++) T3(ci, row + k, row + k + 1);
                }
            }
        }
        Vector3 n_(int i) { return n[i]; }
        public void Loft2(Vector3 a, Vector3 b, float w0, float h0, float w1, float h1, int layer, int sides = 8) { Loft(new[] { a, b }, new[] { w0, w1 }, new[] { h0, h1 }, layer, sides); }

        /// 不規則球體：樹冠、灌木、岩石
        public void Blob(float x, float y, float z, float rx, float ry, float rz, int sub, float jitter, int seed, int layer, bool flat = false)
        {
            var ctr = new Vector3(x, y, z);
            for (int i = 0; i < 60; i += 3) BlobTri(Norm(ico[icoT[i]]), Norm(ico[icoT[i + 1]]), Norm(ico[icoT[i + 2]]), sub, ctr, new Vector3(rx, ry, rz), jitter, seed, layer, flat);
        }
        void BlobTri(Vector3 a, Vector3 b, Vector3 cc, int sub, Vector3 o, Vector3 r, float j, int seed, int layer, bool flat)
        {
            if (sub > 0)
            {
                Vector3 ab = Norm(a + b), bc = Norm(b + cc), ca = Norm(cc + a);
                BlobTri(a, ab, ca, sub - 1, o, r, j, seed, layer, flat); BlobTri(b, bc, ab, sub - 1, o, r, j, seed, layer, flat);
                BlobTri(cc, ca, bc, sub - 1, o, r, j, seed, layer, flat); BlobTri(ab, bc, ca, sub - 1, o, r, j, seed, layer, flat);
                return;
            }
            Vector3 P(Vector3 d)
            {
                float q = 1 + (Noise.Hash((int)Math.Round(d.x * 50), (int)Math.Round(d.y * 50) * 131 + (int)Math.Round(d.z * 50), seed) - 0.5f) * 2 * j;
                return o + new Vector3(d.x * r.x, d.y * r.y, d.z * r.z) * q;
            }
            int i0 = v.Count;
            Tri(P(a), P(b), P(cc), a + b + cc, layer);
            if (!flat)
                for (int i = i0; i < i0 + 3; i++) n[i] = Norm(v[i] - m.P(o) + m.D(new Vector3(0, r.y * 0.25f, 0)));
        }

        /// 收在一點的甲片邊緣會算出長度為零的法線，著色器正規化後變成無效亮度，再被泛光糊成白色方塊。改用所在三角面的方向。
        public void MendNormals()
        {
            Dictionary<int, Vector3> bad = null;
            for (int i = 0; i < n.Count; i++) if (!(n[i].sqrMagnitude > 1e-6f)) (bad ??= new Dictionary<int, Vector3>())[i] = Vector3.zero;
            if (bad == null) return;
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                bool a = bad.ContainsKey(t[i]), b = bad.ContainsKey(t[i + 1]), c = bad.ContainsKey(t[i + 2]); if (!a && !b && !c) continue;
                var f = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); float m = f.magnitude; if (!(m > 1e-12f)) continue; f *= 1 / m;
                if (a && bad[t[i]] == Vector3.zero) bad[t[i]] = f; if (b && bad[t[i + 1]] == Vector3.zero) bad[t[i + 1]] = f; if (c && bad[t[i + 2]] == Vector3.zero) bad[t[i + 2]] = f;
            }
            foreach (var k in bad) n[k.Key] = k.Value == Vector3.zero ? new Vector3(0, 1, 0) : k.Value;
        }
        public Mesh Build(string name)
        {
            MendNormals();
            var me = new Mesh { name = name };
            if (v.Count > 65000) me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            me.SetVertices(v); me.SetNormals(n); me.SetUVs(0, uv); me.SetColors(c); me.SetTriangles(t, 0);
            me.RecalculateBounds();
            return me;
        }
        public Mesh BuildCollider(string name)
        {
            if (solidT.Count == 0) return null;
            var me = new Mesh { name = name + "_col", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            me.SetVertices(v); me.SetTriangles(solidT, 0);
            me.RecalculateBounds();
            return me;
        }
    }
}
