using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 王城的建築
    public static partial class Structures
    {
        static readonly int[] Walls = { 0xfff6e6, 0xf2dcb8, 0xf0cfa8, 0xe6d8cc, 0xdfe2d8, 0xf4e2c2, 0xe8c8b0, 0xd8dce2 }, RoofC = { 0xb5523c, 0x9c4634, 0xa8603a, 0x7a4038, 0x4f6f9a, 0x5a6470, 0x8c4a50, 0xb06a44 }, Shut = { 0x3f6a8a, 0x7a3030, 0x4a6a3a, 0x8a6a30, 0x5a4a6a, 0x2f5a5a };
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        public static void TownSize(int k, out float w, out float d) { var r = new Rng(k * 31 + 7); if (k >= 100) { w = r.Range(5.8f, 7.6f); d = r.Range(5.6f, 6.8f); } else { w = r.Range(6.2f, 9.4f); d = r.Range(8, 10.2f); } }

        /// 排屋：石砌底層、逐層外挑的木構、店面與招牌、老虎窗
        public static SB TownHouse(int k)
        { return RowHouse(k); }
        static void Icon(SB b, int k, float x, float y, float z)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float q = x + s * .06f; void B(float dy, float dz, float h, float d, int c) { b.Tint(c); b.Box(q, y + dy, z + dz, .03f, h, d, L.Flat); }
                switch (k) { case 0: B(0, 0, .22f, .46f, 0xd89a50); B(.08f, -.1f, .05f, .05f, 0xf0c888); B(.08f, .1f, .05f, .05f, 0xf0c888); break; case 1: B(-.02f, .06f, .10f, .34f, 0x8a4a2a); B(.12f, -.06f, .30f, .14f, 0x8a4a2a); break; case 2: B(.05f, 0, .30f, .30f, 0xb03a40); B(-.14f, 0, .12f, .18f, 0xb03a40); B(.05f, 0, .30f, .06f, 0xf0d060); break; case 3: B(-.05f, 0, .24f, .26f, 0x5ab0a0); B(.14f, 0, .16f, .09f, 0xe8e8e0); break; case 4: B(0, .02f, .16f, .36f, 0x7a9ab8); B(0, -.20f, .22f, .08f, 0x7a9ab8); break; case 5: B(0, 0, .42f, .05f, 0xc8ccd4); B(-.14f, 0, .05f, .26f, 0xd8aa48); break; case 6: B(-.10f, 0, .12f, .20f, 0x50545e); B(.06f, .02f, .14f, .42f, 0x50545e); break; case 7: B(0, 0, .32f, .38f, 0xf0e8d0); B(0, 0, .32f, .04f, 0x7a3030); break; default: B(-.02f, 0, .30f, .26f, 0xe0b050); B(.15f, 0, .08f, .30f, 0xfaf6ea); B(-.02f, .18f, .16f, .05f, 0xe0b050); break; }
            }
            b.White();
        }

        public static SB CityWall()
        {
            var b = new SB(); const float H = 14, T = 6; const int N = CityPlan.Sides, roof = 0x46659a; int W = L.Brick; float R = CityPlan.R, seg = 2 * R * (float)Math.Sin(Math.PI / N), ap = R * (float)Math.Cos(Math.PI / N);
            for (int i = 0; i < N; i++)
            {
                float mid = i * 360f / N; b.Push(Mat.RY(90 - mid) * Mat.T(0, 0, ap)); bool gate = i == 0 || i == N * 3 / 4;
                if (gate) { b.Push(Mat.S(1.18f, 1.12f, 1.15f)); GateHouse(b, H, T, W, roof, 0xb03a40); b.Pop(); float l = seg / 2 - 15; b.Push(Mat.T(15 + l / 2, 0, 0)); Wall(b, l, H, T, W); b.Pop(); b.Push(Mat.T(-15 - l / 2, 0, 0)); Wall(b, l, H, T, W); b.Pop(); }
                else { Wall(b, seg, H, T, W); for (int k = -1; k <= 1; k++) { b.BoxB(k * seg * .25f, -5, T / 2 + .7f, 3.2f, H + 3.5f, 1.6f, W); } if (i % 2 == 1) Banner(b, 0, H - 1, T / 2 + 1.6f, 3, 7.5f, 0xb03a40, 0xf0d060); }
                if (i % 4 == 0) { float sx = gate ? 38 : 10; for (int s = 0; s < 36; s++) b.BoxB(sx - s * .75f, -1, -T / 2 - 1.4f, .75f, 1 + H * (s + 1) / 36f, 2.8f, W, L.Cobble); }
                if(!gate)for(int s=-1;s<=1;s+=2) BasinFire(b,s*seg*.25f,H,0,.41f,12);
                b.Pop(); double a = (mid + 180.0 / N) * Math.PI / 180; float tx = R * (float)Math.Cos(a), tz = R * (float)Math.Sin(a); Tower(b, tx, tz, 7.6f, i % 2 == 0 ? 23 : 20, W, roof, true, 10);
            }
            return b;
        }

        /// 凱旋階梯：紅毯、金色騎士像、石柱、火盆與長旗
        public static SB TriumphStairs()
        {
            var b = new SB(); const float rise = CityPlan.HillH / 60; int W = L.Brick; float h = 0, z = CityPlan.Stair0; int[] half = { 19, 16, 13 };
            for (int f = 0; f < 3; f++)
            {
                float hw = half[f], len = 20 * CityPlan.Run, hTop = h + CityPlan.HillH / 3, z1 = z + len, zl = f < 2 ? CityPlan.Land : 2.4f;
                for (int i = 0; i < 20; i++)
                {
                    float zc = z + (i + .5f) * CityPlan.Run, top = h + (i + 1) * rise; b.Tint(i % 2 == 0 ? 0xf4efe2 : 0xe6e0d2); b.BoxB(0, top - 1.1f, zc + .06f, hw * 2, 1.1f, CityPlan.Run + .12f, W, W);
                    b.solid = false; b.Tint(0x9a1c28); b.Box(0, top + .015f, zc, 5.0f, .03f, CityPlan.Run, L.Cloth); b.Box(0, top - rise / 2, zc - CityPlan.Run / 2 - .012f, 5.0f, rise, .03f, L.Cloth); b.Tint(0xe0b84a); for (int s = -1; s <= 1; s += 2) { b.Box(s * 2.36f, top + .03f, zc, .16f, .03f, CityPlan.Run, L.Cloth); b.Box(s * 2.36f, top - rise / 2, zc - CityPlan.Run / 2 - .025f, .16f, rise, .03f, L.Cloth); } b.solid = true;
                }
                // 平台
                b.Tint(0xece6d8); b.BoxB(0, hTop - 2.2f, z1 + zl / 2 + .1f, hw * 2, 2.2f, zl + .3f, W, L.Cobble); b.solid = false; b.Tint(0x9a1c28); b.Box(0, hTop + .02f, z1 + zl / 2, 5.0f, .04f, zl, L.Cloth); b.Tint(0xe0b84a); for (int s = -1; s <= 1; s += 2) b.Box(s * 2.36f, hTop + .035f, z1 + zl / 2, .16f, .04f, zl, L.Cloth); b.solid = true;
                // 兩側厚實的扶牆，隨階梯逐段升高
                b.Tint(0xffffff); for (int s = -1; s <= 1; s += 2)
                {
                    for (int k = 0; k < 5; k++) { float zc = z + (k + .5f) * len / 5, top = h + (k + 1) * rise * 4 + .95f; b.BoxB(s * (hw + .9f), -4, zc, 1.9f, top + 4, len / 5 + .02f, W); b.Tint(0xf4efe2); b.BoxB(s * (hw + .9f), top, zc, 2.2f, .22f, len / 5 + .1f, W); b.Tint(0xffffff); }
                    b.BoxB(s * (hw + .9f), -4, z1 + zl / 2, 1.9f, hTop + 4.95f, zl, W); b.Tint(0xf4efe2); b.BoxB(s * (hw + .9f), hTop + .95f, z1 + zl / 2, 2.2f, .22f, zl, W); b.Tint(0xffffff);
                    // 段首的石座：金色騎士像
                    GalleryKnight(b,s*(hw+1.15f),h-.02f,z-.85f,180+s*18,f==0?1.08f:.94f,2.68f);
                    // 石柱、長旗與火盆
                    if (f < 2) { float zc = z1 + zl / 2, x = s * (hw - 1.3f); b.Tint(0xf4efe2); b.BoxB(x, hTop, zc, 1.7f, .7f, 1.7f, W); b.Cyl(x, hTop + .7f, zc, .62f, .52f, 7.2f, 12, W); b.BoxB(x, hTop + 7.9f, zc, 1.6f, .5f, 1.6f, W); b.Tint(0xffffff); BasinFire(b,x,hTop+8.4f,zc,.48f,22); b.Push(Mat.T(x, 0, zc) * Mat.RY(180)); Banner(b, 0, hTop + 7.4f, .66f, 1.3f, 4.6f, s > 0 ? 0xb03a40 : 0x3f5c90, 0xf0d060); b.Pop(); }
                    for(int k=0;k<2;k++){float zc=z+len*(k==0?.30f:.70f),top=h+(k==0?2:4)*rise*4+1.17f;BasinFire(b,s*(hw+.9f),top,zc,.32f,13);}
                }
                h = hTop; z = z1 + CityPlan.Land;
            }
            b.White(); return b;
        }

        /// 城堡：環形內牆、門樓、庭園與放大的主堡（原點在城中心，y=0 為山丘頂）
        public static SB Castle()
        {
            var b = new SB(); const int N = 12; int W = L.Brick; float R = CityPlan.HillR + 1, H = 13, T = 4.5f, seg = 2 * R * (float)Math.Sin(Math.PI / N), ap = R * (float)Math.Cos(Math.PI / N); b.Push(Mat.T(0, 0, CityPlan.HillZ));
            for (int i = 0; i < N; i++)
            {
                float mid = i * 30; b.Push(Mat.RY(90 - mid) * Mat.T(0, 0, ap)); b.BoxB(0, -16, 0, seg + 1, 16.2f, T + 2.4f, W); // 擋土牆
                if (i == 9) { b.Push(Mat.S(.92f)); EntryTower(b,H,T,0x7a2048); b.Pop(); float l = seg / 2 - 11.5f; for (int s = -1; s <= 1; s += 2) { b.Push(Mat.T(s * (11.5f + l / 2), 0, 0)); Curtain(b,l,H,T); b.Pop(); } } else { Curtain(b,seg,H,T); if (i % 3 == 1) Banner(b, 0, H - 1, T / 2 + .75f, 3, 7, 0x7a2048, 0xf0d060); }
                b.Pop(); double a = (mid + 15) * Math.PI / 180; Bastion(b, R * (float)Math.Cos(a), R * (float)Math.Sin(a), 5.6f, i == 8 || i == 9 ? 24 : 19, true);
            }
            b.Pop(); b.Push(Mat.T(0, 0, CityPlan.HillZ + 18) * Mat.RY(180) * Mat.S(1.3f)); RoyalHall(b); b.Tint(0xffffff); Bastion(b, 0, -20, 6.2f, 60, true); for (int s = -1; s <= 1; s += 2) { Bastion(b, s * 27, -4, 4.2f, 27, true); b.BoxB(s * 27, -2, 9, 7, 15, 16, W, L.Cobble); Crown(b, s * 27, 13, 9, 4.2f, 8, W); for (int k = 0; k < 3; k++) Win(b, s * 30.5f, 8, 4 + k * 5, 1.2f, 3, s > 0 ? 2 : 3); } b.Pop();
            // 庭園
            b.Push(Mat.T(0,0,CityPlan.HillZ-40));Fountain(b,6.15f);
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) { b.Push(Mat.T(s * (15 + k * 13), 0, 1 + k * 5)); Bed(b, 9, 5, k); b.Pop(); } b.Pop();
            for (int s = -1; s <= 1; s += 2) { b.Push(Mat.T(s * 42, 0, CityPlan.HillZ - 14) * Mat.RY(s * -90)); GuardHall(b); b.Pop(); for(int k=0;k<3;k++)GalleryKnight(b,s*9.6f,0,CityPlan.HillZ-55+k*13,-s*102,.84f,1.48f); }
            return b;
        }
        static void Barrack(SB b) => GuardHall(b);
        static void Bed(SB b, float w, float d, int k) { b.Tint(0x9a8a70); for (int s = -1; s <= 1; s += 2) { b.BoxB(0, -.1f, s * d / 2, w, .5f, .3f, L.Brick); b.BoxB(s * w / 2, -.1f, 0, .3f, .5f, d, L.Brick); } b.solid = false; b.Tint(0x6a4a30); b.BoxB(0, -.1f, 0, w - .2f, .36f, d - .2f, L.Dirt); b.White(); for (int i = 0; i < 9; i++) { float x = -w / 2 + .6f + (w - 1.2f) * i / 8; b.Double(V(x - .5f, .24f, -d * .4f), V(x - .5f, .95f, -d * .4f), V(x + .3f, .95f, d * .4f), V(x + .3f, .24f, d * .4f), i % 3 == k ? L.Tuft : L.Flower, true); } b.Tint(0x4a7a3c); b.Blob(-w * .36f, .7f, 0, .8f, .7f, .8f, 1, .1f, 3, L.Leaf); b.Blob(w * .36f, .7f, 0, .8f, .7f, .8f, 1, .1f, 4, L.Leaf); b.White(); b.solid = true; }

        public static SB GrandSquare()
        {
            var b=new SB();Fountain(b,8.55f);
            // 兩圈市集
            int n = 0; for (int i = 0; i < 20; i++) { float a = i * 18 + 9, rr = 29; float m = a % 90; if (m < 22 || m > 68) continue; double q = a * Math.PI / 180; b.Push(Mat.T((float)Math.Cos(q) * rr, 0, (float)Math.Sin(q) * rr) * Mat.RY(-90 - a)); Stall(b, n++); b.solid = false; b.Pop(); }
            for (int i = 0; i < 4; i++) { double q = (i * 90 + 45) * Math.PI / 180; float x = (float)Math.Cos(q) * 20, z = (float)Math.Sin(q) * 20; b.Push(Mat.T(x, 0, z) * Mat.RY(-90 - (i * 90 + 45))); Stall(b, n++); b.Pop(); b.Push(Mat.T(x * 1.72f, 0, z * 1.72f)); Lamp3(b); b.Pop(); }
            b.solid = true; for (int i = 0; i < 8; i++) { double q = (i * 45 + 22.5) * Math.PI / 180; b.Push(Mat.T((float)Math.Cos(q) * 11.5f, 0, (float)Math.Sin(q) * 11.5f) * Mat.RY(-90 - (i * 45 + 22.5f) + 180)); Bench(b); b.Pop(); } return b;
        }
        static void Bench(SB b)
        {
            (b.outdoorBenches ??= new System.Collections.Generic.List<Mat>()).Add(b.m);
            Chair(b,0,0,0,0,1,false);
        }
        static void Lamp3(SB b) { IronLamp(b,1.19f); }
        public static SB StreetLamp() { var b = new SB(); IronLamp(b,1); return b; }
        public static SB FlagPole() { return Pennant(false); }
        public static SB Bunting() { var b = new SB { solid = false };
            // 兩端木柱支撐（石基+斜撐），旗串不再浮空
            for (int e = -1; e <= 1; e += 2) { float px = e * 13f; b.Tint(0x8a8578); b.Cyl(px, -0.6f, 0, 0.85f, 0.7f, 0.9f, 8, L.Cobble, L.Cobble); b.Tint(0x5a4230); b.Cyl(px, 0, 0, 0.17f, 0.13f, 8.8f, 7, L.Plank, L.Plank); b.Limb(V(px, 6.4f, 0), V(px - e * 1.5f, 8.55f, 0), .07f, .07f, .07f, .07f, L.Plank); b.Tint(0x3d3a36); b.Cyl(px, 8.55f, 0, 0.2f, 0.2f, 0.22f, 7, L.Metal, L.Metal); }
            b.White(); var c = new[] { 0xb03a40, 0xf0d060, 0x3f5c90, 0xf4ecdc, 0x4a8a5a }; Vector3 P(float t) { return V(-13 + 26 * t, 8.6f - 2.0f * 4 * t * (1 - t), 0); } for (int i = 0; i < 24; i++) { var p = P(i / 24f); var q = P((i + 1) / 24f); b.Tint(0x4a4038); b.Limb(p, q, .04f, .04f, .04f, .04f, L.Cloth); b.Tint(c[i % 5]); b.sway = 24; var m = (p + q) * .5f; b.Double(p, m - V(0, .75f, 0), m - V(0, .75f, 0), q, L.Cloth); b.sway = 0; } b.White(); return b; }
        public static SB StreetTree(int k) { var b = Tree(k, false); b.solid = true; b.Cyl(0, -.3f, 0, 1.15f, 1.15f, .55f, 8, L.Brick, L.Dirt); return b; }
        public static SB Garden() { var b = new SB(); Bed(b, 4.6f, 2.0f, 1); b.Push(Mat.T(0, 0, 2.4f)); Bed(b, 4.6f, 1.4f, 0); b.Pop(); return b; }
        public static SB Shed() { return ToolShed(); }
        public static SB Crates() { return Supplies(); }

        /// 大教堂：正面朝 +Z
        public static SB Cathedral()
        { return Chapel(); }

        public static SB Forge()
        { return Smithy(); }
        public static SB Tavern()
        { return InnHall(false); }
        public static SB Stable()
        { return OpenStable(); }
        public static SB TrainingYard()
        {
            var b = new SB(); b.Tint(0xb0906c); for (int s = 0; s < 4; s++) for (int i = 0; i < 10; i++) { if (s == 2 && (i == 4 || i == 5)) continue; b.Push(Mat.RY(s * 90) * Mat.T(-18 + i * 4, 0, 20)); b.BoxB(-2, -.5f, 0, .22f, 1.8f, .22f, L.Plank); b.Box(0, 1.0f, 0, 4, .16f, .1f, L.Plank); b.Box(0, .5f, 0, 4, .16f, .1f, L.Plank); b.Pop(); } b.White();
            b.Push(Mat.T(0, 0, 25.5f) * Mat.RY(180)); Barrack(b); b.Pop(); for (int i = 0; i < 4; i++) { b.Push(Mat.T(-12 + i * 5, 0, 4)); Merge(b, Dummy2()); b.Pop(); }
            for (int i = 0; i < 3; i++) { b.Push(Mat.T(16.5f, 0, -12 + i * 6) * Mat.RY(-90)); b.Tint(0x8a6a48); for (int s = -1; s <= 1; s += 2) b.Limb(V(s * .7f, 0, -.5f), V(s * .3f, 2.2f, 0), .12f, .12f, .12f, .12f, L.Plank); b.Push(Mat.T(0, 1.4f, .12f) * Mat.RX(90)); for (int k = 0; k < 4; k++) { b.Tint(k % 2 == 0 ? 0xf4ecdc : 0xb03a40); b.Cyl(0, -.05f + k * .015f, 0, .8f - k * .2f, .8f - k * .2f, .1f, 14, L.Thatch, L.Cloth); } b.Pop(); b.Pop(); }
            b.Tint(0x7a5638); b.BoxB(-16, .8f, -6, .15f, .15f, 5, L.Plank); b.BoxB(-16, 0, -8.4f, .15f, 1, .15f, L.Plank); b.BoxB(-16, 0, -3.6f, .15f, 1, .15f, L.Plank); b.solid = false; for (int i = 0; i < 7; i++) { b.Tint(0x7a5232); b.Limb(V(-15.6f, 0, -8 + i * .7f), V(-16.1f, 2.2f, -8 + i * .7f), .06f, .06f, .05f, .05f, L.Plank); b.Tint(0xc0c4ce); b.Taper(V(-16.1f, 2.2f, -8 + i * .7f), V(-16.2f, 2.6f, -8 + i * .7f), .10f, .03f, .01f, .01f, L.Metal); } b.solid = true; b.White(); return b;
        }
        static SB Dummy2() { var b = new SB(); b.Tint(0x7a5638); b.BoxB(0, -.3f, 0, .18f, 2.2f, .18f, L.Plank); b.Box(0, 1.45f, 0, 1.5f, .14f, .14f, L.Plank); b.Tint(0xd8b878); b.Cyl(0, .8f, 0, .30f, .34f, .85f, 8, L.Thatch, L.Thatch); b.Blob(0, 1.95f, 0, .22f, .25f, .22f, 1, .1f, 2, L.Thatch); b.White(); return b; }
        public static SB Park()
        {
            var b = new SB(); b.solid = false; b.Tint(0x3f8aa0); b.Cyl(0, -.55f, 0, 8, 8, .62f, 18, L.Flat, L.Flat); b.White(); b.solid = true; for (int i = 0; i < 26; i++) { double a = i * .2417; b.Tint(0xc8c0b0); b.Blob((float)Math.Cos(a) * 8.2f, .05f, (float)Math.Sin(a) * 8.2f, 1.0f, .45f, .8f, 1, .2f, i, L.Rock, true); } b.White();
            int[] k = { 3, 0, 8, 3, 0, 3, 8, 0 }; for (int i = 0; i < 8; i++) { double a = i * .785 + .3; b.Push(Mat.T((float)Math.Cos(a) * (15 + i % 2 * 4), 0, (float)Math.Sin(a) * (15 + i % 2 * 4)) * Mat.RY(i * 50) * Mat.S(1.1f)); Merge(b, Tree(k[i], false)); b.Pop(); } for (int i = 0; i < 5; i++) { double a = i * 1.257 + .9; b.Push(Mat.T((float)Math.Cos(a) * 11.5f, 0, (float)Math.Sin(a) * 11.5f) * Mat.RY(90 - (float)(a * 180 / Math.PI))); Bench(b); b.Pop(); }
            for (int i = 0; i < 3; i++) { double a = i * 2.09 + .2; b.Push(Mat.T((float)Math.Cos(a) * 12.5f, 0, (float)Math.Sin(a) * 12.5f)); LampPost(b); b.Pop(); } return b;
        }
        public static SB GuildHall() { return InnHall(true); }
        public static SB Fountain2(){var b=new SB();Fountain(b,4.6f);return b;}
    }
}
