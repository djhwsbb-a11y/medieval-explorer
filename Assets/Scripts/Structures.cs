using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    public struct LampDef { public Vector3 p; public float range; public Color col; public bool always; }

    public partial class SB : MB
    {
        public readonly List<LampDef> lamps = new List<LampDef>(); public readonly List<Vector3> fires = new List<Vector3>();
        public void Lamp(float x, float y, float z, float range, float r, float g, float b, bool always = false)
        {
            lamps.Add(new LampDef { p = m.P(new Vector3(x, y, z)), range = range, col = new Color(r, g, b), always = always });
        }
        public void Fire(float x, float y, float z, float s, float range)
        {
            var sv = solid; solid = false; var e = emis; emis = 2; var tt = tint; White();
            sway = 60;
            Cyl(x, y, z, s * 0.5f, s * 0.12f, s * 1.3f, 5, L.Fire);
            sway = 0; emis = e; solid = sv; tint = tt;
            if (s > .22f) fires.Add(m.P(new Vector3(x, y, z))); Lamp(x, y + s, z, range, 1.5f, 0.85f, 0.38f, true);
        }
    }

    /// 所有建築物。正面朝 +Z，地面在 y = 0。
    public static partial class Structures
    {
        static Color32 C(int hex) { return new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255); }
        static readonly int[] Roofs = { 0xb5523c, 0xa8603a, 0x4f6f9a, 0x8c4a50, 0x5f7a58 };

        static void Win(SB b, float x, float y, float z, float w, float h, int side)
        {
            // side: 0 +Z, 1 -Z, 2 +X, 3 -X
            b.emis = 1; var s = b.solid; b.solid = false;
            Vector3 n = side == 0 ? new Vector3(0, 0, 1) : side == 1 ? new Vector3(0, 0, -1) : side == 2 ? new Vector3(1, 0, 0) : new Vector3(-1, 0, 0);
            Vector3 r = side < 2 ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
            var c = new Vector3(x, y, z) + n * 0.06f;
            var u = new Vector3(0, h / 2, 0);
            b.Face(c - r * (w / 2) - u, c - r * (w / 2) + u, c + r * (w / 2) + u, c + r * (w / 2) - u, n, L.Window, true);
            b.emis = 0;
            b.Box(x + n.x * 0.1f, y - h / 2 - 0.05f, z + n.z * 0.1f, side < 2 ? w + 0.3f : 0.25f, 0.12f, side < 2 ? 0.25f : w + 0.3f, L.Plank);
            b.solid = s;
        }
        public static SB House(int seed, int style = 0) // 0 村屋 1 城市 2 木屋 3 雪地石屋
        { return VillageHome(seed,style); }

        static void Barrel(SB b, float x, float y, float z)
        {
            b.Tint(0xd0a880);
            b.Cyl(x, y, z, 0.38f, 0.48f, 0.5f, 8, L.Plank); b.Cyl(x, y + 0.5f, z, 0.48f, 0.38f, 0.5f, 8, L.Plank, L.Plank); b.White();
        }

        public static SB Church(bool ruined=false,int roofCol=0x5a6f98) => Chapel();

        public static SB WindmillBody()
        {
            var b = new SB();
            b.Cyl(0,-1.7f,0,5.12f,4.99f,1.92f,10,L.Brick,L.Cobble);
            RoundRoom(b,.22f,4.54f,10,L.Brick,1);
            b.Tint(0xf6ead8); b.Cyl(0,3.85f,0,4.48f,3.1f,8.05f,10,L.Plaster);
            b.Tint(0x7a5638); b.Cyl(0, 5.6f, 0, 4.2f, 4.1f, 0.4f, 8, L.Plank, L.Plank); b.Cyl(0, 11.6f, 0, 3.5f, 3.5f, 0.4f, 8, L.Plank, L.Plank);
            b.White();b.Put("wld_tilecap",0,11.98f,0);
            Asset(b,"cornice",Mat.T(0,5.38f,0)*Mat.S(4.0f,1.6f,4.0f));
            Asset(b,"cornice",Mat.T(0,11.17f,0)*Mat.S(3.28f,1.8f,3.28f));
            b.Push(Mat.RY(-22.5f)); b.Pop();
            Win(b, 0, 7.6f, 3.6f, 1.1f, 1.3f, 0); Win(b, 3.6f, 7.6f, 0, 1.1f, 1.3f, 2); Win(b, -3.6f, 7.6f, 0, 1.1f, 1.3f, 3);
            b.BoxB(0,-.8f,4.76f,2,.91f,1.1f,L.Cobble);
            b.Tint(0x7a5638); b.Box(0, 11.8f, 3.6f, 0.5f, 0.5f, 3f, L.Plank); b.White();
            b.Lamp(0, 3, 6, 11, 1.1f, 0.7f, 0.35f);
            return b;
        }
        public static SB WindmillBlades()
        {
            var b = new SB { solid = false };
            b.Tint(0x7a5638); b.Box(0, 0, 0, 0.9f, 0.9f, 0.7f, L.Plank);
            for (int i = 0; i < 4; i++)
            {
                b.Push(Mat.RZ(i * 90 + 20));
                b.Tint(0x7a5638); b.BoxB(0, 0, 0, 0.26f, 9.5f, 0.2f, L.Plank);
                for (int k = 0; k < 5; k++) b.Box(0.8f, 2.4f + k * 1.7f, 0, 1.8f, 0.12f, 0.12f, L.Plank);
                b.Tint(0xf2ead6); b.Double(new Vector3(0.12f, 1.8f, 0.05f), new Vector3(0.12f, 9.3f, 0.05f), new Vector3(1.8f, 9.3f, 0.05f), new Vector3(1.8f, 1.8f, 0.05f), L.Cloth);
                b.Pop();
            }
            return b;
        }

        static void Tower(SB b, float x, float z, float r, float h, int wall, int roof, bool cone = true, int sides = 8)
        {
            b.Cyl(x, -4, z, r * 1.12f, r, h + 4, sides, wall);
            b.Cyl(x, h, z, r * 1.18f, r * 1.18f, 1.6f, sides, wall, wall);
            if (cone)
            {
                b.Tint(roof); b.Cyl(x, h + 1.6f, z, r * 1.42f, 0, r * 2.3f, sides, L.Tile, L.Tile);
                b.Tint(0xe0b84a); b.solid = false; b.Box(x, h + 2.4f + r * 2.3f, z, 0.18f, 3.2f, 0.18f, L.Metal);
                b.Tint(roof); b.sway = 90; b.Double(new Vector3(x + 0.1f, h + 2.6f + r * 2.3f, z), new Vector3(x + 0.1f, h + 3.9f + r * 2.3f, z), new Vector3(x + 2.4f, h + 3.6f + r * 2.3f, z), new Vector3(x + 2.4f, h + 2.9f + r * 2.3f, z), L.Cloth);
                b.sway = 0; b.solid = true;
            }
            else Crown(b, x, h + 1.6f, z, r * 1.1f, sides, wall);
            b.White(); b.solid = false; b.emis = 1;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.5708f + 0.3927f; var d = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a)); var s = new Vector3(-d.z, 0, d.x) * 0.45f;
                foreach (float yy in new[] { h * 0.45f, h * 0.82f })
                {
                    var c = new Vector3(x, yy, z) + d * (r * 1.03f);
                    b.Face(c - s, c - s + new Vector3(0, 1.8f, 0), c + s + new Vector3(0, 1.8f, 0), c + s, d, L.Window, true);
                }
            }
            b.emis = 0; b.solid = true;
        }
        static void Crown(SB b, float x, float y, float z, float r, int n, int wall)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * 6.28318f / n;
                b.Push(Mat.T(x + (float)Math.Cos(a) * r, y, z + (float)Math.Sin(a) * r) * Mat.RY(90 - a * 57.2958f));
                b.BoxB(0, 0, 0, r * 0.45f, 1.3f, 0.8f, wall); b.Pop();
            }
        }

        /// 城牆段（沿本地 X 軸，外側為 +Z）
        static void Wall(SB b, float len, float h, float th, int wall)
        {
            b.BoxB(0, -5, 0, len, h + 5, th, wall, L.Cobble);
            b.BoxB(0, h - 0.8f, th / 2 + 0.3f, len, 0.8f, 0.7f, wall);
            b.BoxB(0, h, th / 2 + 0.2f, len, 0.9f, 0.8f, wall);
            int n = (int)(len / 3.4f);
            for (int i = 0; i < n; i++) b.BoxB(-len / 2 + (i + 0.5f) * len / n, h + 0.9f, th / 2 + 0.2f, 1.7f, 1.1f, 0.8f, wall);
        }
        static void Banner(SB b, float x, float y, float z, float w, float h, int col, int col2)
        { Heraldry(b,x,y,z,w,h,col); }
        static void WallTorch(SB b,float x,float y,float z,float scale,float range,float yaw=0)
        {
            b.Push(Mat.T(x,y,z)*Mat.RY(yaw)*Mat.S(scale));
            Asset(b,"Torch_Metal",0,0,0);
            b.Fire(0,.33f,.258f,.19f,range);
            b.Pop();
        }
        static void IronGrille(SB b,float y,float width,float height,float depth)
        {
            b.Door(Mat.T(0,y,0)*Mat.S(width,height,1),-1);
            for(int i=-1;i<=1;i+=2)
            {
                float x=i*(width*.5f+.56f);
                b.Tint(0xada396);
                b.BoxB(x,-.22f,0,1.12f,height+.26f,depth,L.Brick);
                b.Tint(0x464447);
                for(int j=-1;j<=1;j+=2)
                    b.BoxB(i*(width*.5f-.035f),y,j*.21f,.19f,height,.12f,L.Metal);
                b.White();
            }
        }
        static void GateHouse(SB b, float h, float th, int wall, int roof, int banner)
        {
            // 城門：外側 +Z，通道寬 9
            Tower(b, -9.5f, 0, 5f, h + 7, wall, roof); Tower(b, 9.5f, 0, 5f, h + 7, wall, roof);
            // Raised stone lintel with a guard-operated portcullis.
            float crown=Mathf.Min(11.4f,h+1.6f);
            b.BoxB(0,crown,0,19,h+2-crown,th+3,wall,L.Cobble);
            for(int s=-1;s<=1;s+=2)
                b.Taper(new Vector3(s*4.65f,crown-2.2f,0),new Vector3(s*3.65f,crown+.08f,0),.55f,th+3,2.7f,th+3,wall);
            for (int i = -3; i <= 3; i++) for (int s = -1; s <= 1; s += 2) b.BoxB(i * 1.9f, h + 2, s * (th / 2 + 1.1f), 1.1f, 1.2f, 0.8f, wall);
            IronGrille(b,0,9.08f,crown+.06f,th+3);
            Banner(b, -6.9f, h + 3, th / 2 + 1.62f, 0.01f, 0.01f, banner, 0xf0d060);
            Banner(b, 0, h + 1.4f, th / 2 + 1.6f, 3f, 4.4f, banner, 0xf0d060);
            for (int s = -1; s <= 1; s += 2) WallTorch(b,s*5.18f,4.42f,th/2+1.55f,2.35f,16);
        }

        public static SB City()
        {
            var b = new SB();
            const float R = 152, H = 12, T = 5; int W = L.Brick, roof = 0x4d6fa8;
            float seg = 2 * R * (float)Math.Sin(15 * Math.PI / 180), ap = R * (float)Math.Cos(15 * Math.PI / 180);
            for (int i = 0; i < 12; i++)
            {
                float mid = i * 30; // 角度：0 = +X
                b.Push(Mat.RY(90 - mid) * Mat.T(0, 0, ap));
                bool gate = i == 0 || i == 9; // 東門、南門
                if (gate)
                {
                    GateHouse(b, H, T, W, roof, 0xb03a40);
                    float l = seg / 2 - 13; b.Push(Mat.T(13 + l / 2, 0, 0)); Wall(b, l, H, T, W); b.Pop(); b.Push(Mat.T(-13 - l / 2, 0, 0)); Wall(b, l, H, T, W); b.Pop();
                }
                else Wall(b, seg, H, T, W);
                if (i == 3 || i == 6 || i == 9 || i == 0)
                {
                    // 登城階梯（內側）
                    float sx = gate ? 34 : 8;
                    for (int s = 0; s < 30; s++) b.BoxB(sx - s * 0.75f, -1, -T / 2 - 1.3f, 0.75f, 1 + H * (s + 1) / 30f, 2.6f, W, L.Cobble);
                }
                b.Pop();
                float a = (mid + 15) * 0.0174533f;
                Tower(b, R * (float)Math.Cos(a), R * (float)Math.Sin(a), 7, 19, W, roof);
            }
            // 主堡
            b.Push(Mat.T(0, 0, 72) * Mat.RY(180)); // 正門朝南
            Keep(b, roof);
            b.Pop();
            // 廣場噴泉
            b.Cyl(0, -0.5f, 0, 7, 7, 1.3f, 12, L.Brick, L.Cobble);
            b.solid = false; b.Tint(0x7fd8ea); b.Cyl(0, 0.8f, 0, 6.2f, 6.2f, 0.06f, 12, L.Flat, L.Flat); b.White(); b.solid = true;
            b.Cyl(0, 0.5f, 0, 1.4f, 0.9f, 3.4f, 8, L.Brick); b.Cyl(0, 3.6f, 0, 1f, 2.8f, 0.8f, 8, L.Brick, L.Brick);
            b.Push(Mat.T(0, 4.4f, 0) * Mat.S(1.5f)); Knight(b, 0xb0b4bc); b.Pop();
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * 0.7854f;
                b.Push(Mat.T((float)Math.Cos(a) * 24, 0, (float)Math.Sin(a) * 24) * Mat.RY(-90 - a * 57.2958f));
                if (i != 5 && i != 6 && i != 7 && i != 0) Stall(b, i); else LampPost(b);
                b.Pop();
            }
            for (int i = 0; i < 7; i++) for (int s = -1; s <= 1; s += 2)
                { b.Push(Mat.T(s * 8.6f, 0, -36 - i * 15)); LampPost(b); b.Pop(); b.Push(Mat.T(36 + i * 15, 0, s * 8.6f)); LampPost(b); b.Pop(); }
            b.Push(Mat.T(-88, 0, 22) * Mat.RY(110)); Merge(b, Church()); b.Pop();
            return b;
        }

        public static void Merge(SB b, SB o)
        {
            b.MergeContents(o); int off = b.v.Count;
            for (int i = 0; i < o.v.Count; i++) { b.v.Add(b.m.P(o.v[i])); b.n.Add(b.m.D(o.n[i])); b.uv.Add(o.uv[i]); b.c.Add(o.c[i]); }
            foreach (var i in o.t) b.t.Add(i + off);
            foreach (var i in o.solidT) b.solidT.Add(i + off);
            foreach (var l in o.lamps) { var q = l; q.p = b.m.P(l.p); b.lamps.Add(q); }
        }

        static void Keep(SB b, int roof)
        {
            int W = L.Brick;
            // 基座與階梯
            b.BoxB(0, -3, 0, 62, 6, 46, W, L.Cobble);
            for (int i = 0; i < 8; i++) b.BoxB(0, -1, 23 + (8 - i) * 0.9f - 0.45f, 16, 1 + (i + 1) * 0.375f, 0.9f, W, L.Cobble);
            // 大廳（可進入）40 x 26, 高 17
            float y = 3, w = 40, d = 26, h = 17;
            b.BoxB(0, y, -d / 2, w, h, 2, W); b.BoxB(-w / 2, y, 0, 2, h, d, W); b.BoxB(w / 2, y, 0, 2, h, d, W);
            b.BoxB(-w / 4 - 1.5f, y, d / 2, w / 2 - 3, h, 2, W); b.BoxB(w / 4 + 1.5f, y, d / 2, w / 2 - 3, h, 2, W); b.BoxB(0, y + 7, d / 2, 7, h - 7, 2, W);
            b.Gable(0, y + h, 0, w + 2, d + 2, 11, 1, L.Tile, W, C(roof), C(0xffffff));
            b.Tint(0xc8b8a0); b.BoxB(0, y, 0, w - 2, 0.08f, d - 2, L.Plank); b.White();
            // 紅毯、王座、柱子
            b.solid = false; b.Tint(0xa8323c); b.BoxB(0, y + 0.08f, 2, 4, 0.05f, d - 4, L.Cloth); b.solid = true;
            b.White(); b.BoxB(0, y, -9.5f, 10, 0.4f, 5, W); b.BoxB(0, y + 0.4f, -10, 7, 0.4f, 4, W);
            b.Tint(0xe2b84c); b.BoxB(0, y + 0.8f, -10.6f, 2.2f, 1, 1.6f, L.Metal); b.BoxB(0, y + 0.8f, -11.2f, 2.4f, 4.2f, 0.4f, L.Metal);
            b.Tint(0xa8323c); b.BoxB(0, y + 1.8f, -10.5f, 1.8f, 0.2f, 1.4f, L.Cloth); b.White();
            for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2)
                {
                    b.Cyl(s * 11, y, -8 + i * 5.6f, 1f, 0.9f, h, 8, W);
                    if (i % 2 == 0) WallTorch(b,s*9.6f,y+3.6f,-8+i*5.6f,1.5f,15,-s*90);
                    Win(b, s * (w / 2 + 1), y + 8, -8 + i * 5.6f, 1.4f, 5, s > 0 ? 2 : 3);
                }
            for (int s = -1; s <= 1; s += 2) { Banner(b, s * 9, y + 14, d / 2 + 1.1f, 3.4f, 9, 0xb03a40, 0xf0d060); WallTorch(b,s*5,y+4.1f,d/2+.4f,1.9f,18); Banner(b, s * 6, y + 13, -d / 2 + 1.15f, 3, 8, 0xb03a40, 0xf0d060); }
            Win(b, 0, y + 11.5f, d / 2 + 1, 4, 4.5f, 0);
            // 四角塔與主塔
            Tower(b, -w / 2 - 3, d / 2 - 1, 5.5f, 34, W, roof); Tower(b, w / 2 + 3, d / 2 - 1, 5.5f, 34, W, roof);
            Tower(b, -w / 2 - 3, -d / 2 - 2, 5.5f, 40, W, roof); Tower(b, w / 2 + 3, -d / 2 - 2, 5.5f, 40, W, roof);
            Tower(b, 0, -d / 2 - 7, 8.5f, 58, W, roof, true, 10);
            Tower(b, -11, -d / 2 - 5, 3.2f, 46, W, roof); Tower(b, 11, -d / 2 - 5, 3.2f, 50, W, roof);
        }

        static void LampPost(SB b)
        { IronLamp(b,.82f); }
        public static SB Lantern() { var b = new SB(); LampPost(b); return b; }

        static readonly int[] Cl = { 0xc24a48, 0x4a78b8, 0xd8a840, 0x5c9a58, 0x8a5aa0 };
        static void Stall(SB b, int k)
        { Market(b,k); }
        public static SB StallOnly(int k) { var b = new SB(); Stall(b, k); return b; }

        public static SB Well()
        { return Prop("old-stone-wishing-well",3.24f,-.16f); }
        public static SB Hay()
        { return Prop("rectangular-hay-bale",1.1f,-.09f); }
        public static SB Cart()
        { return Prop("Prop_Wagon",.94f); }
        public static SB Fence()
        { var b = new SB(); for(int i=-1;i<=1;i+=2) Asset(b,"Prop_WoodenFence_Single", Mat.T(i,0,0)*Mat.S(.98f,1.33f,1)); b.Block(0,-.3f,0,4,1.36f,.14f); return b; }
        public static SB Sign()
        { return Prop("wooden-arrow-signpost",2.58f,-.16f); }

        public static SB Fort()
        {
            var b = new SB(); const float R = 58, H = 11; int W = L.DarkBrick;
            float ap = R * 0.7071f, seg = R * 1.4142f;
            for (int i = 0; i < 4; i++)
            {
                b.Push(Mat.RY(i * 90) * Mat.T(0, 0, ap));
                if (i == 2 || i == 1) { EntryTower(b, H+2, 4, 0x3a5a90); float l = seg / 2 - 13; b.Push(Mat.T(13 + l / 2, 0, 0)); Curtain(b, l, H, 4); b.Pop(); b.Push(Mat.T(-13 - l / 2, 0, 0)); Curtain(b, l, H, 4); b.Pop(); }
                else { Curtain(b, seg, H, 4); for (int s = 0; s < 27; s++) b.BoxB(10 - s * 0.75f, -1, -3.2f, 0.75f, 1 + H * (s + 1) / 27f, 2.4f, W, L.Cobble); }
                b.Pop();
                float a = (45 + i * 90) * 0.0174533f; Bastion(b, R * (float)Math.Cos(a), R * (float)Math.Sin(a), 6.5f, 18, true);
            }
            Bastion(b, 4, 16, 11, 26, false); Bastion(b, 4, 16, 6, 38, true);
            for (int i = 0; i < 3; i++) { b.Push(Mat.T(-24 + i * 1f, 0, 22 - i * 19) * Mat.RY(90)); Merge(b, House(300 + i, 3)); b.Pop(); }
            b.Push(Mat.T(12, 0, -14)); b.Cyl(0, -0.3f, 0, 2, 1.8f, 0.8f, 8, L.Brick); BasinFire(b,0,.48f,0,.93f,26); b.Pop();
            for (int i = 0; i < 4; i++) { b.Push(Mat.T(26, 0, -4 + i * 5) * Mat.RY(-90)); b.Tint(0x9a7a5a); b.BoxB(0, 0, 0, 0.2f, 2, 0.2f, L.Plank); b.Tint(0xd8c08a); b.BoxB(0, 1.0f, 0, 0.6f, 0.9f, 0.4f, L.Cloth); b.Box(0, 2.1f, 0, 0.4f, 0.4f, 0.4f, L.Cloth); b.White(); b.Pop(); }
            return b;
        }

        public static SB Abbey()
        {
            var b = new SB();
            b.Push(Mat.T(0, 0, 12)); Merge(b, Church(false, 0x8a4a3c)); b.Pop();
            // 迴廊
            for (int s = -1; s <= 1; s += 2)
            {
                float px=s>0?38:20,pz=s>0?11.2f:-14;
                for(int i=0;i<7;i++){
                    b.Put(Mod.Get("wld_pilaster"),Mat.T(px,-.11f,-14+i*4.2f)*Mat.S(.54f,.76f,.54f));
                    if(i>0&&i<6)b.Put(Mod.Get("wld_pilaster"),Mat.T(20+i*3,-.11f,pz)*Mat.S(.51f,.76f,.51f));
                    if(i==6)continue;
                    Asset(b,"vault",Mat.T(px,2.12f,-11.9f+i*4.2f)*Mat.RY(90)*Mat.S(.97f,.78f,1.5f));
                    Asset(b,"vault",Mat.T(21.5f+i*3,2.35f,pz)*Mat.S(.64f,.72f,1.54f));
                }
                b.BoxB(29, 3.9f, -14 + (s > 0 ? 25.2f : 0), 20, 0.7f, 1.3f, L.Brick); b.BoxB(20 + (s > 0 ? 18 : 0), 3.9f, -1.4f, 1.3f, 0.7f, 26, L.Brick);
            }
            b.BoxB(29, -0.8f, -1.4f, 17, 1, 24, L.Cobble);
            b.Push(Mat.T(29, 0.2f, -1.4f)); Merge(b, Well()); b.Pop();
            b.Push(Mat.T(-26, 0, -14) * Mat.RY(70)); Merge(b, House(411, 3)); b.Pop();
            var r = new Rng(8);
            for (int i = 0; i < 14; i++) { float x = -34 + (i % 5) * 3.4f, z = 14 + (i / 5) * 4; b.Push(Mat.T(x, 0, z) * Mat.RX(r.Range(-8, 8))); b.BoxB(0, -0.3f, 0, 0.9f, 1.3f, 0.25f, L.DarkBrick); b.BoxB(0, 1, 0, 0.6f, 0.25f, 0.25f, L.DarkBrick); b.Pop(); }
            return b;
        }

        public static SB StoneCircle()
        {
            var b = new SB(); var r = new Rng(44); int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.28318f / n; float x = (float)Math.Cos(a) * 25, z = (float)Math.Sin(a) * 25;
                b.Push(Mat.T(x, 0, z) * Mat.RY(90 - a * 57.2958f) * Mat.RX(r.Range(-3, 3)));
                float h = 8.4f + r.Range(-0.5f, 0.3f); if (i == 5 || i == 10) h = 4;
                b.Put(Mod.Get("wld_monolith"),Mat.S(1,h/8.4f,1));
                b.emis = 1; b.solid = false; b.Face(new Vector3(-0.7f, 2.4f, -1f), new Vector3(-0.7f, 3.8f, -0.96f), new Vector3(0.7f, 3.8f, -0.96f), new Vector3(0.7f, 2.4f, -1f), new Vector3(0, 0, -1), L.Rune, true); b.emis = 0; b.solid = true;
                b.Pop();
                if (i % 2 == 0 && i != 10 && i != 4)
                {
                    float a2 = (i + 0.5f) * 6.28318f / n; b.Push(Mat.T((float)Math.Cos(a2) * 24.6f, 8.2f, (float)Math.Sin(a2) * 24.6f) * Mat.RY(90 - a2 * 57.2958f)); b.BoxB(0, 0, 0, 13, 1.7f, 2.2f, L.Rock); b.Pop();
                }
            }
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 0.3f; b.Push(Mat.T((float)Math.Cos(a) * 11, 0, (float)Math.Sin(a) * 11) * Mat.RY(90 - a * 57.2958f)); for(int side=-1;side<=1;side+=2)b.Put(Mod.Get("wld_monolith"),Mat.T(side*2,0,0)*Mat.S(.69f,.85f,.63f)); b.BoxB(0, 7, 0, 6.6f, 1.5f, 1.8f, L.Rock); b.Pop(); }
            b.Cyl(0, -0.6f, 0, 4.2f, 4, 1.2f, 10, L.Rock, L.Cobble); b.BoxB(0, 0.6f, 0, 3.4f, 1.1f, 1.8f, L.Rock);
            b.emis = 2; b.solid = false; b.Tint(0x9af4ff); b.Cyl(0, 3.4f, 0, 0, 0.6f, 0.9f, 4, L.Flat); b.Cyl(0, 4.3f, 0, 0.6f, 0, 1.2f, 4, L.Flat); b.White(); b.emis = 0; b.solid = true;
            b.Lamp(0, 4, 0, 26, 0.35f, 1.0f, 1.2f, true);
            return b;
        }

        static void Knight(SB b,int col)
        {
            // Brass patina over the sculpted knight. Keep weapon and visor relief.
            int start=b.v.Count;
            b.White(); Asset(b,"effigy",0,0,.13f,0,5.02f);
            for(int i=start;i<b.v.Count;i++)
            {
                var uv=b.uv[i];uv.w=-4;b.uv[i]=uv;
                b.c[i]=new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,0);
            }
        }
        static void GalleryKnight(SB b,float x,float y,float z,float yaw,float size,float h)
        {
            b.Push(Mat.T(x,y,z)*Mat.RY(yaw));
            b.Tint(0x8d887d);
            b.Cyl(0,-.12f,0,1.49f,1.44f,.33f,12,L.DarkBrick,L.Cobble);
            b.Cyl(0,.21f,0,1.36f,1.08f,.23f,12,L.Brick,L.Cobble);
            b.Cyl(0,.44f,0,1.05f,.98f,h-.74f,12,L.Brick,L.Cobble);
            b.Tint(0xa39980);b.Cyl(0,h-.30f,0,1.02f,1.24f,.17f,12,L.Brick,L.Cobble);
            b.Cyl(0,h-.13f,0,1.26f,1.26f,.13f,12,L.Cobble,L.Cobble);
            b.Push(Mat.T(0,h-.007f,0)*Mat.S(size));Knight(b,0xc2a575);b.Pop();
            b.White();b.Pop();
        }
        static void BasinFire(SB b,float x,float y,float z,float size,float radius)
        {
            Asset(b,"brazier",x,y,z,0,size);
            b.Fire(x,y+size*.69f,z,size*1.52f,radius);
        }
        static void HangingLight(SB b,float x,float y,float z,float h)
        {
            Asset(b,"lamp_hand",x,y-h*.5f,z,0,h);
            bool solid=b.solid;b.solid=false;b.emis=1;b.Tint(0xffc77e);
            b.Cyl(x,y-h*.28f,z,h*.13f,h*.11f,h*.41f,10,L.Fire);
            b.emis=0;b.solid=solid;b.White();
        }
        public static SB Colossus()
        {
            var b = new SB();
            b.Cyl(0, -3, 0, 24, 21, 5, 10, L.DarkBrick, L.Cobble); b.Cyl(0, 2, 0, 17, 15, 3, 10, L.DarkBrick, L.Cobble);
            for (int s = 0; s < 14; s++) b.BoxB(0, -1, 26 - s * 0.9f, 8, 1 + (s + 1) * 0.36f, 0.95f, L.DarkBrick, L.Cobble);
            b.Push(Mat.T(0, 5, -2) * Mat.S(9)); b.ts = 0.4f; Knight(b, 0xc4c8c0); b.ts = 0.5f; b.Pop();
            // 藤蔓般的草皮與眼睛微光
            b.solid = false; b.emis = 2; b.Tint(0x8ff4ff); b.Box(-1.2f, 42.1f, 1.75f, 1.2f, 0.7f, 0.5f, L.Flat); b.Box(1.2f, 42.1f, 1.75f, 1.2f, 0.7f, 0.5f, L.Flat); b.emis = 0;
            var r = new Rng(3); b.sway = 10;
            for (int i = 0; i < 26; i++) { b.Tint(i % 2 == 0 ? 0x5e9a48 : 0x74ac50); b.Blob(r.Range(-9, 9), r.Range(8, 36), r.Range(-4, 3), r.Range(1, 2.6f), r.Range(0.6f, 1.5f), r.Range(1, 2.4f), 1, 0.2f, i, L.Leaf); }
            b.sway = 0; b.White(); b.solid = true;
            b.Lamp(0, 42, 8, 30, 0.4f, 1, 1.1f, true); b.Lamp(0, 8, 14, 24, 0.3f, 0.8f, 0.9f);
            for (int i = 0; i < 7; i++) { float a = i * 0.9f; b.Push(Mat.T((float)Math.Cos(a) * 33, 0, (float)Math.Sin(a) * 33)); Column(b, i * 7 % 5 + 2, i); b.Pop(); }
            return b;
        }
        static void Column(SB b, float h, int seed)
        {
            b.Put(Mod.Get("wld_pilaster"),Mat.T(0,-.37f,0)*Mat.S(.95f,(h+1.48f)/5.46f,.95f));
        }

        public static SB Temple()
        {
            var b = new SB();
            b.BoxB(0, -3, 0, 34, 4, 46, L.DarkBrick, L.Cobble); b.BoxB(0, 1, 0, 29, 0.5f, 41, L.DarkBrick, L.Cobble);
            for (int s = 0; s < 6; s++) b.BoxB(0, -2.5f, 23 + s * 0.9f + 0.4f, 12, 3.4f - s * 0.4f, 0.9f, L.DarkBrick, L.Cobble);
            var r = new Rng(12);
            for (int i = 0; i < 7; i++) for (int s = -1; s <= 1; s += 2)
                {
                    bool joined=s<0?i<=2:i>=3&&i<=5;
                float h = joined||r.Chance(0.62f) ? 10 : r.Range(2, 7);
                if((s<0&&i<2)||(s>0&&i>=3&&i<5))
                    Asset(b,"vault",Mat.T(s*12,9.37f,-15+i*6)*Mat.RY(90)*Mat.S(1.35f,1.46f,2.94f));
                    b.Push(Mat.T(s * 12, 2, -18 + i * 6)); Column(b, h, i); b.Pop();
                }
            b.BoxB(-12, 12.6f, -12, 2.6f, 1.8f, 15, L.DarkBrick); b.BoxB(12, 12.6f, 6, 2.6f, 1.8f, 14, L.DarkBrick);
            b.Push(Mat.T(4, 1.6f, 8) * Mat.RZ(90) * Mat.RX(20)); b.Cyl(0, -4, 0, 0.8f, 0.75f, 7, 8, L.Brick, L.Brick); b.Pop();
            b.BoxB(0, 1.5f, -14, 7, 1.4f, 4, L.DarkBrick, L.Cobble);
            b.Push(Mat.T(0, 2.9f, -14) * Mat.S(1.6f)); Knight(b, 0xb8c4c0); b.Pop();
            b.solid = false; b.emis = 2; for (int s = -1; s <= 1; s += 2) b.Face(new Vector3(s * 5 - 1, 1.6f, -8), new Vector3(s * 5 - 1, 1.6f, -10), new Vector3(s * 5 + 1, 1.6f, -10), new Vector3(s * 5 + 1, 1.6f, -8), new Vector3(0, 1, 0), L.Rune, true); b.emis = 0; b.solid = true;
            b.Lamp(0, 5, -9, 24, 0.4f, 1.0f, 1.1f, true);
            for (int i = 0; i < 12; i++) { float a = i * 0.55f + 0.3f, q = r.Range(30, 62); b.Push(Mat.T((float)Math.Cos(a) * q, -0.4f, (float)Math.Sin(a) * q) * Mat.RX(r.Range(-9, 9))); Column(b, r.Range(1.5f, 9), i); b.Pop(); }
            return b;
        }

        public static SB Lighthouse()
        {
            var b = new SB();
            b.Cyl(0, -4, 0, 8, 7, 5.5f, 10, L.DarkBrick, L.Cobble);
            RoundRoom(b,1.5f,5f,10,L.Brick,2);
            b.Cyl(0,5.1f,0,4.82f,4.6f,2.4f,10,L.Plaster);
            for (int i = 1; i < 5; i++) { b.Tint(i % 2 == 0 ? 0xf4ece0 : 0xc4504a); b.Cyl(0, 1.5f + i * 6, 0, 5 - i * 0.4f, 4.6f - i * 0.4f, 6, 10, L.Plaster); }
            b.White(); b.Cyl(0, 31.5f, 0, 4.4f, 4.4f, 0.8f, 10, L.Brick, L.Cobble);
            BasinFire(b,0,32.30f,0,2.05f,48);
            for(int i=0;i<8;i++)b.Put(Mod.Get("wld_pilaster"),Mat.RY(i*45)*Mat.T(0,32.26f,2.95f)*Mat.S(.31f,.68f,.31f));
            b.White();b.Put("wld_tilecap",0,35.9f,0);
            for(int i=0;i<5;i++){
                float r=4.94f-i*.4f;
                Asset(b,"cornice",Mat.T(0,i==0?5.04f:1.5f+i*6,0)*Mat.S(r,1.25f,r));
            }
            Asset(b,"cornice",Mat.T(0,31.35f,0)*Mat.S(4.12f,1.62f,4.12f));
            Win(b, 0, 13, 4.25f, 1, 1.6f, 0); Win(b, 0, 21, 3.7f, 1, 1.6f, 0);
            for (int s = 0; s < 4; s++) b.BoxB(0, -1, 9.6f - s * 0.85f, 3, 1 + (s + 1) * 0.36f, 0.9f, L.DarkBrick, L.Cobble);
            b.Lamp(0, 34, 0, 60, 1.8f, 1.2f, 0.6f, true); b.Lamp(0, 4, 8, 14, 1.2f, 0.8f, 0.4f);
            return b;
        }

        public static SB Pier(float len)
        {
            var b = new SB(); b.Tint(0xb8a080);
            b.Box(0, 0, len / 2, 5, 0.3f, len, L.Plank);
            b.White();
            for(float z=2;z<len;z+=6)for(int side=-1;side<=1;side+=2){
                if(z+4<len)Asset(b,"Prop_WoodenFence_Single",Mat.T(side*2.36f,.14f,z+1.86f)*Mat.RY(90)*Mat.S(1.83f,.83f,1));
            }
            for (float z = 2; z < len; z += 6) for (int s = -1; s <= 1; s += 2) b.Cyl(s * 2.2f, -10, z, 0.28f, 0.28f, 11, 6, L.Bark, L.Bark);
            b.White(); b.Push(Mat.T(1.9f, 0.1f, len - 2)); LampPost(b); b.Pop(); b.Push(Mat.T(-1.9f, 0.1f, len * 0.4f)); LampPost(b); b.Pop();
            Barrel(b, 1.6f, 0.15f, len * 0.6f); b.BoxB(-1.5f, 0.15f, len * 0.75f, 1.1f, 1, 1.1f, L.Plank);
            return b;
        }
        public static SB Ship(int k)
        {
            var b = new SB(); b.Tint(0xc09a70);
            // 船殼：分段收窄
            float[] zs = { -9, -6, 0, 6, 9.5f }, ws = { 3.6f, 5, 5.6f, 4, 0.5f }, top = { 3.6f, 2.6f, 2.1f, 2.6f, 3.6f };
            for (int i = 0; i < 4; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Face(new Vector3(s * ws[i] * 0.28f, -1.4f, zs[i]), new Vector3(s * ws[i] / 2, top[i], zs[i]), new Vector3(s * ws[i + 1] / 2, top[i + 1], zs[i + 1]), new Vector3(s * ws[i + 1] * 0.28f, -1.4f, zs[i + 1]), new Vector3(s, 0, 0), L.Plank);
                    b.Face(new Vector3(s * ws[i] * 0.45f, 1.3f, zs[i]), new Vector3(s * ws[i] / 2, top[i], zs[i]), new Vector3(s * ws[i + 1] / 2, top[i + 1], zs[i + 1]), new Vector3(s * ws[i + 1] * 0.45f, 1.3f, zs[i + 1]), new Vector3(-s, 0, 0), L.Plank);
                }
            for (int i = 0; i < 4; i++) b.Face(new Vector3(-ws[i] / 2, 1.3f, zs[i]), new Vector3(-ws[i + 1] / 2, 1.3f, zs[i + 1]), new Vector3(ws[i + 1] / 2, 1.3f, zs[i + 1]), new Vector3(ws[i] / 2, 1.3f, zs[i]), new Vector3(0, 1, 0), L.Plank);
            b.Face(new Vector3(-1, -1.4f, -9), new Vector3(-1.8f, 3.6f, -9), new Vector3(1.8f, 3.6f, -9), new Vector3(1, -1.4f, -9), new Vector3(0, 0, -1), L.Plank);
            b.BoxB(0, 1.3f, -7.2f, 3.6f, 1.9f, 3, L.Plank);
            b.Cyl(0, 1, 0.5f, 0.28f, 0.2f, 13, 6, L.Bark); b.Box(0, 12, 0.5f, 7.4f, 0.2f, 0.2f, L.Bark); b.Box(0, 5.2f, 0.7f, 7.0f, 0.16f, 0.16f, L.Bark);
            b.solid = false;
            for (int i = 0; i < 6; i++)
            {
                b.Tint(i % 2 == 0 ? 0xf2ead6 : Cl[k % 5]); float x0 = -3.45f + i * 1.15f;
                b.Double(new Vector3(x0, 5.2f, 0.8f), new Vector3(x0, 11.9f, 0.65f), new Vector3(x0 + 1.15f, 11.9f, 0.65f), new Vector3(x0 + 1.15f, 5.2f, 0.8f), L.Cloth);
            }
            b.White(); b.Tint(Cl[(k + 1) % 5]); b.Double(new Vector3(0, 13.2f, 0.5f), new Vector3(0, 14.2f, 0.5f), new Vector3(0, 13.9f, -1.6f), new Vector3(0, 13.4f, -1.6f), L.Cloth); b.White();
            b.solid = true; b.Lamp(0, 4.6f, -7, 12, 1.1f, 0.8f, 0.4f);
            return b;
        }

        public static SB WitchHut()
        { return BogHouse(); }

        public static SB Mine()
        {
            var b = new SB();
            // 礦洞口
            b.Blob(0, 3, -16, 17, 14, 10, 2, 0.13f, 5, L.Rock, true);
            for(int side=-1;side<=1;side+=2)b.Blob(side*9.2f,2.2f,-5.1f,6,10,8,2,.09f,side+2,L.Rock,true);
            b.BoxB(0,5,-2,6.6f,2,12.6f,L.DarkBrick);
            for(int side=-1;side<=1;side+=2)b.BoxB(side*2.8f,-1,-2,.8f,6.4f,12.6f,L.DarkBrick);
            OpenGate(b,0,.10f,4.49f,4.86f,5.13f,true);
            Pendant(b,0,5,-1.1f,1.22f);
            b.BoxB(0,-1,-6.2f,5.7f,6.5f,1,L.DarkBrick);
            b.Tint(0xa8805c); for (int i = 0; i < 2; i++) { b.BoxB(-2.7f, -0.5f, 2.9f + i * 1.6f, 0.6f, 6, 0.6f, L.Plank); b.BoxB(2.7f, -0.5f, 2.9f + i * 1.6f, 0.6f, 6, 0.6f, L.Plank); b.BoxB(0, 5.2f, 2.9f + i * 1.6f, 6.6f, 0.7f, 0.7f, L.Plank); }
            b.solid = false; for (int s = -1; s <= 1; s += 2) { b.Tint(0x8a8c94); b.Box(s * 0.7f, 0.1f, 14, 0.12f, 0.14f, 24, L.Metal); }
            b.Tint(0x8a6a48); for (int i = 0; i < 16; i++) b.Box(0, 0.03f, 3 + i * 1.5f, 2.2f, 0.12f, 0.4f, L.Plank); b.solid = true;
            b.White(); b.Tint(0x9a9ca4); b.Taper(new Vector3(0, 0.5f, 16), new Vector3(0, 1.6f, 16), 1.4f, 2, 1.8f, 2.4f, L.Metal); b.Tint(0xe0b040); b.solid = false; b.Blob(0, 1.6f, 16, 0.8f, 0.5f, 1, 1, 0.3f, 3, L.Rock, true); b.solid = true; b.White();
            for(int side=-1;side<=1;side+=2)WallTorch(b,side*3.6f,3.45f,5,1.6f,15);
            // 鐵匠爐
            b.White(); b.Push(Mat.T(22,0,8)*Mat.RY(-60));Merge(b,Smithy());b.Pop();
            Asset(b,"vault",Mat.T(0,4.78f,4.81f)*Mat.S(1.39f,1.27f,2.1f));
            for(int i=-1;i<=1;i+=2)Asset(b,"pilaster",Mat.T(i*2.96f,-.1f,4.74f)*Mat.S(.48f,.9f,.46f));
            return b;
        }

        public static SB GreatTree()
        {
            // The PH jacaranda trunk forks above a fitted root chamber. Only the base needs physics.
            var b=new SB();
            var tree=Mod.Get("wld_boughs");
            b.Put("wld_heartwood");b.solid=false;
            b.Put("wld_bole");b.Put(tree,Mat.I);
            b.sway=7;b.Put("wld_goldenCrown");b.sway=0;b.solid=true;
            b.distant=new SB();b.distant.solid=false;
            b.distant.Put("wld_heartwood");b.distant.Put("wld_bole");
            b.distant.Put("wld_boughs");b.distant.Put("wld_goldenFar");
            b.Lamp(0,6,12,16,.72f,.63f,.45f,true);
            b.Push(Mat.T(0,0,5.4f));
            BaseFloor(b,4.64f,7.7f,.2f,true);
            Facade(b,4.64f,7.7f,.2f,4.15f,2,true,false);
            TileFloor(b,0,4.35f,0,4.8f,8,true);
            RoofKit(b,4.82f,8.1f,4.35f,1.54f,2);
            Pendant(b,0,4.35f,0,1.03f);
            PlaceProp(b,"wooden_bookshelf_worn",0,.2f,-3.06f,0,1.68f);
            Meal(b,-1.44f,.2f,-.14f,90,4);
            Chair(b,-.35f,.2f,0,-90,2);
            PlaceProp(b,"Bookcase_2",1.69f,.2f,-1.29f,-90);
            b.Pop();
            // Suspend modelled lanterns from actual underside vertices in the canopy.
            b.solid=false;
            for(int i=0;i<16;i++){
                float a=i*Mathf.PI/8,rad=23+(i%3)*7.1f;
                Vector3 aim=V(Mathf.Cos(a)*rad,27,Mathf.Sin(a)*rad),anchor=aim;
                float best=float.MaxValue;
                foreach(var v in tree.p){
                    if(v.y<21||v.y>55)continue;
                    float d=(v-aim).sqrMagnitude+v.y*2;
                    if(d<best){best=d;anchor=v;}
                }
                if(best==float.MaxValue)continue;
                float size=i%3==0?2.12f:1.49f;
                var end=anchor-Vector3.up*Mathf.Max(4,anchor.y-(i%4*3.65f+7.2f));
                b.Tint(0x906f41);b.Limb(anchor+Vector3.up*.15f,end,.089f,.089f,.094f,.094f,L.Metal);b.White();
                b.emis=3;Asset(b,"lamp_hand",end.x,end.y-size,end.z,i*55,size);b.emis=0;
                b.Lamp(end.x,end.y-size*.58f,end.z,14,1.20f,.75f,.28f,true);
            }
            b.solid=true;
            return b;
        }

        public static SB DragonNest()
        {
            var b = new SB(); var r = new Rng(21);
            for (int i = 0; i < 18; i++)
            {
                float a = i * 0.349f; if (i > 11 && i < 15) continue;
                float q = r.Range(44, 52), h = r.Range(12, 30);
                b.Push(Mat.T((float)Math.Cos(a) * q, 0, (float)Math.Sin(a) * q) * Mat.RY(90 - a * 57.2958f) * Mat.RX(-r.Range(4, 20)));
                b.Tint(0xb8bcc8); b.Taper(new Vector3(0, -8, 0), new Vector3(0, h, 0), r.Range(10, 15), 9, 2.5f, 2, L.Rock); b.Pop();
            }
            b.White();
            // 巢
            for (int i = 0; i < 26; i++) { float a = i * 0.2417f; b.Tint(i % 2 == 0 ? 0x8a7660 : 0xa08a70); b.Push(Mat.T((float)Math.Cos(a) * 12, 0.7f, (float)Math.Sin(a) * 12) * Mat.RY(-a * 57.3f + r.Range(-25, 25)) * Mat.RX(90 + r.Range(-14, 14))); b.Cyl(0, -3.5f, 0, 0.6f, 0.4f, 7, 6, L.Bark, L.Bark); b.Pop(); }
            int[] eg = { 0xc85048, 0x5a90d0, 0x60b070 };
            for (int i = 0; i < 3; i++) { b.Tint(eg[i]); b.Blob(-3 + i * 2.6f, 1.3f, 2.5f - i % 2 * 2, 1.1f, 1.6f, 1.1f, 2, 0, 1, L.Scale); }
            // 金幣堆
            b.Tint(0xf0c040); b.Blob(18, 0.4f, -14, 7, 3, 6, 2, 0.12f, 6, L.Metal); b.Blob(25, 0.2f, -8, 4, 1.8f, 4, 2, 0.12f, 7, L.Metal);
            b.solid = false; for (int i = 0; i < 40; i++) { b.Push(Mat.T(18 + r.Range(-10, 10), 0.1f, -14 + r.Range(-9, 9)) * Mat.RY(r.Range(0, 180))); b.Tint(i % 6 == 0 ? 0xe04848 : i % 6 == 1 ? 0x58c0f0 : 0xf4d058); b.Box(0, 0.1f, 0, 0.5f, 0.2f, 0.5f, L.Metal); b.Pop(); } b.solid = true;
            // 肋骨
            b.Tint(0xe8e0cc); for (int i = 0; i < 6; i++) for (int s = -1; s <= 1; s += 2) { var p0 = new Vector3(-26 + i * 2.6f, -0.5f, 16 + s * 3); var p1 = p0 + new Vector3(0, 4.4f, s * 1.4f); var p2 = p1 + new Vector3(0, 2, -s * 3f); b.Limb(p0, p1, 0.6f, 0.6f, 0.5f, 0.5f, L.Flat); b.Limb(p1, p2, 0.5f, 0.5f, 0.2f, 0.2f, L.Flat); }
            b.Limb(new Vector3(-28, 0.3f, 16), new Vector3(-10, 0.3f, 16), 0.9f, 0.9f, 0.5f, 0.5f, L.Flat); b.White();
            BasinFire(b,-14,0,-16,.89f,26); b.Lamp(18, 5, -14, 18, 1.2f, 0.9f, 0.3f, true);
            return b;
        }

        public static SB Island(int seed, float R, bool ruins)
        {
            var b=new SB();var r=new Rng(7409+seed*1711);
            // Weathered, stepped cliffs with continuous seams around the entire island.
            const int n=54;
            float[] width={1,1.017f,.941f,.97f,.755f,.63f,.544f,.284f,.12f};
            float[] depth={0,.027f,.083f,.177f,.28f,.49f,.55f,.77f,.841f};
            var rim=new Vector3[depth.Length,n];
            for(int i=0;i<n;i++){
                float a=i*(Mathf.PI*2/n);
                float flank=Mathf.Sin(a*4+seed)*.051f+Mathf.Sin(a*7-seed)*.037f;
                float q=R*(.966f+flank+r.Range(-.034f,.034f));
                float drop=.94f+Mathf.Sin(a*3+seed)*.16f+r.Range(-.145f,.145f);
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                for(int j=0;j<width.Length;j++){
                    float k=depth[j];
                    float noise=j<2?0:r.Range(-.047f,.045f);
                    var shift=new Vector3(.217f*Mathf.Cos(seed),-drop,.21f*Mathf.Sin(seed))*k;
                    rim[j,i]=R*shift+dir*(q*(width[j]+noise));
                }
            }
            var baseRock=new Vector3(.19f*Mathf.Cos(seed),-.919f,.19f*Mathf.Sin(seed))*R;
            for(int i=0;i<n;i++){
                int k=(i+1)%n;
                b.Tri(Vector3.up*.6f,rim[0,i],rim[0,k],Vector3.up,L.Grass);
                // Ring winding stays consistent across undercuts, where the
                // local normal can point inwards relative to the island centre.
                for(int j=1;j<depth.Length;j++){
                    if(j>1)b.Tint(j==3||j==6?0xaaa7a2:j==2?0xc0b5a6:0xdad5cd);
                    int surface=j==1?L.Dirt:L.Rock;
                    Vector3 outward=Vector3.zero;
                    b.Tri(rim[j,i],rim[j-1,i],rim[j-1,k],outward,surface);
                    b.Tri(rim[j,i],rim[j-1,k],rim[j,k],outward,surface);
                }
                b.Tri(baseRock,rim[8,i],rim[8,k],Vector3.zero,L.Rock);
                b.White();
            }

            b.solid = false; b.sway = 16;
            for (int i = 0; i < R * 1.6f; i++) { float a = r.Range(0, 6.28f), q = R * (float)Math.Sqrt(r.Next()) * 0.9f; b.Push(Mat.T((float)Math.Cos(a) * q, 0.3f, (float)Math.Sin(a) * q) * Mat.RY(r.Range(0, 180))); for (int s = 0; s < 2; s++) { b.Push(Mat.RY(s * 90)); b.Double(new Vector3(-0.6f, 0, 0), new Vector3(-0.6f, 1.1f, 0), new Vector3(0.6f, 1.1f, 0), new Vector3(0.6f, 0, 0), i % 4 == 0 ? L.Flower : L.Tuft, true); b.Pop(); } b.Pop(); }
            b.sway = 0; b.solid = true;
            if (ruins)
            {
                b.Cyl(0, 0.2f, 0, 17, 16, 1, 12, L.Brick, L.Cobble);
                for (int i = 0; i < 10; i++) { float a = i * 0.628f; b.Push(Mat.T((float)Math.Cos(a) * 14, 1, (float)Math.Sin(a) * 14)); Column(b, i % 3 == 1 ? r.Range(2, 5) : 9, i); b.Pop(); }
                b.BoxB(0, 1.2f, 0, 4, 1.6f, 4, L.Brick); b.solid = false; b.emis = 2; b.Tint(0xfff0a0); b.Cyl(0, 5, 0, 0, 1.3f, 2, 4, L.Flat); b.Cyl(0, 7, 0, 1.3f, 0, 2.6f, 4, L.Flat); b.emis = 0; b.White(); b.solid = true; b.Lamp(0, 7, 0, 34, 1.3f, 1.1f, 0.5f, true);
            }
            for (int i = 0; i < 2 + R / 14; i++)
            {
                float a = i * 2.4f + 1, q = R * r.Range(0.55f, 0.78f); if (ruins && q < 19) q = 24;
                b.Push(Mat.T((float)Math.Cos(a) * q, 0, (float)Math.Sin(a) * q) * Mat.RY(r.Range(0, 360)) * Mat.S(r.Range(1, 1.5f))); Merge(b, Tree(i % 3 == 0 ? 3 : 0, false)); b.Pop();
            }
            return b;
        }

        /// 樹木 0 橡樹 1 松樹 2 楓樹 3 櫻樹 4 枯樹 5 雪松 6 灌木 7 岩石 8 白樺
        public static SB Tree(int kind, bool far) { return Trees.Make(kind, far ? 2 : 0); }

        public static SB GrassClump(int layer)
        {
            var b = new SB { solid = false }; var r = new Rng(layer);
            for (int i = 0; i < 5; i++)
            {
                float h = layer == L.Tuft ? r.Range(0.29f, 0.49f) : layer == L.Flower ? r.Range(0.235f, 0.36f) : r.Range(1.0f, 1.35f), w = h * 0.95f;
                b.Push(Mat.T(r.Range(-0.9f, 0.9f), 0, r.Range(-0.9f, 0.9f)) * Mat.RY(r.Range(0, 180)));
                int i0 = b.v.Count;
                b.Double(new Vector3(-w / 2, -0.05f, 0), new Vector3(-w / 2, h, 0), new Vector3(w / 2, h, 0), new Vector3(w / 2, -0.05f, 0), layer, true);
                b.Pop();
                for (int k = i0; k < b.v.Count; k++) { b.n[k] = new Vector3(0, 1, 0); var c = b.c[k]; bool tip = b.v[k].y > 0.2f; c.a = (byte)(tip ? 70 : 0); float dk = tip ? 1.12f : .62f; c.r = (byte)Math.Min(255, c.r * dk); c.g = (byte)Math.Min(255, c.g * dk); c.b = (byte)Math.Min(255, c.b * dk); b.c[k] = c; }
            }
            return b;
        }

        public static SB Chest(bool lid)
        { var b = new SB(); Asset(b,lid?"lid":"chest",0,0,0); return b; }
    }
}
