using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Medieval
{
    public enum PoiType { City, Village, Port, Lighthouse, Plains, Abbey, GreatTree, Circle, Nest, Fort, Ruins, Swamp, Hamlet, Mine, Colossus, Sky, DragonHill, Willow, Antler, Resin, Mirror, Battle, Inn, Graves, Observatory, Post, Spring, Vigil, Fang, Cinder, Hollow }

    public class Poi
    {
        public string name, desc;
        public PoiType type;
        public float x, z, r, y;
        public float fix = float.NaN;
        public Vector3 Pos { get { return new Vector3(x, y, z); } }
    }

    public struct BridgeSeg { public Vector3 a, b; public float hump; public int kind; public float Y(float t) { return a.y + (b.y - a.y) * t + hump * 4 * t * (1 - t); } }

    /// 整個世界的資料：高度、地表材質、道路、河流、地標。
    public static class WorldMap
    {
        public const float SkyHeight=716;
        public const float Size = 6144, Half = 3072, Cell = 4;
        public const int N = 1537;
        public static float[] H;
        public static Color32[] W0; // 泥土, 沙, 岩石, 雪
        public static Color32[] W1; // 秋草, 沼澤, 麥田, 石板
        public static byte[] Forest; // 森林密度
        public static byte[] Road;   // 道路遮罩
        public static readonly List<Poi> Pois = new List<Poi>();
        public static readonly List<Vector3> Lairs = new List<Vector3>(); // 首領巢穴
        public static readonly List<Vector3> Camps = new List<Vector3>(); // 盜匪營地
        public static readonly List<BridgeSeg> Bridges = new List<BridgeSeg>();
        public static float Progress;
        public static readonly List<List<Vector3>> RoadLines = new List<List<Vector3>>(); public static readonly List<Site> Sites = new List<Site>();

        static void P(PoiType t, string name, string desc, float x, float z, float r, float fix = float.NaN)
        {
            Pois.Add(new Poi { type = t, name = name, desc = desc, x = x, z = z, r = r, fix = fix });
        }
        public static Poi Get(PoiType t) { foreach (var p in Pois) if (p.type == t) return p; return null; }

        static void DefinePois()
        {
            Pois.Clear();
            P(PoiType.Village, "麥溪村", "旅程開始的地方，溪水繞著麥田流過", -350, -760, 85);
            P(PoiType.City, "王城 艾登堡", "王國的心臟，三百多戶人家住在城牆裡", 40, 250, 285);
            P(PoiType.DragonHill, "龍眠丘", "赤龍在山丘上曬太陽", -90, -960, 48);
            P(PoiType.Port, "銀鷗港", "南方海岸最熱鬧的港口", 640, -2500, 120, 4.5f);
            P(PoiType.Lighthouse, "守望燈塔", "百年來為船隻指路的火光", -640, -2560, 46);
            P(PoiType.Plains, "金穗村", "風車在麥浪上轉動", 1330, -330, 110);
            P(PoiType.Abbey, "紅葉修道院", "楓林深處的鐘聲", -1560, -1230, 75);
            P(PoiType.GreatTree, "世界樹", "千年古樹的燈火指向藏書室", -1950, 330, 70);
            P(PoiType.Hamlet, "橡影村", "伐木人的林中小村", -1080, -150, 62);
            P(PoiType.Circle, "巨石陣", "沒有人知道是誰立起這些石頭", 1012, 748, 60);
            P(PoiType.Mine, "鐵砧礦鎮", "爐火終年不熄的礦工之家", 1250, 1560, 75);
            P(PoiType.Fort, "霜牙堡", "鎮守北境的雪中要塞", -950, 1560, 80);
            P(PoiType.Nest, "龍脊峰", "雲層之上的龍巢", 180, 2230, 75, 392);
            P(PoiType.Ruins, "沉月湖遺跡", "一半沉在水裡的古老神殿", 2090, 1240, 80, 1.6f);
            P(PoiType.Swamp, "霧沼小屋", "綠色燈火在霧中搖晃", 1960, -1390, 42, 1.8f);
            P(PoiType.Colossus, "沉睡巨像", "跪在東岸的石頭騎士", 2420, 60, 60);
            P(PoiType.Sky, "天空遺跡", "騎龍穿越雲海，尋找雲上浮島", -420, 900, 170);
            P(PoiType.Willow, "柳岸村", "渡船人與釀酒人的村子", 470, -1330, 78);
            P(PoiType.Antler, "鹿角村", "獵人把鹿角掛在每一扇門上", 1950, -560, 72);
            P(PoiType.Resin, "松脂村", "空氣裡永遠是木頭的香味", -760, 760, 66);
            P(PoiType.Mirror, "鏡湖村", "清晨的湖面像一面鏡子", 880, 250, 70);
            P(PoiType.Battle, "斷劍原", "三百年前，巨劍在這裡斷成兩截", 783, -974, 95);
            P(PoiType.Inn, "十字路旅店", "往東的旅人都在這裡過夜", 596, 92, 46);
            P(PoiType.Graves, "無名墓園", "沒有名字的人，也有人記得", -522, -1741, 50);
            P(PoiType.Observatory, "觀星塔", "學者在塔頂計算石頭唱歌的日子", 1500, 520, 42);
            // Append only. Old saves use the position in Pois as the discovery bit.
            P(PoiType.Post,"赤楓驛站","領取郵袋，送往銀鷗港",-752,-1038,36);
            P(PoiType.Spring,"白鹿靈泉","清晨以藥水喚醒林泉",-1350,530,36);
            P(PoiType.Vigil,"風燭哨塔","入夜後重燃山口的烽火",440,1160,38);
            P(PoiType.Fang,"裂牙獵場","狼群正沿著破車的氣味狩獵",1320,-983,45);
            P(PoiType.Cinder,"灰燼祭壇","焚林祭司在此召喚火雨",-1590,-505,45);
            P(PoiType.Hollow,"冬誓王塚","北境的誓約騎士守著這座墓",905,1450,45);
        }

        public static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0, Math.Min(1, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }
        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        static float Dist(float x, float z, float cx, float cz) { x -= cx; z -= cz; return (float)Math.Sqrt(x * x + z * z); }

        static readonly float[][] RiverPts = {
            new float[]{ -260,1640, -470,1180, -520,760, -330,420, -290,60, -420,-330, -545,-640, -520,-900, -300,-1230, -20,-1560, 210,-1900, 300,-2250, 330,-2700 },
            new float[]{ 2090,1240, 2330,820, 2150,420, 2250,-160, 2520,-420, 3000,-520 },
            new float[]{ -1500,1150, -1560,760, -1420,380, -1500,-40, -1330,-480, -1180,-880, -1230,-1350, -1080,-1800, -1180,-2300, -1240,-2900 },
        };

        public static float AutumnMask(float x, float z)
        {
            float d = Dist(x, z, -1600, -1300) + (Noise.Fbm(x / 300, z / 300, 3, 50) - 0.5f) * 420;
            return 1 - Smooth(620, 860, d);
        }
        public static float SwampMask(float x, float z)
        {
            float d = Dist(x, z, 1950, -1400) + (Noise.Fbm(x / 260, z / 260, 3, 51) - 0.5f) * 380;
            return 1 - Smooth(330, 560, d);
        }
        public static float WoodMask(float x, float z)
        {
            float d = Dist(x, z, -1780, 230) + (Noise.Fbm(x / 320, z / 320, 3, 52) - 0.5f) * 600;
            return 1 - Smooth(620, 980, d);
        }
        static float NorthMask(float x, float z)
        {
            return Smooth(1250, 2050, z + (Noise.Fbm(x / 500, z / 500, 3, 53) - 0.5f) * 500 - Math.Abs(x - 100) * 0.22f);
        }

        static float SegDist(float px, float pz, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az;
            float t = ((px - ax) * dx + (pz - az) * dz) / (dx * dx + dz * dz);
            t = Math.Max(0, Math.Min(1, t));
            return Dist(px, pz, ax + dx * t, az + dz * t);
        }

        static float BaseHeight(float x, float z)
        {
            float wx = (Noise.Fbm(x / 760, z / 760, 4, 1) - 0.5f) * 1900, wz = (Noise.Fbm(x / 760, z / 760, 4, 2) - 0.5f) * 1900;
            float ex = (x + wx) / 2960, ez = (z + wz * 0.7f) / 2960;
            float e = (float)Math.Pow(Math.Pow(Math.Abs(ex), 3.2) + Math.Pow(Math.Abs(ez), 3.2), 1 / 3.2);
            float edge = Math.Max(Math.Abs(x), Math.Abs(z)) / Half;
            float mask = (1 - Smooth(0.80f, 1.0f, e)) * (1 - Smooth(0.93f, 0.995f, edge));

            float f = Noise.Fbm(x / 620, z / 620, 4, 3);
            float hills = 9 + 58 * f * f + 26 * Noise.Fbm(x / 210, z / 210, 3, 4) * f + 3f * Noise.N(x / 46, z / 46, 5);
            // 丘陵帶與寬闊山谷
            float belt = Smooth(0.46f, 0.70f, Noise.Fbm(x / 880 + 7.3f, z / 880 - 2.1f, 3, 21));
            belt *= Smooth(170, 460, Dist(x, z, -350, -760)) * Smooth(230, 520, Dist(x, z, 40, 250)) * Smooth(170, 420, Dist(x, z, 1330, -330));
            hills += belt * (28 + 135 * Noise.Ridge(x / 560, z / 560, 5, 22));
            hills += 14f * (Noise.Fbm(x / 130, z / 130, 3, 23) - 0.35f);
            float swamp = SwampMask(x, z);
            if (swamp > 0) hills = Lerp(hills, -0.7f + 3.0f * Noise.Fbm(x / 60, z / 60, 3, 6), swamp);

            float north = NorthMask(x, z);
            if (north > 0)
            {
                float r = Noise.Ridge(x / 900, z / 900, 6, 7);
                hills += north * (60 + 400 * r * (0.45f + 0.55f * Noise.N(x / 800, z / 800, 8)));
            }
            // 東北的矮山與西岸山脈
            float ne = Smooth(700, 1300, x + z * 0.4f) * Smooth(1150, 1500, z) * (1 - north);
            if (ne > 0) hills += ne * 90 * Noise.Ridge(x / 420, z / 420, 4, 9);
            float west = 1 - Smooth(250, 520, Math.Abs(x + 2560 + (Noise.N(z / 400, 3, 10) - 0.5f) * 300));
            if (west > 0) hills += west * 150 * Noise.Ridge(x / 520, z / 520, 5, 11) * Smooth(-1500, -700, z);

            // 沉月湖
            float lake = 1 - Smooth(210, 380, Dist(x, z, 2090, 1240) + (Noise.Fbm(x / 160, z / 160, 3, 12) - 0.5f) * 140);
            if (lake > 0) hills = Lerp(hills, -6, lake);
            // 王城湖
            float lake2 = 1 - Smooth(90, 210, Dist(x, z, 640, 380) + (Noise.Fbm(x / 120, z / 120, 3, 13) - 0.5f) * 110);
            if (lake2 > 0) hills = Lerp(hills, -5, lake2);

            float h = Lerp(-20, hills, mask);
            if (mask > 0.02f && mask < 0.98f && h > -2 && h < 3) h *= 0.75f; // 平緩海灘

            // 河流
            float rx = x + (Noise.Fbm(x / 170, z / 170, 3, 14) - 0.5f) * 130, rz = z + (Noise.Fbm(x / 170, z / 170, 3, 15) - 0.5f) * 130;
            float best = 9999;
            for (int k = 0; k < RiverPts.Length; k++)
            {
                var p = RiverPts[k];
                for (int i = 0; i + 3 < p.Length; i += 2)
                    best = Math.Min(best, SegDist(rx, rz, p[i], p[i + 1], p[i + 2], p[i + 3]));
            }
            if (best < 420)
            {
                float bank;
                if (best < 9) bank = -3f;
                else if (best < 24) bank = Lerp(-3f, 2.4f, (best - 9) / 15);
                else { float q = best - 24; bank = 2.4f + q * 0.10f + q * q * 0.0042f; }
                if (bank < h) h = bank + (h - bank) * Smooth(90, 420, best);
            }
            return h;
        }

        static readonly float[][] RoadPts = {
            // 麥溪村 -> 王城南門
            new float[]{ -350,-760, -250,-560, -150,-330, 20,-150, 40,-26 },
            // 龍眠丘比村莊高 83 公尺：沿山腰繞上去
            new float[]{ -350,-760, -304,-800, -240,-820, -184,-862, -150,-858, -112,-826, -80,-822, -52,-842, -84,-874, -128,-892, -128,-928, -100,-948 },
            new float[]{ -80,-822, -48,-800, -14,-782, 10,-804, -8,-860, -4,-936, 32,-1016, 56,-1088, 88,-1168, 120,-1240, 300,-1650, 560,-2050, 640,-2480 },
            new float[]{ 640,-2480, 480,-2400, 0,-2330, -420,-2400, -640,-2560 },
            // 王城東門 -> 東方
            new float[]{ 316,250, 440,190, 760,-60, 1330,-330 },
            new float[]{ 316,250, 400,300, 440,560, 640,760, 960,800 },
            new float[]{ 400,300, 360,640, 200,1000, -120,1240, -560,1420, -950,1500 },
            new float[]{ -350,-760, -680,-560, -1080,-150 },
            new float[]{ -1080,-150, -1350,40, -1700,180, -1950,330 },
            new float[]{ -350,-760, -760,-880, -1150,-1080, -1560,-1230 },
            new float[]{ 960,800, 1080,1150, 1250,1560 },
            new float[]{ 960,800, 1420,900, 1800,1080, 1880,1142, 2040,1216 },
            new float[]{ 1330,-330, 1600,-760, 1850,-1150, 1960,-1390 },
            new float[]{ 1330,-330, 1800,-180, 2150,20, 2420,60 },
            new float[]{ 300,-1650, 380,-1480, 470,-1330, 640,-1180, 800,-1060, 1040,-720, 1330,-330 },
            new float[]{ 1600,-760, 1780,-680, 1950,-560, 1960,-380, 1800,-180 },
            new float[]{ -1080,-150, -960,320, -760,760, -840,1160, -950,1500 },
            new float[]{ 760,-60, 860,90, 880,250, 950,500, 960,800 },
            new float[]{ -760,-880, -700,-1330, -560,-1750, -400,-2060, -420,-2400 },
            new float[]{ 1420,900, 1490,720, 1500,520 },
        };

        class RoadLine { public List<Vector3> pts = new List<Vector3>(); public List<bool> bridge = new List<bool>(); }

        static Vector2 Catmull(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return (b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t2 + (b * 3 - a - c * 3 + d) * t3) * 0.5f;
        }

        static float Raw(float x, float z) { return Height(x, z); }

        /// 道路：先畫平滑曲線，靠近舊路就併入舊路，遇水選最短的直線架橋，最後把整條路的坡度磨平
        static List<RoadLine> BuildRoads()
        {
            const float Step = 5; var lines = new List<RoadLine>(); int seed = 200;
            foreach (var rp in RoadPts)
            {
                seed++; float wig = seed == 202 ? 0 : seed == 203 ? .2f : 1; var cps = new List<Vector2>(); for (int i = 0; i < rp.Length; i += 2) cps.Add(new Vector2(rp[i], rp[i + 1]));
                var raw = new List<Vector2>();
                for (int i = 0; i + 1 < cps.Count; i++) { var a = cps[Math.Max(0, i - 1)]; var b = cps[i]; var c = cps[i + 1]; var d = cps[Math.Min(cps.Count - 1, i + 2)]; int steps = Math.Max(4, (int)(Dist(b.x, b.y, c.x, c.y) / 2)); for (int k = 0; k < steps; k++) raw.Add(Catmull(a, b, c, d, k / (float)steps)); }
                raw.Add(cps[cps.Count - 1]); var bs = Even(raw, Step); int n = bs.Count; var pts = new List<Vector2>();
                // 蜿蜒：法線一律取自原本的曲線，偏移不會互相疊加
                for (int i = 0; i < n; i++) { float env = Math.Min(1, Math.Min(i, n - 1 - i) * Step / 170f); env = env * env * (3 - 2 * env); var dir = bs[Math.Min(n - 1, i + 2)] - bs[Math.Max(0, i - 2)]; float l = Math.Max(.001f, (float)Math.Sqrt(dir.x * dir.x + dir.y * dir.y)); float w = (Noise.N(i * Step / 150f, .5f, seed) - .5f) * 46 * env * wig; pts.Add(bs[i] + new Vector2(-dir.y / l, dir.x / l) * w); }
                // 併入已經有的路，避免兩條路貼著走
                for (int i = 0; i < n; i++)
                {
                    float bd = 34; Vector2 bp = default; foreach (var o in lines) for (int k = 0; k + 1 < o.pts.Count; k++) { var u = o.pts[k]; var v = o.pts[k + 1]; if (Math.Abs(u.x - pts[i].x) > 60 || Math.Abs(u.z - pts[i].y) > 60) continue; float dx = v.x - u.x, dz = v.z - u.z, t = Math.Max(0, Math.Min(1, ((pts[i].x - u.x) * dx + (pts[i].y - u.z) * dz) / Math.Max(.01f, dx * dx + dz * dz))); float d = Dist(pts[i].x, pts[i].y, u.x + dx * t, u.z + dz * t); if (d < bd) { bd = d; bp = new Vector2(u.x + dx * t, u.z + dz * t); } }
                    if (bd < 34) { float w = 1 - Smooth(13, 34, bd); pts[i] = pts[i] + (bp - pts[i]) * w; }
                }
                for (int k = 0; k < 3; k++) { var o = new List<Vector2>(pts); for (int i = 1; i + 1 < n; i++) o[i] = (pts[i - 1] + pts[i] * 2 + pts[i + 1]) * .25f; pts = o; }
                pts = Even(pts, Step); for (int k = 0; k < 6; k++) for (int i = 1; i + 1 < pts.Count; i++) { var u = pts[i] - pts[i - 1]; var v = pts[i + 1] - pts[i]; if (u.x * v.x + u.y * v.y < .5f * u.magnitude * v.magnitude) { pts.RemoveAt(i); i--; } } Stop(pts, true); Stop(pts, false); pts = Even(pts, Step); lines.Add(Cross(pts, Step));
            }
            return lines;
        }
        /// 通往地標的路停在門口，不穿過建築
        static void Stop(List<Vector2> pts, bool head)
        {
            var e = head ? pts[0] : pts[pts.Count - 1]; foreach (var p in Pois) { float rb = p.type == PoiType.Abbey ? 39 : p.type == PoiType.Lighthouse ? 13 : p.type == PoiType.GreatTree ? 27 : p.type == PoiType.Swamp ? 20 : p.type == PoiType.Colossus ? 38 : p.type == PoiType.Observatory ? 18 : p.type == PoiType.Ruins ? 36 : 0; if (rb == 0 || Dist(e.x, e.y, p.x, p.z) > rb) continue; while (pts.Count > 12) { int i = head ? 0 : pts.Count - 1; if (Dist(pts[i].x, pts[i].y, p.x, p.z) >= rb) break; pts.RemoveAt(i); } }
        }
        static List<Vector2> Even(List<Vector2> p, float step) { var o = new List<Vector2> { p[0] }; float need = step; for (int i = 0; i + 1 < p.Count; i++) { var a = p[i]; var b = p[i + 1]; float l = Dist(a.x, a.y, b.x, b.y), at = 0; while (l - at >= need) { at += need; need = step; o.Add(a + (b - a) * (at / l)); } need -= l - at; } if (Dist(o[o.Count - 1].x, o[o.Count - 1].y, p[p.Count - 1].x, p[p.Count - 1].y) > step * .5f) o.Add(p[p.Count - 1]); else o[o.Count - 1] = p[p.Count - 1]; return o; }
        static bool Wet(Vector2 p) { float h = Height(p.x, p.y); return h < 1.5f && !(SwampMask(p.x, p.y) > .3f && h > -2.6f); }

        static RoadLine Cross(List<Vector2> pts, float step)
        {
            int n = pts.Count; var pos = new List<Vector2>(); var brid = new List<int>(); int at = 0; var segs = new List<BridgeSeg>();
            while (at < n)
            {
                if (at == 0 || !Wet(pts[at])) { pos.Add(pts[at]); brid.Add(-1); at++; continue; }
                int s0 = at, s1 = at; for (int k = at; k < n && k < s1 + 6; k++) if (Wet(pts[k])) s1 = k; // 中間只露出一點點的沙洲算同一座橋
                float best = 1e9f; int bi = s0 - 1, bj = Math.Min(n - 1, s1 + 1);
                for (int i = Math.Max(0, s0 - 12); i < s0; i++) for (int j = s1 + 1; j < Math.Min(n, s1 + 13); j++) { if (Wet(pts[i]) || Wet(pts[j])) continue; float l = Dist(pts[i].x, pts[i].y, pts[j].x, pts[j].y), wet = 0; for (float q = 1; q < l; q += 2) if (Height(pts[i].x + (pts[j].x - pts[i].x) * q / l, pts[i].y + (pts[j].y - pts[i].y) * q / l) < 1.5f) wet += 2; float turn = 0; { var d = (pts[j] - pts[i]) / Math.Max(1, l); if (i > 3) { var e = pts[i] - pts[i - 4]; float el = Math.Max(1, e.magnitude); turn += 1 - (d.x * e.x + d.y * e.y) / el; } if (j + 4 < n) { var e = pts[j + 4] - pts[j]; float el = Math.Max(1, e.magnitude); turn += 1 - (d.x * e.x + d.y * e.y) / el; } } float sc = wet + l * .35f + turn * 40; if (sc < best) { best = sc; bi = i; bj = j; } }
                while (pos.Count > bi + 1 && pos.Count > 1) { pos.RemoveAt(pos.Count - 1); brid.RemoveAt(brid.Count - 1); }
                Vector2 A = pts[bi], C = pts[bj]; float L = Dist(A.x, A.y, C.x, C.y); var dr = (C - A) / Math.Max(1, L);
                // 橋頭一定踩在夠高的岸上
                float t0 = 0, t1 = L; while (t0 < L * .4f && Height(A.x + dr.x * (t0 + 3), A.y + dr.y * (t0 + 3)) > 2.8f) t0 += 1; while (t1 > L * .6f && Height(A.x + dr.x * (t1 - 3), A.y + dr.y * (t1 - 3)) > 2.8f) t1 -= 1;
                var a = A + dr * t0; var c = A + dr * t1; int id = -1; for (int k = 0; k < Bridges.Count; k++) { var o = Bridges[k]; if (Dist((o.a.x + o.b.x) / 2, (o.a.z + o.b.z) / 2, (a.x + c.x) / 2, (a.y + c.y) / 2) < 45) { id = k; a = new Vector2(o.a.x, o.a.z); c = new Vector2(o.b.x, o.b.z); if (Dist(a.x, a.y, A.x, A.y) > Dist(c.x, c.y, A.x, A.y)) { var tmp = a; a = c; c = tmp; } } }
                float bl = Dist(a.x, a.y, c.x, c.y); if (id < 0) { id = Bridges.Count; Bridges.Add(new BridgeSeg { a = new Vector3(a.x, 0, a.y), b = new Vector3(c.x, 0, c.y), hump = Math.Min(1.7f, bl * .026f), kind = -1 }); }
                float g0 = Dist(A.x, A.y, a.x, a.y); for (float q = step; q < g0 - 2; q += step) { pos.Add(A + (a - A) * (q / g0)); brid.Add(-1); } int bn = Math.Max(2, (int)(bl / step)); for (int k = 0; k <= bn; k++) { pos.Add(a + (c - a) * (k / (float)bn)); brid.Add(id); } float g1 = Dist(c.x, c.y, C.x, C.y); for (float q = step; q < g1 - 2; q += step) { pos.Add(c + (C - c) * (q / g1)); brid.Add(-1); }
                at = bj;
            }
            for (int i = 1; i < pos.Count; i++) if (Dist(pos[i].x, pos[i].y, pos[i - 1].x, pos[i - 1].y) < .8f) { int k = brid[i] >= 0 ? i - 1 : i; pos.RemoveAt(k); brid.RemoveAt(k); i--; }
            n = pos.Count; var y = new float[n]; for (int i = 0; i < n; i++) { float h = Height(pos[i].x, pos[i].y); y[i] = Math.Max(SwampMask(pos[i].x, pos[i].y) > .3f ? 1.9f : 2.8f, h); }
            var hh = (float[])y.Clone(); y = Soft(y, 9, 3);
            foreach (var p in Pois) if (p.type != PoiType.Sky) for (int i = 0; i < n; i++) { float w = 1 - Smooth(p.r * .72f, p.r * 1.12f, Dist(pos[i].x, pos[i].y, p.x, p.z)); if (w > 0) y[i] = Lerp(y[i], hh[i], w); }
            // 橋面高度與引道
            for (int i = 0; i < n; i++) if (brid[i] >= 0 && (i == 0 || brid[i - 1] != brid[i]))
                {
                    int e = i; while (e + 1 < n && brid[e + 1] == brid[i]) e++; var br = Bridges[brid[i]]; bool rev = Dist(pos[i].x, pos[i].y, br.a.x, br.a.z) > 3; float L = Dist(br.a.x, br.a.z, br.b.x, br.b.z);
                    if (br.kind < 0) { float ya = Math.Max(3.5f, Math.Min(7.2f, y[i])), yb = Math.Max(3.5f, Math.Min(7.2f, y[e])), m = (ya + yb) / 2, k = Math.Min(1, L * .045f / Math.Max(.01f, Math.Abs(ya - yb))); ya = m + (ya - m) * k; yb = m + (yb - m) * k; br.a.y = rev ? yb : ya; br.b.y = rev ? ya : yb; br.kind = L < 62 && WoodMask(br.a.x, br.a.z) + AutumnMask(br.a.x, br.a.z) > .5f ? 1 : 0; Bridges[brid[i]] = br; }
                    for (int k = i; k <= e; k++) { float t = (k - i) / (float)(e - i); y[k] = br.Y(rev ? 1 - t : t); }
                    float yi = y[i], ye = y[e]; for (int k = i - 1; k >= 0 && brid[k] < 0; k--) { float lim = .02f + (i - k) * step * .13f; y[k] = Math.Max(yi - lim, Math.Min(yi + lim, y[k])); } for (int k = e + 1; k < n && brid[k] < 0; k++) { float lim = .02f + (k - e) * step * .13f; y[k] = Math.Max(ye - lim, Math.Min(ye + lim, y[k])); }
                }
            for (int pass = 0; pass < 4; pass++) { var o = (float[])y.Clone(); for (int i = 1; i + 1 < n; i++) if (brid[i] < 0) o[i] = (y[i - 1] + y[i] * 2 + y[i + 1]) * .25f; y = o; }
            var line = new RoadLine(); for (int i = 0; i < n; i++) { line.pts.Add(new Vector3(pos[i].x, y[i], pos[i].y)); line.bridge.Add(brid[i] >= 0); } return line;
        }
        static float[] Soft(float[] y, int rad, int passes) { int n = y.Length; for (int p = 0; p < passes; p++) { var o = new float[n]; for (int i = 0; i < n; i++) { float s = 0; int r = Math.Min(rad, Math.Min(i, n - 1 - i)); for (int k = -r; k <= r; k++) s += y[i + k]; o[i] = s / (2 * r + 1); } y = o; } return y; }

        /// 交會的路互相遷就：讀回整地後的高度，再磨平一次
        static void Settle(List<RoadLine> all)
        {
            foreach (var r in all)
            {
                int n = r.pts.Count; var y = new float[n]; for (int i = 0; i < n; i++) y[i] = r.bridge[i] ? r.pts[i].y : Height(r.pts[i].x, r.pts[i].z) + .05f; var o = Soft(y, 7, 2);
                for (int i = 0; i < n; i++) if (r.bridge[i]) o[i] = y[i]; else { int e = 99; for (int k = 1; k < 14 && e == 99; k++) { if (i - k >= 0 && r.bridge[i - k]) e = -k; else if (i + k < n && r.bridge[i + k]) e = k; } if (e != 99) { float ye = y[i + e], lim = .02f + Math.Abs(e) * .65f; o[i] = Math.Max(ye - lim, Math.Min(ye + lim, o[i])); } }
                for (int p = 0; p < 40; p++) for (int i = 1; i + 1 < n; i++) if (!r.bridge[i]) { float d0 = Dist(r.pts[i].x, r.pts[i].z, r.pts[i - 1].x, r.pts[i - 1].z) * .26f, d1 = Dist(r.pts[i].x, r.pts[i].z, r.pts[i + 1].x, r.pts[i + 1].z) * .26f, lo = Math.Max(o[i - 1] - d0, o[i + 1] - d1), hi = Math.Min(o[i - 1] + d0, o[i + 1] + d1); if (lo > hi) lo = hi = (lo + hi) / 2; o[i] = Math.Max(lo, Math.Min(hi, o[i])); }
                for (int i = 0; i < n; i++) r.pts[i] = new Vector3(r.pts[i].x, o[i], r.pts[i].z);
            }
        }

        /// 全部道路一起求高度：交會與並行的地方一定同高，坡度有上限，前後連續不顛簸
        static void Level(List<RoadLine> all)
        {
            const float Max = .17f, G = 16; var P = new List<Vector3>(); var fix = new List<bool>(); var st = new List<int>(); foreach (var r in all) { st.Add(P.Count); for (int i = 0; i < r.pts.Count; i++) { P.Add(r.pts[i]); fix.Add(r.bridge[i]); } } st.Add(P.Count); int n = P.Count; var y = new float[n]; var y0 = new float[n]; var an = new float[n]; var mx = new float[n]; for (int i = 0; i < n; i++) { mx[i] = Max; for (int k = -3; k <= 3; k++) if (i + k >= 0 && i + k < n && fix[i + k]) mx[i] = .05f; }
            for (int i = 0; i < n; i++) { y[i] = y0[i] = P[i].y; an[i] = .004f; foreach (var p in Pois) if (p.type != PoiType.Sky) { float d = Dist(P[i].x, P[i].z, p.x, p.z); if (d < p.r * 1.05f) { float w = 1 - Smooth(p.r * .7f, p.r * 1.05f, d); if (p.type != PoiType.City) y0[i] = Lerp(y0[i], p.y + .05f, w); an[i] = Math.Max(an[i], w * .6f); } } }
            var cell = new Dictionary<int, List<int>>(); int K(float x, float z) { return ((int)((x + Half) / G)) * 8192 + (int)((z + Half) / G); } for (int i = 0; i < n; i++) { int k = K(P[i].x, P[i].z); if (!cell.TryGetValue(k, out var o)) cell[k] = o = new List<int>(); o.Add(i); }
            var pa = new List<int>(); var pb = new List<int>(); var pw = new List<float>(); for (int l = 0; l + 1 < st.Count; l++) for (int i = st[l]; i < st[l + 1]; i++) for (int ox = -1; ox <= 1; ox++) for (int oz = -1; oz <= 1; oz++) if (cell.TryGetValue(K(P[i].x + ox * G, P[i].z + oz * G), out var o)) foreach (int j in o) if (j >= st[l + 1]) { float d = Dist(P[i].x, P[i].z, P[j].x, P[j].z); if (d < 15) { pa.Add(i); pb.Add(j); pw.Add(1 - Smooth(6, 15, d)); } }
            for (int it = 0; it < 900; it++)
            {
                float relax = it < 700 ? 1 : 0; for (int i = 0; i < n; i++) if (!fix[i]) y[i] += (y0[i] - y[i]) * an[i] * (relax > 0 ? 1 : .3f);
                for (int k = 0; k < pa.Count; k++) { int a = pa[k], b = pb[k]; float d = (y[a] - y[b]) * .5f * pw[k]; if (fix[a] && fix[b]) continue; if (fix[a]) y[b] += d * 2; else if (fix[b]) y[a] -= d * 2; else { y[a] -= d; y[b] += d; } }
                for (int l = 0; l + 1 < st.Count; l++)
                {
                    for (int i = st[l] + 1; i + 1 < st[l + 1]; i++) if (!fix[i]) y[i] += ((y[i - 1] + y[i + 1]) * .5f - y[i]) * .5f;
                    for (int i = st[l]; i + 1 < st[l + 1]; i++) { float m = Dist(P[i].x, P[i].z, P[i + 1].x, P[i + 1].z) * Math.Min(mx[i], mx[i + 1]), d = y[i + 1] - y[i], e = Math.Abs(d) - m; if (e <= 0) continue; e *= Math.Sign(d); if (fix[i] && fix[i + 1]) continue; if (fix[i]) y[i + 1] -= e; else if (fix[i + 1]) y[i] += e; else { y[i] += e * .5f; y[i + 1] -= e * .5f; } }
                }
            }
            for (int l = 0; l + 1 < st.Count; l++) for (int i = st[l]; i < st[l + 1]; i++) all[l].pts[i - st[l]] = new Vector3(P[i].x, y[i], P[i].z);
        }

        /// 所有道路一起整地：路面左右等高，交會處取平均，最後再沿路面磨平
        static void CarveRoads(List<RoadLine> all)
        {
            const float reach = 34; var cell = new Dictionary<int, Vector4>(); // 最近距離, 權重和, 高度和, 最近的是不是橋
            foreach (var r in all)
            {
                var near = new Dictionary<int, Vector3>();
                for (int i = 0; i + 1 < r.pts.Count; i++)
                {
                    var a = r.pts[i]; var b = r.pts[i + 1]; bool br = r.bridge[i] && r.bridge[i + 1]; float dx = b.x - a.x, dz = b.z - a.z, dd = Math.Max(.01f, dx * dx + dz * dz); int x0 = Math.Max(0, GX(Math.Min(a.x, b.x) - reach)), x1 = Math.Min(N - 1, GX(Math.Max(a.x, b.x) + reach) + 1), z0 = Math.Max(0, GX(Math.Min(a.z, b.z) - reach)), z1 = Math.Min(N - 1, GX(Math.Max(a.z, b.z) + reach) + 1);
                    for (int gz = z0; gz <= z1; gz++) for (int gx = x0; gx <= x1; gx++) { float px = gx * Cell - Half, pz = gz * Cell - Half, t = Math.Max(0, Math.Min(1, ((px - a.x) * dx + (pz - a.z) * dz) / dd)), d = Dist(px, pz, a.x + dx * t, a.z + dz * t) + (br ? .05f : 0); if (d > reach) continue; int k = gz * N + gx; if (!near.TryGetValue(k, out var o) || d < o.x) near[k] = new Vector3(d, a.y + (b.y - a.y) * t, br ? 1 : 0); }
                }
                foreach (var kv in near) { var q = kv.Value; float w = 1 / (q.x * q.x * q.x + 3); if (q.z > 0) w *= .02f; if (!cell.TryGetValue(kv.Key, out var o)) cell[kv.Key] = new Vector4(q.x, w, w * q.y, q.z); else cell[kv.Key] = new Vector4(Math.Min(o.x, q.x), o.y + w, o.z + w * q.y, q.x < o.x ? q.z : o.w); }
            }
            foreach (var kv in cell)
            {
                float d = kv.Value.x, y = kv.Value.z / kv.Value.y, h = H[kv.Key]; if (kv.Value.w > 0) { if (d < 6 && h > y - 1.2f) H[kv.Key] = y - 1.2f; continue; }
                float w = 1 - Smooth(5.6f, Math.Min(reach, 13 + Math.Abs(h - y) * 2.4f), d); if (d > 7) w *= Smooth(-1.2f, 1.6f, h); H[kv.Key] = Lerp(h, y - .05f, w); byte m = (byte)(255 * (1 - Smooth(2.6f, 7.6f, d))); if (m > Road[kv.Key]) Road[kv.Key] = m;
            }
            for (int pass = 0; pass < 3; pass++) { var o = new Dictionary<int, float>(); foreach (var kv in cell) { int k = kv.Key; if (kv.Value.x > 9 || kv.Value.w > 0 || k < N || k >= N * N - N) continue; float s = H[k] * 2, c = 2; foreach (int e in new[] { k - 1, k + 1, k - N, k + N }) if (cell.TryGetValue(e, out var q) && q.x < 9 && q.w == 0) { s += H[e]; c++; } o[k] = s / c; } foreach (var kv in o) H[kv.Key] = kv.Value; }
        }

        static int GX(float x) { return (int)Math.Floor((x + Half) / Cell); }

        public static float Height(float x, float z)
        {
            float gx = (x + Half) / Cell, gz = (z + Half) / Cell;
            if (gx < 0 || gz < 0 || gx >= N - 1 || gz >= N - 1) return -20;
            int xi = (int)gx, zi = (int)gz;
            float fx = gx - xi, fz = gz - zi;
            int i = zi * N + xi;
            float h00 = H[i], h10 = H[i + 1], h01 = H[i + N], h11 = H[i + N + 1];
            if (fz > fx) return h00 + (h01 - h00) * fz + (h11 - h01) * fx;
            return h00 + (h10 - h00) * fx + (h11 - h10) * fz;
        }

        public static Vector3 Normal(float x, float z)
        {
            float e = 3;
            float dx = Height(x + e, z) - Height(x - e, z), dz = Height(x, z + e) - Height(x, z - e);
            var n = new Vector3(-dx, 2 * e, -dz);
            return n / (float)Math.Sqrt(n.x * n.x + n.y * n.y + n.z * n.z);
        }

        static int Near(float x, float z)
        {
            int gx = Math.Max(0, Math.Min(N - 1, (int)Math.Round((x + Half) / Cell)));
            int gz = Math.Max(0, Math.Min(N - 1, (int)Math.Round((z + Half) / Cell)));
            return gz * N + gx;
        }
        public static float RoadAt(float x, float z) { return Road[Near(x, z)] / 255f; }
        public static float ForestAt(float x, float z) { return Forest[Near(x, z)] / 255f; }
        public static Color32 W0At(float x, float z) { return W0[Near(x, z)]; }
        public static Color32 W1At(float x, float z) { return W1[Near(x, z)]; }

        public static string RegionName(float x, float z)
        {
            float h = Height(x, z);
            if (h < -3 && (Math.Abs(x) > 2300 || Math.Abs(z) > 2300)) return "無盡之海";
            if (SwampMask(x, z) > 0.5f) return "霧沼";
            if (AutumnMask(x, z) > 0.5f) return "紅葉林";
            if (h > 150 && z > 900) return "龍脊山脈";
            if (h > 130) return "高地山丘";
            if (z > 1150 && x < 500) return "北境雪原";
            if (WoodMask(x, z) > 0.5f) return "古木森林";
            if (z < -1750) return "銀沙海岸";
            if (x > 750 && z < 500) return "金穗平原";
            if (x > 700) return "風石高原";
            return "翠谷平原";
        }

        public static void Generate()
        {
            Progress = 0;
            DefinePois();
            Bridges.Clear();
            H = new float[N * N]; W0 = new Color32[N * N]; W1 = new Color32[N * N]; Forest = new byte[N * N]; Road = new byte[N * N];
            int done = 0;
            Parallel.For(0, N, j =>
            {
                for (int i = 0; i < N; i++) H[j * N + i] = BaseHeight(i * Cell - Half, j * Cell - Half);
                System.Threading.Interlocked.Increment(ref done);
                Progress = done / (float)N * 0.6f;
            });
            // 地標整平
            foreach (var p in Pois)
            {
                if (p.type == PoiType.Sky) { p.y = SkyHeight; continue; }
                if (float.IsNaN(p.fix))
                {
                    float s = 0; int c = 0;
                    for (int a = 0; a < 16; a++) for (int q = 0; q < 4; q++)
                        { s += Math.Max(2, Height(p.x + (float)Math.Cos(a * .3927f) * p.r * q / 3, p.z + (float)Math.Sin(a * .3927f) * p.r * q / 3)); c++; }
                    p.y = Math.Max(4.5f, s / c);
                    if (p.type == PoiType.City) p.y += 5;
                    if (p.type == PoiType.DragonHill) p.y += 9;
                    if (p.type == PoiType.Lighthouse) p.y = Math.Max(p.y, 13);
                }
                else p.y = p.fix;
                bool city = p.type == PoiType.City; float outer = city ? p.r + 80 : p.r * (p.type == PoiType.Nest ? 3.6f : p.type == PoiType.Ruins ? 1.35f : p.type == PoiType.DragonHill ? 2.3f : 1.62f) + 12;
                if (p.type >= PoiType.Willow) { float dv = 0; for (int a = 0; a < 24; a++) for (int q = 0; q < 3; q++) { double an = a * .2618; float rr = p.r * (1.1f + q * .4f); dv = Math.Max(dv, Math.Abs(Height(p.x + (float)Math.Cos(an) * rr, p.z + (float)Math.Sin(an) * rr) - p.y)); } outer = Math.Max(outer, p.r + 25 + dv * 2.8f); }
                int x0 = GX(p.x - outer), x1 = GX(p.x + outer) + 1, z0 = GX(p.z - outer), z1 = GX(p.z + outer) + 1;
                for (int gz = Math.Max(0, z0); gz <= Math.Min(N - 1, z1); gz++)
                    for (int gx = Math.Max(0, x0); gx <= Math.Min(N - 1, x1); gx++)
                    {
                        float px = gx * Cell - Half, pz = gz * Cell - Half;
                        float d = Dist(px, pz, p.x, p.z);
                        float w = 1 - Smooth(p.r, outer, d + (Noise.N(px / 30, pz / 30, 60) - 0.5f) * 14 * Smooth(p.r * 0.9f, p.r * 1.2f, d));
                        if (w <= 0) continue;
                        int k = gz * N + gx;
                        float target = p.y; if (city) { target += CityPlan.Height(px - p.x, pz - p.z); w *= Smooth(-1.5f, 8, H[k]); } if (p.type >= PoiType.Willow) w *= Smooth(-1, 5, H[k]);
                        if (p.type == PoiType.Port) target = pz < p.z - 45 ? Lerp(p.y, -7, Smooth(p.z - 45, p.z - 62, pz)) : p.y;
                        H[k] = Lerp(H[k], target, w);
                    }
            }
            Progress = 0.65f;
            RoadLines.Clear(); { var rl = BuildRoads(); CarveRoads(rl); for (int k = 0; k < 2; k++) { Settle(rl); CarveRoads(rl); } for (int k = 0; k < 2; k++) { Level(rl); CarveRoads(rl); } foreach (var r in rl) RoadLines.Add(r.pts); }
            // Road carving can offset the approaches from the fixed city wall by several metres.
            var cityPOI=Get(PoiType.City);
            float apothem=CityPlan.R*(float)Math.Cos(Math.PI/CityPlan.Sides);
            for(int side=0;side<2;side++)
            {
                float x=cityPOI.x+(side==0?apothem:0), z=cityPOI.z-(side==1?apothem:0);
                int u=(int)((x+Half)/Cell), v=(int)((z+Half)/Cell);
                for(int j=v-11;j<=v+11;j++)for(int i=u-11;i<=u+11;i++)
                {
                    float dx=Math.Abs(i*Cell-Half-x),dz=Math.Abs(j*Cell-Half-z);
                    float ramp=Smooth(11,40,side==0?dx:dz);
                    float edge=Smooth(12,27,side==0?dz:dx);
                    int idx=j*N+i;
                    H[idx]=Lerp(cityPOI.y,H[idx],Math.Max(ramp,edge));
                }
            }
            Progress = 0.7f; PickCamps(); PickLairs(); PickSites();

            // 地表材質
            done = 0;
            Parallel.For(0, N, j =>
            {
                for (int i = 0; i < N; i++) Paint(i, j);
                System.Threading.Interlocked.Increment(ref done);
                Progress = 0.7f + done / (float)N * 0.3f;
            });
            Progress = 1;
        }

        /// 沿著道路每隔一段距離放一處小景
        static void PickSites()
        {
            Sites.Clear(); float[] rad = { 6, 11, 19, 11, 6, 5, 8 }; int[] order = { 5, 2, 1, 0, 3, 6, 4, 2, 0, 5, 1, 3 }; int n = 0;
            for (int l = 0; l < RoadLines.Count; l++)
            {
                var pts = RoadLines[l]; float acc = -40; for (int i = 6; i + 6 < pts.Count; i++)
                {
                    acc += Dist(pts[i].x, pts[i].z, pts[i - 1].x, pts[i - 1].z); if (acc < 205) continue; var d = pts[i + 1] - pts[i - 1]; float len = (float)Math.Sqrt(d.x * d.x + d.z * d.z); int kind = order[n % order.Length]; float r = rad[kind]; bool put = false;
                    for (int s = 0; s < 2 && !put; s++)
                    {
                        float sg = (n + s) % 2 == 0 ? 1 : -1, nx = d.z / len * sg, nz = -d.x / len * sg, off = 6.5f + r, x = pts[i].x + nx * off, z = pts[i].z + nz * off, h = Height(x, z); if (h < 3) continue; bool ok = true; foreach (var p in Pois) if (p.type != PoiType.Sky && Dist(x, z, p.x, p.z) < p.r * 1.25f + r + 12) ok = false; foreach (var c in Camps) if (Dist(x, z, c.x, c.z) < 50) ok = false; foreach (var c in Lairs) if (Dist(x, z, c.x, c.z) < 60) ok = false; foreach (var q in Sites) if (Dist(x, z, q.p.x, q.p.z) < 120) ok = false;
                        for (int k = 0; k < 16 && ok; k++) { double a = k * .3927; float q = k % 2 == 0 ? r * .9f : r * .5f, xx = x + (float)Math.Cos(a) * q, zz = z + (float)Math.Sin(a) * q; if (Math.Abs(Height(xx, zz) - h) > (r > 12 ? 1.5f : 1.0f) || RoadAt(xx, zz) > .3f) ok = false; } if (!ok) continue;
                        Sites.Add(new Site { p = new Vector3(x, h, z), yaw = (float)(Math.Atan2(-nx, -nz) * 180 / Math.PI), r = r, kind = kind }); put = true;
                    }
                    if (put) { acc = 0; n++; } else acc = 180;
                }
            }
        }

        /// 在道路與森林附近挑五塊平坦的空地
        static void PickCamps()
        {
            Camps.Clear(); float[] a = { -760, -520, 760, -760, 520, 640, -1350, 520, 1650, 420 };
            for (int c = 0; c < 5; c++)
            {
                float best = 1e9f; Vector3 bp = default; for (int i = 0; i < 900; i++)
                {
                    float an = Noise.Hash(i, c, 31) * 6.2832f, q = (float)Math.Sqrt(Noise.Hash(i, c, 32)) * 330, x = a[c * 2] + (float)Math.Cos(an) * q, z = a[c * 2 + 1] + (float)Math.Sin(an) * q, h = Height(x, z); if (h < 5 || h > 170 || RoadAt(x, z) > 0.05f) continue; bool ok = true; foreach (var p in Pois) if (p.type != PoiType.Sky && Dist(x, z, p.x, p.z) < p.r + 150) ok = false; if (!ok) continue;
                    float bump = 0; for (int k = 0; k < 12; k++) { float ka = k * 0.5236f; for (int m = 1; m <= 2; m++) { float xx = x + (float)Math.Cos(ka) * 8 * m, zz = z + (float)Math.Sin(ka) * 8 * m; bump = Math.Max(bump, Math.Abs(Height(xx, zz) - h)); if (RoadAt(xx, zz) > 0.05f) bump += 5; } } float sc = bump + (1 - WoodMask(x, z)) * 0.8f; if (sc < best) { best = sc; bp = new Vector3(x, h, z); }
                }
                if (best < 1e8f) Camps.Add(bp);
            }
        }

        /// 首領的巢穴：離村鎮與道路夠遠的平坦空地
        static void PickLairs()
        {
            Lairs.Clear(); float[] a = { -1500, -640, 1560, -1120, 1300, 1010, 2250, -220, -2150, 640, -1960, -1520, 1080, -1290, 640, 2060, -1560, 1960 };
            for (int c = 0; c < a.Length / 2; c++)
            {
                float best = 1e9f; var bp = new Vector3(0, -999, 0); for (int i = 0; i < 1100; i++)
                {
                    float an = Noise.Hash(i, c, 51) * 6.2832f, q = (float)Math.Sqrt(Noise.Hash(i, c, 52)) * 420, x = a[c * 2] + (float)Math.Cos(an) * q, z = a[c * 2 + 1] + (float)Math.Sin(an) * q; if (Math.Abs(x) > 2600 || Math.Abs(z) > 2450) continue; float h = Height(x, z); if (h < 3 || h > 330 || RoadAt(x, z) > .05f) continue; bool ok = true; foreach (var p in Pois) if (p.type != PoiType.Sky && Dist(x, z, p.x, p.z) < p.r + 90) { ok = false; break; } if (ok) foreach (var p in Camps) if (Dist(x, z, p.x, p.z) < 160) ok = false; if (ok) foreach (var p in Lairs) if (Dist(x, z, p.x, p.z) < 220) ok = false; if (!ok) continue;
                    float bump = 0; for (int k = 0; k < 12; k++) { float ka = k * .5236f; for (int m = 1; m <= 2; m++) { float xx = x + (float)Math.Cos(ka) * 9 * m, zz = z + (float)Math.Sin(ka) * 9 * m; bump = Math.Max(bump, Math.Abs(Height(xx, zz) - h)); if (RoadAt(xx, zz) > .05f) bump += 5; } } if (bump < best) { best = bump; bp = new Vector3(x, h, z); }
                }
                Lairs.Add(bp);
            }
        }

        static byte B(float f) { return (byte)Math.Max(0, Math.Min(255, f * 255)); }

        static void Paint(int i, int j)
        {
            int k = j * N + i;
            float x = i * Cell - Half, z = j * Cell - Half, h = H[k];
            float hx = H[j * N + Math.Min(N - 1, i + 1)] - H[j * N + Math.Max(0, i - 1)];
            float hz = H[Math.Min(N - 1, j + 1) * N + i] - H[Math.Max(0, j - 1) * N + i];
            float slope = (float)Math.Sqrt(hx * hx + hz * hz) / (2 * Cell);
            float nz = Noise.Fbm(x / 70, z / 70, 3, 70);
            float swamp = SwampMask(x, z), autumn = AutumnMask(x, z), wood = WoodMask(x, z);

            float sand = (1 - Smooth(1.6f, 3.4f, h + nz * 2 - 1)) * (1 - swamp);
            float alt = h + (nz - 0.5f) * 90 + Math.Max(0, (z - 1300) * 0.06f) - Smooth(1500, 700, z) * 125;
            float snow = Smooth(105, 150, alt) * (1 - Smooth(0.85f, 1.25f, slope));
            if (z > 1200) snow = Math.Max(snow, Smooth(1250, 1500, z + (nz - 0.5f) * 420 - Math.Max(0, x - 500) * 0.55f) * (1 - Smooth(0.75f, 1.1f, slope)) * Smooth(2, 5, h));
            float rock = Smooth(0.62f, 0.9f, slope + (nz - 0.5f) * 0.25f);
            rock = Math.Max(rock, Smooth(70, 130, alt) * 0.6f);
            float road = Road[k] / 255f;
            float dirt = road * 1.25f;
            float cob = 0, wheat = 0;

            foreach (var p in Pois)
            {
                if (p.type == PoiType.Sky) continue;
                float d = Dist(x, z, p.x, p.z);
                if (d > p.r * 1.3f + 260) continue;
                if (p.type == PoiType.City)
                {
                    float lx = x - p.x, lz = z - p.z;
                    if (d < 292) { float sd = CityPlan.Dist(lx, lz); if (sd < 1.2f || CityPlan.Castle(lx, lz)) cob = 1.35f; else if (d < 262) { float hill = Dist(lx, lz, 0, CityPlan.HillZ); if (hill > CityPlan.HillR + 40) dirt = Math.Max(dirt, 0.62f + nz * 0.55f); else rock = Math.Max(rock, 0.75f * Smooth(0.35f, 0.6f, slope)); } }
                }
                else if (p.type == PoiType.Village || p.type == PoiType.Plains || p.type == PoiType.Hamlet || p.type == PoiType.Mine || p.type == PoiType.Port || p.type >= PoiType.Willow && p.type != PoiType.Battle && p.type != PoiType.Observatory)
                {
                    dirt = Math.Max(dirt, 1.15f * (1 - Smooth(p.r * 0.20f, p.r * 0.42f, d + (nz - 0.5f) * 44)));
                    if (p.type == PoiType.Port && z < p.z - 28 && d < p.r) cob = 1.2f;
                    // 麥田
                    if ((p.type == PoiType.Plains && d < 430 || p.type == PoiType.Village && d < 215 || p.type == PoiType.Willow && d < 190 || p.type == PoiType.Mirror && d < 170 && x > p.x) && d > p.r * 0.9f && slope < 0.3f && h > 3 && road < 0.1f)
                    {
                        float a = 0.32f; float ux = x * (float)Math.Cos(a) + z * (float)Math.Sin(a), uz = -x * (float)Math.Sin(a) + z * (float)Math.Cos(a);
                        int fx = (int)Math.Floor(ux / 64), fz = (int)Math.Floor(uz / 48);
                        float ix = ux / 64 - fx, iz = uz / 48 - fz;
                        if (Noise.Hash(fx, fz, 77) < 0.62f && ix > 0.08f && iz > 0.1f) wheat = 1.1f;
                    }
                }
                else if (p.type == PoiType.Abbey || p.type == PoiType.Ruins || p.type == PoiType.Fort)
                {
                    if (d < p.r * 0.75f && nz > 0.42f) cob = 0.9f;
                }
                else if (p.type == PoiType.Nest && d < p.r * 1.1f) { rock = Math.Max(rock, 0.9f); snow *= 0.55f; }
                else if (p.type == PoiType.Battle && d < p.r * 1.1f) dirt = Math.Max(dirt, Smooth(.42f, .58f, nz) * 1.0f * (1 - Smooth(p.r * .7f, p.r * 1.1f, d)));
                else if (p.type == PoiType.Circle && d < 30) dirt = Math.Max(dirt, 0.8f * (1 - d / 30));
            }
            float camp = 1e9f; foreach (var c in Camps) camp = Math.Min(camp, Dist(x, z, c.x, c.z)); foreach (var c in Lairs) camp = Math.Min(camp, Dist(x, z, c.x, c.z) - 4); if (camp < 15) dirt = Math.Max(dirt, 1.1f * (1 - Smooth(7, 15, camp + (nz - 0.5f) * 8)));
            if (wheat > 0) { autumn *= 0.3f; dirt *= 0.5f; }
            if (h < 0.3f) { sand = Math.Max(sand, 0.8f * (1 - swamp)); }
            W0[k] = new Color32(B(dirt / 1.5f), B(sand / 1.5f), B(rock / 1.5f), B(snow / 1.5f));
            W1[k] = new Color32(B(autumn * 0.62f / 1.0f), B(swamp * 0.62f), B(wheat / 1.5f), B(cob / 1.5f));

            // 森林
            float clump = Noise.Fbm(x / 190, z / 190, 3, 80);
            float fo = 0.9f * wood * Smooth(0.28f, 0.42f, clump);
            fo = Math.Max(fo, 0.72f * autumn * Smooth(0.3f, 0.46f, clump));
            fo = Math.Max(fo, 0.35f * swamp);
            float north = Smooth(850, 1250, z);
            fo = Math.Max(fo, (0.45f + 0.25f * north) * Smooth(0.54f - 0.08f * north, 0.64f - 0.06f * north, clump));
            fo = Math.Max(fo, 0.012f);
            fo *= (1 - Smooth(185, 270, h)) * (1 - Smooth(0.6f, 0.95f, slope)) * Smooth(2.2f, 5f, h + swamp * 3) * (1 - Math.Min(1, road * 4));
            if (wheat > 0) fo = 0;
            foreach (var p in Pois)
            {
                if (p.type == PoiType.Sky) continue;
                float d = Dist(x, z, p.x, p.z);
                float keep = p.type == PoiType.Hamlet || p.type == PoiType.GreatTree || p.type == PoiType.Swamp || p.type == PoiType.Abbey ? 0.85f : 1.12f;
                if (d < p.r * keep) fo = 0;
            }
            if (camp < 19) fo = 0; if (fo > 0) foreach (var s in Sites) if (Math.Abs(s.p.x - x) < s.r + 3 && Math.Abs(s.p.z - z) < s.r + 3) fo = 0;
            Forest[k] = B(fo);
        }

        /// 繪製世界地圖（同時用於小地圖）
        public static Color32[] RenderMap(int size)
        {
            var o = new Color32[size * size];
            Parallel.For(0, size, j =>
            {
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * Size - Half, z = (j + 0.5f) / size * Size - Half;
                    float h = Height(x, z);
                    int k = Near(x, z);
                    Vector3 c;
                    if (h < 0)
                    {
                        float d = Math.Min(1, -h / 16);
                        d = (float)Math.Floor(d * 4) / 4;
                        c = new Vector3(Lerp(96, 38, d), Lerp(170, 84, d), Lerp(190, 140, d));
                    }
                    else
                    {
                        var a = W0[k]; var b = W1[k];
                        c = new Vector3(112, 168, 78);
                        int best = 96;
                        void T(int w, int r, int g, int bb) { if (w > best) { best = w; c = new Vector3(r, g, bb); } }
                        T(b.r, 190, 134, 58); T(b.g, 92, 106, 70); T(a.b, 134, 134, 140); T(a.a, 236, 242, 250); T(a.g, 226, 206, 146);
                        T(a.r, 168, 128, 82); T(b.b, 222, 184, 78); T(b.a, 160, 154, 146);
                        if (Forest[k] > 70 && Noise.Hash(i, j, 4) > 0.3f) c = b.r > 90 ? new Vector3(172, 88, 44) : a.a > 90 ? new Vector3(98, 128, 122) : new Vector3(58, 112, 60);
                        float sh = (Height(x + 8, z + 8) - Height(x - 8, z - 8)) / 16;
                        float f = 1 - Math.Max(-0.35f, Math.Min(0.35f, sh * 0.8f));
                        f = (float)Math.Round(f * 8) / 8;
                        c *= f;
                    }
                    o[j * size + i] = new Color32((byte)Math.Min(255, c.x), (byte)Math.Min(255, c.y), (byte)Math.Min(255, c.z), 255);
                }
            });
            return o;
        }
    }
}
