using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 王城的都市規劃：街道、城堡山丘、地塊。座標以城中心為原點，+Z 為北
    public static class CityPlan
    {
        public const float R = 270, HillZ = 150, HillR = 66, HillH = 20, Square = 40; public const int Sides = 16;
        public class Street { public List<Vector2> p = new List<Vector2>(); public float half; public int rank; }
        public static readonly List<Street> Streets = new List<Street>(); static readonly List<float> segs = new List<float>();
        public class Item { public string key; public Func<SB> make; public float x, y, z, yaw, scale = 1; public bool collide = true; }
        public class Node { public Vector2 p; public float half; public List<int> link = new List<int>(); }
        public static readonly List<Node> Nodes = new List<Node>();

        static void Line(float half, int rank, params float[] a) { var s = new Street { half = half, rank = rank }; for (int i = 0; i < a.Length; i += 2) s.p.Add(new Vector2(a[i], a[i + 1])); Streets.Add(s); }
        static void Arc(float half, int rank, float r, float a0, float a1) { var s = new Street { half = half, rank = rank }; int n = (int)(Math.Abs(a1 - a0) / 5) + 1; for (int i = 0; i <= n; i++) { double a = (a0 + (a1 - a0) * i / n) * Math.PI / 180; s.p.Add(new Vector2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r)); } Streets.Add(s); }
        static void Ray(float half, float deg, float r0, float r1) { double a = deg * Math.PI / 180; Line(half, 2, (float)Math.Cos(a) * r0, (float)Math.Sin(a) * r0, (float)Math.Cos(a) * r1, (float)Math.Sin(a) * r1); }
        static CityPlan()
        {
            Line(11, 0, 0, -300, 0, -30); Line(9, 0, 30, 0, 300, 0); Line(19.5f, 0, 0, 30, 0, 80); Line(9, 0, 0, 80, 0, 96); Line(6, 1, -30, 0, -140, 0);
            Arc(5, 1, 130, 137, 403); Arc(4.2f, 2, 212, 128, 412); foreach (float a in new[] { -45f, -135f }) Ray(4.2f, a, 34, 214); foreach (float a in new[] { -22f, -68f, -112f, -158f }) Ray(3.4f, a, 128, 214); Ray(3.8f, 28, 34, 214); Ray(3.8f, 152, 34, 214);
            foreach (var s in Streets) for (int i = 0; i + 1 < s.p.Count; i++) { segs.Add(s.p[i].x); segs.Add(s.p[i].y); segs.Add(s.p[i + 1].x); segs.Add(s.p[i + 1].y); segs.Add(s.half); }
            // 行人路網
            foreach (var s in Streets)
            {
                int prev = -1; for (int i = 0; i + 1 < s.p.Count; i++) { var a = s.p[i]; var b = s.p[i + 1]; float l = Len(b - a); int n = Math.Max(1, (int)(l / 9)); for (int k = 0; k < n; k++) prev = AddNode(a + (b - a) * (k / (float)n), s.half, prev); } prev = AddNode(s.p[s.p.Count - 1], s.half, prev);
            }
            for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; AddNode(new Vector2((float)Math.Cos(a) * 17, (float)Math.Sin(a) * 17), 4, -1); }
            for (int i = 0; i < Nodes.Count; i++) for (int j = i + 1; j < Nodes.Count; j++) { if (Nodes[i].link.Contains(j)) continue; float d = Len(Nodes[i].p - Nodes[j].p); bool sq = Len(Nodes[i].p) < 36 && Len(Nodes[j].p) < 36; if (d < (sq ? 17 : 8.5f)) { Nodes[i].link.Add(j); Nodes[j].link.Add(i); } }
        }
        static int AddNode(Vector2 p, float half, int prev) { if (Len(p) > 262) return -1; var n = new Node { p = p, half = half }; Nodes.Add(n); int id = Nodes.Count - 1; if (prev >= 0) { n.link.Add(prev); Nodes[prev].link.Add(id); } return id; }
        static float Len(Vector2 v) { return (float)Math.Sqrt(v.x * v.x + v.y * v.y); }
        static float SegD(float x, float z, float ax, float az, float bx, float bz) { float dx = bx - ax, dz = bz - az, t = ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz); t = Math.Max(0, Math.Min(1, t)); dx = x - ax - dx * t; dz = z - az - dz * t; return (float)Math.Sqrt(dx * dx + dz * dz); }
        /// 到最近街道邊緣的距離（負值在街道或廣場上）
        public static float Dist(float x, float z)
        {
            float d = (float)Math.Sqrt(x * x + z * z) - Square; for (int i = 0; i < segs.Count; i += 5) d = Math.Min(d, SegD(x, z, segs[i], segs[i + 1], segs[i + 2], segs[i + 3]) - segs[i + 4]);
            return Math.Min(d, D(x, z, -128, 0) - 22);
        }
        static float D(float x, float z, float cx, float cz) { x -= cx; z -= cz; return (float)Math.Sqrt(x * x + z * z); }
        static float S(float a, float b, float x) { float t = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }
        /// 城堡山丘與登山坡道
        public static float Height(float x, float z)
        {
            float d = D(x, z, 0, HillZ), h = HillH * (1 - S(HillR + 4, HillR + 34, d)); if (z > 26 && z < 100) { float hw = z < Stair0 + 17.5f ? 19 : z < Stair0 + 35 ? 16 : 13; float w = 1 - S(hw - .5f, hw + 5, Math.Abs(x)); if (z > Stair1 + 2) w = 1 - S(9.5f, 15, Math.Abs(x)); float t = z > Stair1 ? HillH : StairTop(z) - .55f; if (z < Stair0) t = 0; h = h + (Math.Max(0, t) - h) * w; } return h;
        }
        // ---------------- 凱旋階梯：三段石階、兩層平台 ----------------
        public const float Stair0 = 32, Stair1 = 80; const int StepN = 20; public const float Run = .65f, Land = 4.5f;
        /// 階梯踏面的高度（沿中軸）
        public static float StairTop(float z)
        {
            float q = z - Stair0, h = 0; for (int f = 0; f < 3; f++) { if (q < 0) return h; float len = StepN * Run; if (q < len) return h + (float)Math.Floor(q / Run + 1) * HillH / 3 / StepN; h += HillH / 3; q -= len; if (q < Land) return h; q -= Land; } return HillH;
        }
        public static float StairHalf(float z) { return z < Stair0 + 17.5f ? 19 : z < Stair0 + 35 ? 16 : 13; }
        /// 行人腳下的高度
        public static float Walk(float x, float z) { return z >= Stair0 && z <= Stair1 && Math.Abs(x) < StairHalf(z) ? StairTop(z) : Height(x, z); }
        public static bool Castle(float x, float z) { return D(x, z, 0, HillZ) < HillR + 2; }

        // ---------------- 地塊 ----------------
        struct Lot { public float x, z, w, d, c, s; }
        static readonly List<Lot> lots = new List<Lot>(); static readonly float[] Keep = { 0, 55, 33, 0, HillZ, 103, -176, 0, 40, 172, -62, 15, 60, -218, 13, -56, -226, 17, 168, 112, 30, -112, 92, 25, 70, 62, 12, -66, -66, 13 };
        static bool Free(Lot a, bool street)
        {
            for (int i = 0; i < 9; i++) { float u = (i % 3 - 1) * a.w / 2, v = (i / 3 - 1) * a.d / 2, x = a.x + u * a.c + v * a.s, z = a.z - u * a.s + v * a.c; if (x * x + z * z > 247 * 247 || Dist(x, z) < (street ? .35f : 1.5f)) return false; for (int k = 0; k < Keep.Length; k += 3) if (D(x, z, Keep[k], Keep[k + 1]) < Keep[k + 2]) return false; }
            foreach (var b in lots) { float dx = b.x - a.x, dz = b.z - a.z, rr = (a.w + a.d + b.w + b.d) * .5f; if (dx * dx + dz * dz > rr * rr) continue; if (!Sep(a, b) && !Sep(b, a)) return false; }
            return true;
        }
        static bool Sep(Lot a, Lot b)
        {
            for (int k = 0; k < 2; k++) { float ax = k == 0 ? a.c : a.s, az = k == 0 ? -a.s : a.c, ha = (k == 0 ? a.w : a.d) / 2, dist = Math.Abs((b.x - a.x) * ax + (b.z - a.z) * az), hb = Math.Abs(b.c * ax - b.s * az) * b.w / 2 + Math.Abs(b.s * ax + b.c * az) * b.d / 2; if (dist > ha + hb + .15f) return true; }
            return false;
        }
        static Lot Make(float x, float z, float w, float d, float yaw) { double a = yaw * Math.PI / 180; return new Lot { x = x, z = z, w = w, d = d, c = (float)Math.Cos(a), s = (float)Math.Sin(a) }; }

        public static List<Item> Built = new List<Item>();
        public static List<Item> Items()
        {
            var o = Built = new List<Item>(); lots.Clear(); void Put(string key, Func<SB> f, float x, float z, float yaw, float up = 0, float sc = 1, bool col = true) { o.Add(new Item { key = key, make = f, x = x, z = z, y = Height(x, z) + up, yaw = yaw, scale = sc, collide = col }); }
            var r = new Rng(77);
            Put("c_wall", Structures.CityWall, 0, 0, 0); Put("c_castle", Structures.Castle, 0, 0, 0, HillH - Height(0, 0)); Put("c_square", Structures.GrandSquare, 0, 0, 0); Put("c_cathedral", Structures.Cathedral, -176, 0, 90); Put("c_forge", Structures.Forge, 172, -62, 200); Put("c_tavern", Structures.Tavern, 60, -218, -90); Put("c_stable", Structures.Stable, -56, -226, 90); Put("c_yard", Structures.TrainingYard, 168, 112, 0); Put("c_park", Structures.Park, -112, 92, 0); Put("c_guild", Structures.GuildHall, 70, 62, -135); Put("c_bath", Structures.Fountain2, -66, -66, 0);
            // 沿街排屋
            foreach (var s in Streets)
            {
                float len = 0; for (int i = 0; i + 1 < s.p.Count; i++) len += Len(s.p[i + 1] - s.p[i]);
                for (int side = -1; side <= 1; side += 2) for (float t = 4; t < len - 4;)
                    {
                        float q = t; int i = 0; while (i + 2 < s.p.Count && q > Len(s.p[i + 1] - s.p[i])) { q -= Len(s.p[i + 1] - s.p[i]); i++; } var a = s.p[i]; var b = s.p[i + 1]; var dir = (b - a) / Len(b - a); var p = a + dir * q; var n = new Vector2(-dir.y, dir.x) * side; float rad = Len(p);
                        bool poor = s.rank == 2 && rad > 165; int v = poor && r.Chance(.55f) ? 100 + r.Int(6) : s.rank == 0 ? r.Int(9) : r.Int(18); Structures.TownSize(v, out float w, out float d); float off = s.half + .9f + d / 2 + (s.rank == 2 ? r.Range(0, .8f) : 0); var c = p + n * off; float yaw = (float)(Math.Atan2(-n.x, -n.y) * 180 / Math.PI); var l = Make(c.x, c.y, w + .5f, d + .4f, yaw);
                        if (Free(l, true)) { lots.Add(l); int vv = v; Put("town" + v, () => Structures.TownHouse(vv), c.x, c.y, yaw); t += w + .55f + (s.rank == 2 && r.Chance(.14f) ? r.Range(2, 5) : 0); } else t += 1.6f;
                    }
            }
            // 街道擺設：樹、路燈、旗桿
            for (int i = 0; i < 15; i++) for (int s = -1; s <= 1; s += 2) { float z = -248 + i * 14.5f; if (i % 2 == 0) Put("c_lamp2", Structures.StreetLamp, s * 10.7f, z, s > 0 ? 180 : 0); else Put("c_tree0", () => Structures.StreetTree(0), s * 10.4f, z, i * 77, 0, .8f); }
            for (int i = 0; i < 14; i++) for (int s = -1; s <= 1; s += 2) { float x = 48 + i * 15; if (i % 2 == 0) Put("c_lamp2", Structures.StreetLamp, x, s * 8.7f, s > 0 ? 90 : -90); else Put("c_flag", Structures.FlagPole, x, s * 8.6f, 0); }
            Put("c_stairs", Structures.TriumphStairs, 0, 0, 0, -Height(0, 0)); for (int s = -1; s <= 1; s += 2) Put("c_lamp2", Structures.StreetLamp, s * 8.7f, 90, s > 0 ? 180 : 0); for (int i = 0; i < 7; i++) Put("c_bunting", Structures.Bunting, 0, -60 - i * 28, 0, 0, 1, false);
            foreach (var s in Streets) { if (s.rank == 0) continue; float acc = 9; for (int i = 0; i + 1 < s.p.Count; i++) { var a = s.p[i]; var b = s.p[i + 1]; float l = Len(b - a); for (; acc < l; acc += 27) { var dir = (b - a) / l; var p = a + dir * acc + new Vector2(-dir.y, dir.x) * (s.half + .42f); if (Len(p) < 44 || D(p.x, p.y, -128, 0) < 24) continue; bool clash = false; foreach (var q in Streets) if (q != s) for (int k = 0; k + 1 < q.p.Count; k++) if (SegD(p.x, p.y, q.p[k].x, q.p[k].y, q.p[k + 1].x, q.p[k + 1].y) < q.half + .5f) clash = true; if (!clash) Put("lantern", Structures.Lantern, p.x, p.y, (float)(Math.Atan2(-(-dir.y), -dir.x) * 180 / Math.PI) + 90); } acc -= l; } }
            // 後院：樹、水井、棚子、菜園、木桶
            for (int t = 0; t < 1500 && t < 1500; t++)
            {
                double a = r.Next() * Math.PI * 2; float q = 45 + 200 * (float)Math.Sqrt(r.Next()), x = (float)Math.Cos(a) * q, z = (float)Math.Sin(a) * q; int k = r.Int(12); float w = k < 5 ? 3.4f : k < 7 ? 5.5f : k < 9 ? 4 : 2.6f; var l = Make(x, z, w, w, 0); if (!Free(l, false)) continue; lots.Add(l); float yw = r.Next() * 360;
                if (k < 5) { int kk = new[] { 0, 0, 3, 8, 1 }[k]; Put("c_tree" + kk, () => Structures.StreetTree(kk), x, z, yw, 0, r.Range(.8f, 1.15f)); } else if (k < 7) Put("c_garden", Structures.Garden, x, z, r.Int(4) * 90); else if (k == 7) Put("well", Structures.Well, x, z, yw); else if (k == 8) Put("c_shed", Structures.Shed, x, z, r.Int(4) * 90); else if (k == 9) Put("c_crates", Structures.Crates, x, z, yw); else if (k == 10) Put("hay", Structures.Hay, x, z, yw); else Put("cart", Structures.Cart, x, z, yw);
            }
            return o;
        }
    }
}
