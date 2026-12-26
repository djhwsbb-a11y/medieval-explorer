using System;
using UnityEngine;

namespace Medieval
{
    /// 城外的地標與路邊小景
    public static partial class Structures
    {
        static void Bulb(SB b,float x,float y,float z,float s) => HangingLight(b,x,y,z,s*2);
        /// 斷劍原的巨劍：插在地上的半截，連同劍柄高 27 公尺
        public static SB GiantSword()
        {
            var b = new SB(); b.ts = .3f; b.Tint(0xb8bcc0); b.Push(Mat.T(0, -5, 0) * Mat.RZ(11) * Mat.RX(-5)); b.Taper(V(0, 0, 0), V(0, 23, 0), 2.6f, .7f, 3.3f, .8f, L.Metal); b.Tint(0x8a8e94); b.Taper(V(0, 0, 0), V(0, 21, 0), .8f, .86f, 1.0f, .96f, L.Metal); b.Tint(0x9a7c40); b.Taper(V(-5.4f, 23.8f, 0), V(0, 23.4f, 0), 1.1f, 1.1f, 1.7f, 1.6f, L.Metal); b.Taper(V(5.4f, 23.8f, 0), V(0, 23.4f, 0), 1.1f, 1.1f, 1.7f, 1.6f, L.Metal); b.Tint(0x4a3428); b.Cyl(0, 24, 0, .72f, .62f, 6.4f, 8, L.Leather); b.Tint(0x9a7c40); for (int i = 0; i < 4; i++) b.Cyl(0, 24.8f + i * 1.6f, 0, .8f, .8f, .24f, 8, L.Metal, L.Metal); b.Blob(0, 31.2f, 0, 1.25f, 1.1f, 1.0f, 2, 0, 3, L.Metal); b.Pop();
            b.ts = .5f; var r = new Rng(9); for (int i = 0; i < 16; i++) { double a = i * .393; float q = r.Range(3, 6.5f); b.Tint(0xb0a898); b.Blob((float)Math.Cos(a) * q, 0, (float)Math.Sin(a) * q, r.Range(.8f, 2), r.Range(.6f, 1.6f), r.Range(.8f, 1.8f), 1, .25f, i, L.Rock, true); } b.solid = false; b.sway = 10; for (int i = 0; i < 14; i++) { b.Tint(i % 2 == 0 ? 0x5e9a48 : 0x74ac50); float y = r.Range(1, 15); b.Blob(r.Range(-1.6f, 1.6f) - y * .19f, y, r.Range(-.6f, .6f), r.Range(.5f, 1.2f), r.Range(.4f, .9f), r.Range(.4f, .8f), 1, .2f, i, L.Leaf); } b.sway = 0; b.White(); b.solid = true; b.Lamp(0, 6, 6, 26, .35f, .7f, 1.0f); return b;
        }
        /// 掉在遠處的另外半截劍身
        public static SB SwordTip() { var b = new SB(); b.ts = .3f; b.Tint(0xa8acb0); b.Push(Mat.T(0, .5f, 0) * Mat.RX(86) * Mat.RY(18)); b.Taper(V(0, 0, 0), V(0, 13, 0), 3.2f, .8f, 2.2f, .6f, L.Metal); b.Taper(V(0, 13, 0), V(0, 17, 0), 2.2f, .6f, .1f, .1f, L.Metal); b.Pop(); b.White(); return b; }
        public static SB Debris(int k)
        {
            var b = new SB(); var r = new Rng(k * 13 + 1);
            if (k == 0) { for (int i = 0; i < 5; i++) { float x = r.Range(-3, 3), z = r.Range(-3, 3); b.Push(Mat.T(x, -.15f, z) * Mat.RX(r.Range(-22, 22)) * Mat.RZ(r.Range(-22, 22)) * Mat.RY(r.Range(0, 180))); b.solid = false; b.Tint(0x9a8a80); b.Taper(V(0, 0, 0), V(0, .85f, 0), .07f, .02f, .09f, .03f, L.Metal); b.Tint(0x7a6238); b.Box(0, .87f, 0, .34f, .06f, .07f, L.Metal); b.Tint(0x4a3428); b.Box(0, .99f, 0, .05f, .2f, .05f, L.Leather); b.Pop(); } for (int i = 0; i < 3; i++) { b.Push(Mat.T(r.Range(-3, 3), .05f, r.Range(-3, 3)) * Mat.RX(90 + r.Range(-14, 14))); b.Tint(i == 0 ? 0x7a3030 : 0x3a4a6a); b.Cyl(0, -.04f, 0, .5f, .46f, .08f, 10, L.Plank, L.Plank); b.Tint(0x8a8a90); b.Cyl(0, .03f, 0, .14f, .08f, .08f, 8, L.Metal, L.Metal); b.Pop(); } }
            else if (k == 1) { b.Tint(0x6a5038); for (int s = -1; s <= 1; s += 2) { b.Push(Mat.RZ(s * 4) * Mat.RX(7)); b.BoxB(s * 1.2f, -.3f, 0, .35f, 1.1f, 4.4f, L.Plank); b.BoxB(s * 1.2f, .6f, .4f, .3f, 2.2f, .3f, L.Plank); b.Pop(); } b.Box(0, 2.5f, .7f, 2.9f, .3f, .3f, L.Plank); b.Limb(V(0, .4f, -1.6f), V(.6f, 3.6f, 2.6f), .3f, .3f, .22f, .22f, L.Plank); b.Push(Mat.T(2.1f, .5f, 1.4f) * Mat.RZ(76)); b.Cyl(0, 0, 0, .8f, .8f, .2f, 10, L.Plank, L.Plank); b.Pop(); }
            else if (k == 2) { b.Tint(0x6a5038); b.Push(Mat.RZ(9)); b.BoxB(0, -.4f, 0, .14f, 5.2f, .14f, L.Plank); b.Box(.7f, 4.5f, 0, 1.5f, .1f, .1f, L.Plank); b.solid = false; b.sway = 40; b.Tint(0x3f5c90); b.Double(V(.1f, 2.0f, 0), V(.1f, 4.45f, 0), V(.7f, 4.45f, 0), V(.62f, 2.7f, 0), L.Cloth); b.Tint(0x34507e); b.Double(V(.7f, 3.0f, 0), V(.7f, 4.45f, 0), V(1.4f, 4.45f, 0), V(1.3f, 2.4f, 0), L.Cloth); b.sway = 0; b.Pop(); }
            else { b.Tint(0xffffff); b.Blob(0, -.2f, 0, 2.6f, 1.1f, 1.7f, 2, .08f, k, L.Grass, true); b.solid = false; b.Tint(0x8a8a90); b.Blob(1.6f, .95f, 0, .2f, .22f, .22f, 1, 0, 2, L.Metal); b.Tint(0x6a5038); b.BoxB(-1.7f, .3f, 0, .12f, 1.5f, .12f, L.Plank); b.Box(-1.7f, 1.45f, 0, .1f, .1f, .8f, L.Plank); }
            b.White(); return b;
        }
        public static SB Grave(int k)
        {
            var b = new SB(); var r = new Rng(k * 7 + 3); b.Tint(0xffffff); b.solid = false; b.Blob(0, -.15f, 1.0f, .7f, .32f, 1.2f, 1, .05f, k, L.Dirt); b.solid = true; b.Push(Mat.RZ(r.Range(-7, 7)) * Mat.RX(r.Range(-8, 5))); b.Tint(0xc8ccc8); int W = L.Brick;
            if (k == 0) { b.BoxB(0, -.4f, 0, .8f, 1.3f, .2f, W); b.Push(Mat.T(0, .9f, -.1f) * Mat.RX(90)); b.Cyl(0, 0, 0, .4f, .4f, .2f, 12, W, W); b.Pop(); } else if (k == 1) { b.BoxB(0, -.4f, 0, .22f, 2.0f, .2f, W); b.Box(0, 1.15f, 0, .9f, .2f, .2f, W); } else if (k == 2) { b.BoxB(0, -.4f, 0, .9f, .7f, .5f, W); b.Taper(V(0, .3f, 0), V(0, 1.7f, 0), .4f, .4f, .24f, .24f, W); } else { b.BoxB(.1f, -.4f, 0, .76f, .9f, .2f, W); b.Push(Mat.T(-.5f, .06f, .5f) * Mat.RY(30) * Mat.RX(82)); b.Box(0, 0, 0, .7f, .5f, .18f, W); b.Pop(); }
            b.Pop(); b.White(); return b;
        }
        public static SB Mausoleum() { var b = new SB(); int W = L.DarkBrick; b.BoxB(0, -2, 0, 11, 2.6f, 13, W, L.Cobble); for (int s = 0; s < 3; s++) b.BoxB(0, -1, 6.9f + s * .7f, 6, 1.45f - s * .2f, .8f, W, L.Cobble); b.BoxB(-3.9f, .6f, -1, .8f, 5, 8.6f, W); b.BoxB(3.9f, .6f, -1, .8f, 5, 8.6f, W); b.BoxB(0, .6f, -5.0f, 7.4f, 5, .8f, W); b.BoxB(-2.7f, .6f, 3, 2.2f, 5, .8f, W); b.BoxB(2.7f, .6f, 3, 2.2f, 5, .8f, W); b.BoxB(0, 4.2f, 3, 3.4f, 1.4f, .8f, W); OpenGate(b,0,.61f,3.37f,3.23f,3.62f,true); for(int s=-1;s<=1;s+=2){
                    b.Put(Mod.Get("wld_pilaster"),Mat.T(s*3.6f,.6f,5.4f)*Mat.S(.54f,.93f,.54f));
                    for(int j=0;j<4;j++)Asset(b,"pilaster",Mat.T(s*4.23f,.55f,3.03f-j*2.61f)*Mat.S(.39f,.93f,.39f));
                    Asset(b,"spire",s*4.29f,5.66f,5.26f,0,.64f);
                }
                Asset(b,"vault",Mat.T(0,3.31f,5.42f)*Mat.S(1.66f,.92f,1.36f));
                 b.Push(Mat.T(0, 5.6f, .3f) * Mat.RY(90)); b.Gable(0, 0, 0, 12.6f, 9.6f, 2.6f, .3f, L.Tile, W, C(0x4a5058), C(0xffffff)); b.Pop(); b.BoxB(0, .6f, -2, 2.0f, 1.0f, 3.4f, L.Brick, L.Brick); for(int side=-1;side<=1;side+=2)HangingLight(b,side*2.6f,2.06f,-4.3f,.67f); b.Lamp(0, 2.6f, -2.5f, 11, .35f, .75f, 1.3f, true); b.Push(Mat.T(0, 8.05f, 5.52f) * Mat.S(.5f)); Knight(b, 0x8a9098); b.Pop(); return b; }
        public static SB DeadTree() { var b = new SB(); b.Tint(0x8a7c70); b.Limb(V(0, -.6f, 0), V(.3f, 2.8f, .1f), .6f, .6f, .38f, .38f, L.Bark); b.Limb(V(.3f, 2.8f, .1f), V(-.3f, 5.2f, .4f), .38f, .38f, .2f, .2f, L.Bark); b.solid = false; var r = new Rng(6); for (int i = 0; i < 9; i++) { double a = i * 2.4; float y = 2.2f + i * .34f; var p = V(.1f - i * .04f, y, .1f + i * .03f); var q = p + V((float)Math.Cos(a) * r.Range(1, 2.2f), r.Range(.5f, 1.4f), (float)Math.Sin(a) * r.Range(1, 2.2f)); b.Limb(p, q, .18f, .18f, .08f, .08f, L.Bark); b.Limb(q, q + V((float)Math.Cos(a + .8) * .8f, .7f, (float)Math.Sin(a + .8) * .8f), .08f, .08f, .03f, .03f, L.Bark); } b.White(); return b; }
        public static SB Observatory()
        {
            var b = new SB(); int W = L.Brick; b.Cyl(0, -4, 0, 13, 12, 4.8f, 16, W, L.Cobble); b.Tint(0xffffff); RoundRoom(b,.8f,6.4f,12,W,3);b.Cyl(0,4.43f,0,6.31f,5.4f,21.37f,12,W);
            for(int i=0;i<4;i++)b.BoxB(0,-1,14.61f-i*.75f,3,1+(i+1)*.2f,.79f,W,L.Cobble); b.Cyl(0, 25.8f, 0, 6.8f, 6.8f, 1.2f, 12, W, L.Plank); for (int i = 0; i < 12; i++) { if(i==10||i==11)continue; double a = i * .5236; b.BoxB((float)Math.Cos(a) * 6.4f, 27, (float)Math.Sin(a) * 6.4f, .4f, 1.1f, .4f, L.Brick); }
            for (int i = 0; i < 74; i++) { double a = (i-4) * (Math.PI / 12); float y = .8f + i * .358f; b.Push(Mat.RY((float)(-a * 57.2958)) * Mat.T(7.2f, y, 0)); b.Box(0, 0, 0, 2.6f, .4f, 2.1f, W, L.Cobble); b.Pop(); }
            b.White();
            b.Put("wld_astronomer",0,27,0);
            b.Put("wld_dome",0,27,0);
            Asset(b,"cornice",Mat.T(0,25.32f,0)*Mat.S(6.03f,2.1f,6.03f));
            for(int k=0;k<3;k++) Asset(b,"cornice",Mat.T(0,5.1f+7.51f*k,0)*Mat.S(5.98f-k*.29f,1.38f,5.98f-k*.29f));
            for(int i=0;i<74;i+=3){
                float a=(i-4)*Mathf.PI/12;
                Asset(b,"spire",Mathf.Cos(a)*8.14f,1+i*.358f,Mathf.Sin(a)*8.14f,0,.45f);
            }
            b.White(); for (int i = 0; i < 6; i++) { double a = i * 1.047 + .5; float y = 5 + i * 3.4f, q = 6.35f - y * .037f; b.solid = false; b.emis = 1; var d = V((float)Math.Cos(a), 0, (float)Math.Sin(a)); var s = V(-d.z, 0, d.x) * .5f; var c = d * q + V(0, y, 0); b.Face(c - s, c - s + V(0, 1.9f, 0), c + s + V(0, 1.9f, 0), c + s, d, L.Window, true); b.emis = 0; b.solid = true; }
            b.solid = false; b.emis = 1; b.Tint(0x80d0ff); for (int i = 0; i < 12; i++) { double a = i * .5236; b.Push(Mat.RY((float)(a * 57.2958)) * Mat.T(0, .84f, 10.5f)); b.Double(V(-.6f, 0, -.6f), V(-.6f, 0, .6f), V(.6f, 0, .6f), V(.6f, 0, -.6f), L.Rune, true); b.Pop(); } b.emis = 0; b.White(); b.solid = true; b.Lamp(0, 29, 0, 20, .5f, .8f, 1.3f); b.Lamp(0, 2.4f, 9, 14, 1.2f, .8f, .45f); b.Lamp(-9, 1.6f, -5, 13, .3f, .7f, 1.1f); return b;
        }
        /// 刻著故事的石碑
        public static SB Stele(bool big)
        {
            var b = new SB(); float h = big ? 3.2f : 1.9f, w = big ? 1.5f : 1.05f; b.BoxB(0, -.6f, 0, w + .9f, .95f, 1.3f, L.Brick, L.Cobble); b.Tint(0xb8bcb8); b.Taper(V(0, .3f, 0), V(0, h, 0), w, .42f, w * .86f, .32f, L.Rock); b.Push(Mat.T(0, h, -.16f) * Mat.RX(90)); b.Cyl(0, 0, 0, w * .43f, w * .43f, .32f, 12, L.Rock, L.Rock); b.Pop(); b.solid = false; b.emis = big ? 2 : 0; b.Tint(big ? 0x90e0ff : 0x4a4a4a); for (int i = 0; i < (big ? 3 : 2); i++) { float y = .75f + i * .62f; b.Double(V(-w * .32f, y, .25f - i * .02f), V(-w * .32f, y + .52f, .235f - i * .02f), V(w * .32f, y + .52f, .235f - i * .02f), V(w * .32f, y, .25f - i * .02f), L.Rune, true); } b.emis = 0; b.White(); b.solid = true; if (big) b.Lamp(0, 1.7f, 1.6f, 9, .3f, .8f, 1.1f, true); return b;
        }
        public static SB Shrine() { var b = new SB(); b.BoxB(0, -.6f, 0, 3.2f, .95f, 3.2f, L.Brick, L.Cobble); b.Tint(0x7a5638); for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) {
                b.White(); b.Put(Mod.Get("wld_pilaster"),Mat.T(sx*1.2f,.34f,sz*1.2f)*Mat.S(.18f,.45f,.18f));
            }
            for(int j=0;j<4;j++)Asset(b,"vault",Mat.RY(90*j)*Mat.T(0,1.73f,1.2f)*Mat.S(.57f,.46f,.45f));
            b.Put("wld_chapelcap",0,2.78f,0); b.White(); b.BoxB(0, .3f, -.3f, .9f, .7f, .9f, L.Brick); b.Push(Mat.T(0, 1, -.3f) * Mat.S(.34f)); Knight(b, 0xc8c4b8); b.Pop(); for(int i=-1;i<=1;i++) HangingLight(b,i*.45f,.56f,.6f,.41f); b.Lamp(0, 1.1f, .9f, 8, 1.2f, .75f, .35f, true); return b; }
        public static SB RuinTower()
        {
            var b=new SB();
            b.Put("wld_watchruin",0,0,0);
            for(int i=0;i<5;i++) {
                var at=Mat.RY(i*72)*Mat.T(0,.1f,4.38f);
                Asset(b,"vault",at*Mat.T(0,2.95f,0)*Mat.S(.63f,.7f,1.15f));
                for(int j=-1;j<=1;j+=2)Asset(b,"pilaster",at*Mat.T(1.36f*j,-.22f,-.13f)*Mat.S(.3f,.61f,.34f));
            }
            var rng=new Rng(4);
            for(int i=0;i<8;i++){float a=rng.Range(2,4.9f),r=rng.Range(5.5f,8.47f);
                b.Put(Mod.Get("wld_monolith"),Mat.T(Mathf.Cos(a)*r,-.04f,Mathf.Sin(a)*r)*Mat.RY(i*61)*Mat.RZ(76)*Mat.S(.23f,.26f,.24f));}
            return b;
        }
        public static SB BrokenCart() { return Cart(); }
        public static SB RestStop() { var b = new SB(); b.Push(Mat.T(-2.6f, 0, 0)); Merge(b, Well()); b.Pop(); b.Push(Mat.T(2.2f, 0, -.6f)); Bench(b); b.Pop(); b.Push(Mat.T(2.6f, 0, 1.2f) * Mat.RY(180)); Bench(b); b.Pop(); b.Push(Mat.T(.6f, 0, -2.6f)); LampPost(b); b.Pop(); return b; }
        public static SB FieldFence() { return Fence(); }
        public static SB Scarecrow() { var b = new SB(); b.solid = false; b.Tint(0x7a5638); b.BoxB(0, -.3f, 0, .1f, 2.2f, .1f, L.Plank); b.Box(0, 1.4f, 0, 1.5f, .09f, .09f, L.Plank); b.Tint(0x8a4a3a); b.Taper(V(0, .75f, 0), V(0, 1.55f, 0), .5f, .3f, .6f, .28f, L.Cloth); b.Tint(0xe0c080); b.Blob(0, 1.82f, 0, .19f, .21f, .19f, 1, .04f, 1, L.Thatch); b.Tint(0x6a5030); b.Cyl(0, 1.95f, 0, .38f, .36f, .05f, 10, L.Thatch, L.Thatch); b.Cyl(0, 2.0f, 0, .19f, .10f, .24f, 8, L.Thatch, L.Thatch); b.White(); return b; }
    }
}
