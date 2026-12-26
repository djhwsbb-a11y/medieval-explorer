using UnityEngine;

namespace Medieval
{
    /// Poly Haven modular_fort_01，各段牆和塔都是套件原模組。城垛、步道和台階分開設置碰撞。
    public static partial class Structures
    {
        static void Curtain(SB b, float len, float h, float th)
        {
            if (len < .1f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 23));
            float part = len / n;
            var q = Mod.Get("wld_fort_wall");
            float tall = (h + 2.5f) / .83f;
            for (int i = 0; i < n; i++)
                Asset(b, "fort_wall", Mat.T(-len / 2 + (i + .5f) * part, -2.5f, 0) *
                    Mat.RY(-90) * Mat.S(th / q.Size.x, tall, (part + .04f) / q.Size.z));
            b.Block(0, -2.5f, 0, len, h + 2.5f - .12f, th * .83f);
            // 補到登城梯的邊緣，保留牆腳原本的通行空間。
            b.Block(0, h - .12f, 0, len, .12f, th);
            b.Block(0, h, th * .29f, len, 1.07f, .43f);
        }

        static void Bastion(SB b, float x, float z, float r, float h, bool roof)
        {
            var q = Mod.Get("wld_fort_tower");
            float w = r * 2.2f / q.Size.x;
            b.Push(Mat.T(x, 0, z));
            Asset(b, "fort_tower", Mat.T(0, -2.36f, 0) * Mat.S(w, h + 2.36f, w));
            b.proxy ??= new MB();
            b.proxy.Push(b.m);
            b.proxy.Cyl(0, -2.36f, 0, r * 1.07f, r * .84f, h + 2.36f, 16, L.Brick, roof ? -1 : L.Brick);
            b.proxy.Pop();
            if (roof)
            {
                b.Tint(0x8f99ac);
                Asset(b, "Roof_Tower_RoundTiles", Mat.T(0, h * .90f, 0) * Mat.S(r * .44f, r * .43f, r * .44f));
                b.White();
            }
            b.Pop();
        }

        static void EntryTower(SB b, float h, float th, int banner)
        {
            const float width = 18.34f;
            var q = Mod.Get("wld_fort_gate");
            Asset(b, "fort_gate", Mat.T(0, -.4f, 0) * Mat.RY(-90) *
                Mat.S((th + 2.3f) / q.Size.x, h + 5.8f, width / q.Size.z));
            b.Block(0,11.85f,0,width,h-8.3f,th+1.8f);
            IronGrille(b,.20f,8.56f,11.65f,th+2.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                Bastion(b, s * 9.41f, 0, 5, h + 7, true);
                b.Block(s * 6.65f, -.7f, 0, 4.8f, 12.6f, th + 1.3f);
                Banner(b, s * 6.6f, h - .7f, th / 2 + 1.56f, 1.65f, 4.25f, banner, 0xf0d060);
                WallTorch(b,s*4.86f,4.22f,th/2+1.16f,2.22f,15);
            }
        }

        static void FortStair(SB b, float x, float y, float z, float height, float len, float w, float yaw = 0)
        {
            var q = Mod.Get("wld_fort_stairs");
            b.Push(Mat.T(x, y, z) * Mat.RY(yaw));
            float sy = height / .937f;
            Asset(b, "fort_stairs", Mat.S(w / q.Size.x, sy, len / q.Size.z));
            int n = Mathf.CeilToInt(height / .22f);
            float step = len * .732f / n;
            for (int i = 0; i < n; i++)
                b.Block(0, -.16f, -len * .5f + (i + .5f) * step, w, .16f + (i + 1) * height / n, step + .005f);
            b.Block(0, -.16f, len * .366f, w, height + .16f, len * .27f);
            b.Pop();
        }

