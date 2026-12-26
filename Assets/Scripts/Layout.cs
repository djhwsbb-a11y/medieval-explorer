using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 擺放規則：任何東西都不能壓到路、不能互相重疊、不能懸空
    public static class Layout
    {
        public struct Lot { public float x, z, c, s, hx, hz, y; public string key; public bool flat; }
        public static readonly List<Lot> Lots = new List<Lot>(); static readonly Dictionary<int, List<int>> grid = new Dictionary<int, List<int>>(); const float G = 24;
        static readonly Dictionary<int, List<Vector4>> roads = new Dictionary<int, List<Vector4>>(); const float R = 32;
        static int Key(int x, int z) { return x * 4096 + z; } static int Q(float v, float g) { return Mathf.FloorToInt((v + 4096) / g); }

        public static void Reset()
        {
            Lots.Clear(); grid.Clear(); roads.Clear();
            foreach (var l in WorldMap.RoadLines) for (int i = 0; i + 1 < l.Count; i++) { var a = l[i]; var b = l[i + 1]; int x0 = Q(Mathf.Min(a.x, b.x) - 24, R), x1 = Q(Mathf.Max(a.x, b.x) + 24, R), z0 = Q(Mathf.Min(a.z, b.z) - 24, R), z1 = Q(Mathf.Max(a.z, b.z) + 24, R); for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { int k = Key(x, z); if (!roads.TryGetValue(k, out var o)) roads[k] = o = new List<Vector4>(); o.Add(new Vector4(a.x, a.z, b.x, b.z)); } }
        }
        /// 離最近道路中線的距離（24 公尺以外都回傳 99）；at 是路上最近的點
        public static float Road(float x, float z, out Vector2 at)
        {
            at = default; float best = 99; if (!roads.TryGetValue(Key(Q(x, R), Q(z, R)), out var o)) return best;
            foreach (var s in o) { float dx = s.z - s.x, dz = s.w - s.y, t = Mathf.Clamp01(((x - s.x) * dx + (z - s.y) * dz) / Mathf.Max(.01f, dx * dx + dz * dz)), px = s.x + dx * t, pz = s.y + dz * t, d = Mathf.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)); if (d < best) { best = d; at = new Vector2(px, pz); } }
            return best;
        }
        public static float Road(float x, float z) { return Road(x, z, out _); }

        public static Lot Make(string key, Vector4 ext, Vector3 pos, float yaw, float sc)
        {   // ext：模型在地面附近的範圍 x0,z0,x1,z1
            float a = yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), mx = (ext.x + ext.z) / 2 * sc, mz = (ext.y + ext.w) / 2 * sc; return new Lot { key = key, c = c, s = s, hx = (ext.z - ext.x) / 2 * sc, hz = (ext.w - ext.y) / 2 * sc, x = pos.x + mx * c + mz * s, z = pos.z - mx * s + mz * c, y = pos.y };
        }
        /// 只算離地 0.2 ~ 2.6 公尺的部分：屋簷、樹冠、旗幟不佔地
        public static Vector4 Extent(MB b)
        {
            float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f; for (int i = 0; i + 2 < b.t.Count; i += 3) { var p = b.v[b.t[i]]; var q = b.v[b.t[i + 1]]; var r = b.v[b.t[i + 2]]; float lo = Mathf.Min(p.y, Mathf.Min(q.y, r.y)), hi = Mathf.Max(p.y, Mathf.Max(q.y, r.y)); if (hi < .2f || lo > 2.6f) continue; foreach (var v in new[] { p, q, r }) { x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); z0 = Mathf.Min(z0, v.z); z1 = Mathf.Max(z1, v.z); } }
            return x1 < x0 ? new Vector4(-.2f, -.2f, .2f, .2f) : new Vector4(x0, z0, x1, z1);
        }
        static bool Sep(Lot a, Lot b, float pad)
        {
            for (int k = 0; k < 2; k++) { float ax = k == 0 ? a.c : a.s, az = k == 0 ? -a.s : a.c, ha = k == 0 ? a.hx : a.hz, d = Mathf.Abs((b.x - a.x) * ax + (b.z - a.z) * az), hb = Mathf.Abs(b.c * ax - b.s * az) * b.hx + Mathf.Abs(b.s * ax + b.c * az) * b.hz; if (d > ha + hb + pad) return true; }
            return false;
        }
        public static bool Clash(Lot a, Lot b, float pad) { return !Sep(a, b, pad) && !Sep(b, a, pad); }
        public static void Add(Lot l) { int id = Lots.Count; Lots.Add(l); float r = l.hx + l.hz + 1; for (int x = Q(l.x - r, G); x <= Q(l.x + r, G); x++) for (int z = Q(l.z - r, G); z <= Q(l.z + r, G); z++) { int k = Key(x, z); if (!grid.TryGetValue(k, out var o)) grid[k] = o = new List<int>(); o.Add(id); } }
        public static int Hit(Lot l, float pad, int self = -1) { float r = l.hx + l.hz + pad; for (int x = Q(l.x - r, G); x <= Q(l.x + r, G); x++) for (int z = Q(l.z - r, G); z <= Q(l.z + r, G); z++) if (grid.TryGetValue(Key(x, z), out var o)) foreach (int i in o) if (i != self && !Lots[i].flat && Clash(l, Lots[i], pad)) return i; return -1; }
        /// 外框離道路中線最近有多近
        public static float RoadGap(Lot l) { float g = 99; int nx = Mathf.Max(1, Mathf.CeilToInt(l.hx / 1.2f)), nz = Mathf.Max(1, Mathf.CeilToInt(l.hz / 1.2f)); for (int i = -nx; i <= nx; i++) for (int j = -nz; j <= nz; j++) { float u = l.hx * i / nx, v = l.hz * j / nz; g = Mathf.Min(g, Road(l.x + u * l.c + v * l.s, l.z - u * l.s + v * l.c)); } return g; }
        /// 佔地範圍內地面的高低差
        public static void Ground(Lot l, out float lo, out float hi) { lo = 1e9f; hi = -1e9f; for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) { float u = l.hx * i / 2f, v = l.hz * j / 2f, h = WorldMap.Height(l.x + u * l.c + v * l.s, l.z - u * l.s + v * l.c); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); } }
        public static bool Ok(Lot l, float road, float pad, float slope) { if (RoadGap(l) < road || Hit(l, pad) >= 0) return false; Ground(l, out float lo, out float hi); return hi - lo <= slope && lo > 1.6f; }

        /// 附近最平、離路夠遠的點
        public static Vector3 Flat(float x, float z, float rad, float road) { var best = new Vector3(x, WorldMap.Height(x, z), z); float bs = 1e9f; for (int i = 0; i < 240; i++) { float a = i * 2.39996f, q = 45 * Mathf.Sqrt(i / 240f), px = x + Mathf.Cos(a) * q, pz = z + Mathf.Sin(a) * q; var l = new Lot { x = px, z = pz, c = 1, hx = rad, hz = rad }; if (Road(px, pz) < road + rad || Hit(l, 1) >= 0) continue; Ground(l, out float lo, out float hi); float s = (hi - lo) * 10 + q * .1f; if (s < bs) { bs = s; best = new Vector3(px, WorldMap.Height(px, pz), pz); } } return best; }

        // ---------------- 村莊 ----------------
        /// 房屋沿著道路兩側排列、門朝路；第二排在巷子後面；路燈固定在路肩；雜物靠著屋子放
        public static void Village(Poi p, int count, int style, int seed, float r0, float r1)
        {
            var r = new Rng(seed); int put = 0; var homes = new List<Lot>(); bool port = p.type == PoiType.Port; bool Zone(float x, float z) { float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z)); return d > r0 && d < r1 && !(port && z < p.z - 30); }
            bool House(float x, float z, float yaw, float road, float slope) { int v = r.Int(6); if (!WorldBuilder.PlaceIf("house" + style + "_" + v, () => Structures.House(style * 50 + v + 1, style), new Vector3(x, 0, z), yaw, road, 1.4f, slope)) return false; homes.Add(Lots[Lots.Count - 1]); put++; return true; }
            var walk = new List<Vector3>(); // 路邊點：x, z, 方向
            foreach (var l in WorldMap.RoadLines) { float acc = 0; for (int i = 0; i + 1 < l.Count; i++) { var a = l[i]; var b = l[i + 1]; float len = new Vector2(b.x - a.x, b.z - a.z).magnitude; if (len < .5f) continue; for (; acc < len; acc += 2.5f) { float x = Mathf.Lerp(a.x, b.x, acc / len), z = Mathf.Lerp(a.z, b.z, acc / len); if ((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z) < (r1 + 26) * (r1 + 26)) walk.Add(new Vector3(x, Mathf.Atan2(b.x - a.x, b.z - a.z), z)); } acc -= len; } }
            // 第一排：沿路
            for (int side = -1; side <= 1; side += 2) foreach (var w in walk) { if (put >= count * .72f) break; float nx = Mathf.Cos(w.y) * side, nz = -Mathf.Sin(w.y) * side, off = 11.2f + r.Range(0, 1.6f), x = w.x + nx * off, z = w.z + nz * off; if (Zone(x, z)) House(x, z, Mathf.Atan2(-nx, -nz) * Mathf.Rad2Deg + r.Range(-4, 4), 6.4f, 1.3f); }
            // 第二排與廣場四周：朝廣場
            for (int t = 0; t < 900 && put < count; t++) { float a = r.Next() * 6.2832f, q = r.Range(r0, r1), x = p.x + Mathf.Cos(a) * q, z = p.z + Mathf.Sin(a) * q; if (!Zone(x, z)) continue; float yaw = Mathf.Atan2(p.x - x, p.z - z) * Mathf.Rad2Deg; if (Road(x, z, out var at) < 24) yaw = Mathf.Atan2(at.x - x, at.y - z) * Mathf.Rad2Deg; House(x, z, yaw + r.Range(-5, 5), 6.4f, 1.3f); }
            // 路燈：每 21 公尺一盞、左右交錯，燈臂伸向路面
            LampRow(walk, 21, p, r1 + 12);
            // 每戶旁邊的東西：靠牆的柴堆、推車、菜園、木桶
            foreach (var h in homes)
            {
                float yaw = Mathf.Atan2(h.s, h.c) * Mathf.Rad2Deg; Vector3 L(float x, float z) { return new Vector3(h.x + x * h.c + z * h.s, 0, h.z - x * h.s + z * h.c); } float sd = r.Chance(.5f) ? 1 : -1;
                if (r.Chance(.55f)) WorldBuilder.PlaceIf("c_garden", Structures.Garden, L(sd * (h.hx + 3.6f), -.5f), yaw + 90, 6.6f, .3f, .8f); else if (r.Chance(.6f)) WorldBuilder.PlaceIf("c_shed", Structures.Shed, L(sd * (h.hx + 3.2f), -h.hz + 1), yaw, 6.6f, .4f, .7f);
                int k = r.Int(5); var q = L(-sd * (h.hx + 2.4f), r.Range(-1.5f, 1.5f)); if (k == 0) WorldBuilder.PlaceIf("hay", Structures.Hay, q, r.Next() * 360, 6.6f, .3f, .7f); else if (k == 1) WorldBuilder.PlaceIf("cart", Structures.Cart, q, yaw + r.Range(-12, 12), 6.6f, .3f, .6f); else if (k == 2) WorldBuilder.PlaceIf("c_crates", Structures.Crates, q, yaw, 6.6f, .3f, .6f); else if (k == 3) WorldBuilder.PlaceIf("logs", WorldBuilder.Logs, L(0, -h.hz - 2.6f), yaw + 90, 6.6f, .3f, .7f);
            }
        }
        public static void LampRow(List<Vector3> walk, float gap, Poi p, float rad)
        {
            float acc = 0; int side = 1; var last = new List<Vector3>(); Vector3 prev = default; bool has = false;
            foreach (var w in walk)
            {
                float st = has ? new Vector2(w.x - prev.x, w.z - prev.z).magnitude : 0; acc += st > 12 ? 99 : st; prev = w; has = true; if (acc < gap) continue; if ((w.x - p.x) * (w.x - p.x) + (w.z - p.z) * (w.z - p.z) > rad * rad) continue; bool near = false; foreach (var o in last) if ((o - new Vector3(w.x, 0, w.z)).sqrMagnitude < gap * gap * .5f) near = true; if (near) continue;
                for (int k = 0; k < 2; k++) { float s = k == 0 ? side : -side, nx = Mathf.Cos(w.y) * s, nz = -Mathf.Sin(w.y) * s; var v = new Vector3(w.x + nx * 6.0f, 0, w.z + nz * 6.0f); if (Road(v.x, v.z) < 5.5f || WorldMap.Height(v.x, v.z) < 2) continue; if (WorldBuilder.PlaceIf("lantern", Structures.Lantern, v, Mathf.Atan2(nz, -nx) * Mathf.Rad2Deg, 5.3f, .35f, .6f)) { acc = 0; side = -side; last.Add(new Vector3(w.x, 0, w.z)); break; } }
            }
        }

        /// 建好之後全面檢查，把有問題的列出來
        public static string Audit()
        {
            var sb = new System.Text.StringBuilder(); int road = 0, over = 0, air = 0, bury = 0; string[] skip = { "fence", "c_", "town", "stonebridge", "bridge", "quay", "pier", "step", "ship", "island", "fieldfence", "blades" };
            for (int i = 0; i < Lots.Count; i++)
            {
                var l = Lots[i]; bool city = false; foreach (var p in WorldMap.Pois) if (p.type == PoiType.City && (p.x - l.x) * (p.x - l.x) + (p.z - l.z) * (p.z - l.z) < 262 * 262) city = true; bool sk = false; foreach (var q in skip) if (l.key.StartsWith(q) && !(q == "c_" && !city)) sk = true; if (sk || city) continue;
                float g = RoadGap(l); if (g < 4.2f) { road++; sb.AppendLine($"壓路 {l.key} ({l.x:F0},{l.z:F0}) 離路中心 {g:F1} 範圍 {l.hx * 2:F0}x{l.hz * 2:F0}"); }
                Ground(l, out float lo, out float hi); if(l.key=="stele1" && l.y>270 && Physics.Raycast(new Vector3(l.x,l.y+.1f,l.z),Vector3.down,out var under, .21f,1)) lo=hi=under.point.y;
                float depth = l.key=="colossus"?3f:l.key.StartsWith("house")?1.65f:0;
                if (l.y - lo > depth+1.1f && l.y > 2) { air++; sb.AppendLine($"懸空 {l.key} ({l.x:F0},{l.z:F0}) 底 {l.y:F1} 地面 {lo:F1}~{hi:F1}"); } else if (hi - l.y > 1.4f) { bury++; sb.AppendLine($"埋住 {l.key} ({l.x:F0},{l.z:F0}) 底 {l.y:F1} 地面 {lo:F1}~{hi:F1}"); }
                int h = Hit(l, -.35f, i); if (h > i) { var o = Lots[h]; if (!o.key.StartsWith("fence") && !o.key.StartsWith("c_wall")) { over++; sb.AppendLine($"重疊 {l.key} × {o.key} ({l.x:F0},{l.z:F0})"); } }
            }
            return $"擺設檢查：共 {Lots.Count} 件，壓路 {road}、懸空 {air}、埋住 {bury}、重疊 {over}\n" + sb;
        }
    }
}