        static void WalkRail(SB b, float x, float y, float z, float width, float yaw)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(width / 2));
            b.Push(Mat.T(x, y, z) * Mat.RY(yaw));
            for (int i = 0; i < count; i++)
                Asset(b, "Prop_WoodenFence_Single",
                    Mat.T(-width / 2 + (i + .5f) * width / count, 0, 0) * Mat.S(width / (count * 2), 1.25f, 1));
            b.Block(0, 0, 0, width, 1.02f, .14f);
            b.Pop();
        }

        static void RoyalHall(SB b)
        {
            const float w = 38, d = 26, h = 15, floor = 3.06f;
            b.Tint(0xbdb3a0);
            b.BoxB(0, -3, 0, 55, 6, 46, L.DarkBrick, L.Cobble);
            b.White();
            // 城堡門前保留原本的正面階梯與左右衛兵站位。
            for (int i = 0; i < 3; i++)
            {
                b.Push(Mat.T(0, i, 28 - 2 * i) * Mat.S(7.8f, 1, 1));
                Asset(b, "Stairs_Exterior_Straight", 0, 0, 0);
                for (int j = 0; j < 5; j++) b.Block(0, -i - .22f, .8f - j * .4f, 2, i + .42f + j * .2f, .405f);
                b.Pop();
            }

            TileFloor(b, 0, floor, 0, w, d, false);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push(Mat.T(s * (w / 4 + 1.72f), 3, d / 2));
                WallRun(b, w / 2 - 3.44f, 8.9f, s + 5, false, true, false);
                b.Pop();
                b.Push(Mat.T(s * w / 2, 3, 0) * Mat.RY(s * 90));
                WallRun(b, d, 6.83f, s + 3, false, true, false);
                b.Pop();
            }
            b.Push(Mat.T(0, 3, -d / 2) * Mat.RY(180));
            WallRun(b, w, 6.83f, 4, false, true, false, gallery:true);
            b.Pop();
            b.Block(0,11.9f,d/2,7,.18f,.44f);
            for(int side=-1;side<=1;side+=2)
            {
                b.Push(Mat.T(side*w/2,9.83f,0)*Mat.RY(side*90));
                WallRun(b,d,h-6.83f,6,false,true,false,gallery:true); b.Pop();
                b.Push(Mat.T(0,side<0?9.83f:11.9f,side*d/2)*Mat.RY(side<0?180:0));
                WallRun(b,w,side<0?h-6.83f:h-8.9f,4,false,true,false,gallery:side<0); b.Pop();
            }
            OpenGate(b, 0, floor, d / 2 + .06f, 7.06f, 8.93f);
            TileFloor(b, 0, 3 + h, 0, w, d, true);
            RoofKit(b, w, d, 3 + h, 14.2f, 1);

            // 兩側石梯連通可走的上層畫廊。東廊下是舊存檔的寶箱位置。
            for (int s = -1; s <= 1; s += 2)
            {
                const float up = 4.58f;
                const float stairZ = 3.64f, stairLength = 10.28f;
                const float landingStart = -12.635f, landingEnd = stairZ - stairLength / 2;
                FortStair(b, s * 15.25f, floor, stairZ, up, stairLength, 3.4f, 180);
                TileFloor(b, s * 15, floor + up, (landingStart + landingEnd) / 2, 7.47f, landingEnd - landingStart, true);
                TileFloor(b, s * 12.26f, floor + up, 2.95f, 1.95f, 9.13f, true);
                TileFloor(b, s * 13.07f, floor + up, -.15f, 2.16f, 3.12f, true);
                WalkRail(b, s * 11.31f, floor + up, -2.3f, 19.6f, 90);
                WalkRail(b, s * 12.27f, floor + up, 7.49f, 1.99f, 0);
                PlaceProp(b, "wooden_bookshelf_worn", s * 17.65f, floor + up, -6.76f, -s * 90, 2.42f);
                Chair(b, s * 13.1f, floor + up, -4.82f, -s * 61, 2);
                PlaceProp(b, "GothicCabinet_01", s * 14.57f, floor + up, -10.74f, 0, 2.22f);
                Pendant(b, s * 14, 18, -6, 3.44f);
                for (int i = 0; i < 4; i++)
                {
                    float z = -9.27f + i * 5.91f;
                    b.Tint(0x93928c);
                    b.Cyl(s * 10.64f, 3, z, .63f, .54f, 15, 12, L.Brick);
                    b.White();
                    if (i % 2 == 0) WallTorch(b,s*9.88f,5.15f,z,1.48f,15,-s*90);
                    if (i > 0) Chair(b, s * 7.78f, floor, z, -s * 90, 1);
                }
                Banner(b, s * 8.8f, 15.32f, d / 2 + .34f, 2.72f, 8, 0x7a2048, 0xf0d060);
                RoyalStandard(b, s*4.56f,14.78f,-12.43f);
                WallTorch(b,s*4.55f,5.38f,d/2+.06f,1.8f,18);
                PlaceProp(b, "gothic_statue", s * 7.81f, floor, -9.64f, -s * 12, 3.38f);
                Bastion(b, s * 22.46f, 14.64f, 4.55f, 31.9f, true);
                Bastion(b, s * 22.46f, -14.42f, 4.94f, 37.22f, true);
                Bastion(b, s * 11.72f, -18.52f, 3.93f, 42, false);
            }
            Bastion(b, 0, -21.54f, 7.14f, 52, true);
            Dais(b,floor);
            RoyalGallery(b);
            for (int i = 0; i < 3; i++) Pendant(b, 0, 18, -7 + i * 7, 4.13f);
            PlaceProp(b, "open-gold-treasure-chest", -15, floor, -8.25f, 31, 1.15f);
        }
    }
}
