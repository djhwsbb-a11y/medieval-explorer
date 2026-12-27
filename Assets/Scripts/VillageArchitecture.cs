using UnityEngine;

namespace Medieval
{
    /// Quaternius Medieval Village MegaKit 模組，正面 +Z，保留門洞和樓梯通道。
    public static partial class Structures
    {
        static readonly int[] LimeWash = { 0xcfc8ba, 0xbfb8ac, 0xb0a696, 0xc9bda6, 0xb8b0a2, 0xa9a9a2, 0xbfb09c, 0xcabfa8 };
        static readonly int[] Clay = { 0x7a3b30, 0x5d4a42, 0x6e3a2e, 0x4e423c, 0x83463a, 0x5a5a5e, 0x6b4a3a };

        static void WallRun(SB b, float width, float height, int k, bool door, bool stone, bool far, bool service = false, bool gallery = false)
        {
            int count = Mathf.Max(3, Mathf.RoundToInt(width / 2f));
            if (door && count % 2 == 0) count++;
            float unit = width / count;
            string type = stone ? "Wall_UnevenBrick_" : "Wall_Plaster_";
            float opening = Mathf.Max(2, unit);
            float fill = door ? (width - opening) / (count - 1) : unit;
            float left = -width * .5f;
            for (int i = 0; i < count; i++)
            {
                bool entrance = door && i == count / 2;
                float w = entrance ? opening : fill;
                bool glass = !entrance && !far && !gallery && (door ? i % 2 == 0 : (i + k) % 3 == 1);
                b.Push(Mat.T(left + w * .5f, 0, 0) * Mat.S(w * .5f, height / 3, 1));
                b.Tint(stone ? 0xd1cdc4 : LimeWash[k % LimeWash.Length]);
                var key = entrance ? "Door_Round" : glass ? "Window_Wide_Round" : "Straight";
                if (!far && !stone && !entrance && !glass && (i + k) % 5 == 2) key = "WoodGrid";
                Asset(b, type + key, 0, 0, 0);
                b.White();
                if (glass)
                {
                    Asset(b, "Window_Wide_Round1", 0, 0, 0);
                    if ((k + i) % 2 == 1)
                    {
                        b.Tint(Shut[(k + i) % Shut.Length]);
                        Asset(b, "WindowShutters_Wide_Round_Open", 0, 0, 0);
                        b.White();
                    }
                }
                if (entrance && !far)
                {
                    Asset(b, "DoorFrame_Round_WoodDark", 0, 0, 0);
                    b.Door(Mat.T(0,.012f,-.038f) * Mat.S(1.035f,.988f,1),service ? 4 : 1 << (k & 3));
                    if (service) Asset(b, "Banner_1", Mat.T(.99f, 2.52f, .04f) * Mat.RY(90) * Mat.S(.73f));
                    Asset(b,"sconce",-.88f,1.54f,.015f,0,.52f);
                    b.Lamp(-.88f, 1.94f, .46f, 5.7f, 1.22f, .76f, .39f);
                }
                b.Pop();
                left += w;
            }
            if (far) return;
            if (!door) b.Block(0, 0, -.11f, width, height, .24f);
            else
            {
                float gap = opening * .58f;
                float half = (width - gap) / 2;
                for (int i = -1; i <= 1; i += 2)
                    b.Block(i * (gap + half) / 2, 0, -.1f, half, height, .27f);
                b.Block(0, height * .75f, -.1f, gap, height * .25f, .26f);
            }
        }

        static void Facade(SB b, float w, float d, float y, float h, int k, bool door, bool stone,
            bool far = false, bool service = false, bool backDoor = false, bool openFront = false)
        {
            for (int wall = 0; wall < 4; wall++)
            {
                bool front = wall == 0, side = wall % 2 == 1;
                if (front && openFront) continue;
                b.Push(Mat.RY(wall * 90) * Mat.T(0, y, (side ? w : d) * .5f));
                WallRun(b, side ? d : w, h, k + 2 * wall, (front && door) || (wall == 2 && backDoor), stone, far, service && front);
                b.Pop();
            }
        }

        static void TileFloor(SB b, float x, float y, float z, float w, float d, bool oak)
        {
            if (d <= .01f || w <= .01f) return;
            // 木板和磚塊的原點可能不同，兩者的頂面都要對齊碰撞盒頂端。
            string tile = oak ? "Floor_WoodDark" : "Floor_Brick";
            float tileY = y - Mod.Get("wld_" + tile).hi.y;
            int nx = Mathf.CeilToInt(w / (oak ? 2.7f : 2.35f)), nz = Mathf.CeilToInt(d / 2.6f);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var frame = Mat.T(x - w / 2 + (i + .5f) * w / nx, tileY, z - d / 2 + (j + .5f) * d / nz);
                    Asset(b, tile, frame * Mat.S(w / (2 * nx), 1, d / (2 * nz)));
                }
            b.Block(x, y - .13f, z, w, .13f, d);
        }

        static void BaseFloor(SB b, float w, float d, float y, bool stairs, bool far = false)
        {
            b.Tint(0x8e8880);
            b.BoxB(0, -1.65f, 0, w + .06f, y + 1.62f, d + .06f, L.DarkBrick);
            b.White();
            if (far) return;
            TileFloor(b, 0, y, 0, w, d, false);
            if (!stairs) return;
            float scaleY = Mathf.Max(y + .42f, .74f);
            b.Push(Mat.T(0, y - scaleY, d / 2 + .64f) * Mat.S(1.13f, scaleY, .64f));
            Asset(b, "Stairs_Exterior_Straight", 0, 0, 0);
            for (int i = 0; i < 5; i++) b.Block(0, -.2f, .8f - i * .4f, 2, .4f + i * .2f, .405f);
            b.Pop();
        }

        static void RoofKit(SB b, float w, float d, float y, float rise, int k, bool far = false, bool chimney = false)
        {
            bool large = w > 8.5f && !far;
            float sx = w / (large ? 8 : 6), sz = d / (large ? 12 : 8), sy = rise / (large ? 5.31f : 4.38f);
            b.Push(Mat.T(0, y, 0) * Mat.S(sx, sy, sz));
            b.Tint(Clay[k % Clay.Length]);
            Asset(b, far ? "roof_far" : large ? "Roof_RoundTiles_8x12" : "Roof_RoundTiles_6x8", 0, 0, 0);
            b.Tint(LimeWash[k % LimeWash.Length]);
            for (int s = -1; s <= 1; s += 2)
                Asset(b, large ? "Roof_Front_Brick8" : "Roof_Front_Brick6", 0, 0, s * (large ? 6 : 4), s < 0 ? 180 : 0);
            b.White();
            if (chimney && k % 4 == 3 && !far && !large)
                Asset(b, "Roof_Dormer_RoundTile", -.95f, 1.32f, .7f, 0, .93f);
            b.Pop();
            if (chimney)
            {
                float x = w * (k % 2 == 0 ? .22f : -.22f), z = d * (k % 3 == 0 ? .25f : -.25f);
                Asset(b, k % 2 == 0 ? "Prop_Chimney" : "Prop_Chimney2", Mat.T(x, y + rise * .24f, z) * Mat.S(.75f, rise * .245f, .75f));
            }
        }

        static void UpperLanding(SB b, float w, float d, float y, float rise)
        {
            // 樓梯面使用原模型，另做等高碰撞階，避免角色被踏板縫隙絆住。
            float x = w / 2 - 1.34f, z = 2.16f, cut = w / 2 - 2.36f;
            TileFloor(b, (cut - w / 2) / 2, y + rise, 0, cut + w / 2, d, true);
            float end = z - 4.14f;
            TileFloor(b, w / 2 - 1.18f, y + rise, (end - d / 2) / 2, 2.36f, d / 2 + end, true);
            TileFloor(b, w / 2 - 1.18f, y + rise, (z + d / 2) / 2, 2.36f, d / 2 - z, true);
            b.Push(Mat.T(x, y, z) * Mat.S(1, rise / 3, 1));
            Asset(b, "Stair_Interior_Solid", 0, 0, 0);
            for (int i = 0; i < 15; i++) b.Block(0, 0, -(i + .5f) * .28f, 1.65f, (i + 1) * .2f, .281f);
            b.Pop();
            for (int i = 0; i < 2; i++) Asset(b, "Prop_WoodenFence_Single", cut, y + rise, -1 + i * 2, 90);
            b.Block(cut, y + rise, 0, .11f, .81f, 4);
            Asset(b, "Prop_WoodenFence_Single", w / 2 - 1.29f, y + rise, z, 0);
            b.Block(w / 2 - 1.29f, y + rise, z, 2, .81f, .11f);
        }

        static SB Residence(int k, int style, float w, float d, bool town, bool far = false)
        {
            var b = new SB();
            bool upper = w > 5.6f && d >= 7.45f && (town || style == 1 || k % 3 == 2);
            bool stone = style == 3 || town || k % 3 == 0;
            float y = town ? .19f : .40f, h = 3.08f + (k % 3) * .14f;
            BaseFloor(b, w, d, y, !town, far);
            Facade(b, w, d, y, h, k, true, stone, far, town && k % 3 == 0);
            if (upper) Facade(b, w, d, y + h, 3.1f, k + 3, false, false, far);
            float eaves = y + h + (upper ? 3.1f : 0);
            RoofKit(b, w, d, eaves, w * (.64f + (k % 5) * .05f), k + style, far, true);
            if (far) return b;
            TileFloor(b, 0, eaves, 0, w, d, true);
            if (upper)
            {
                UpperLanding(b, w, d, y, h);
                Cot(b, -w / 2 + 1.37f, y + h, -d / 2 + 1.56f, 0, k % 3);
                PlaceProp(b, "GothicCabinet_01", -w / 2 + .85f, y + h, d / 2 - 1.43f, 90, 1.82f);
                Chair(b, -.38f, y + h, d / 2 - .81f, 176, 3);
                Pendant(b, -.76f, eaves, 0, .76f);
                PlaceProp(b, "wooden_bookshelf_worn", -w / 2 + 1.31f, y, -d / 2 + .59f, 0, 1.95f);
                Meal(b, -w / 2 + .95f, y, .13f, 90, k);
                Chair(b, -w / 2 + 1.94f, y, .13f, -90, k % 3 == 1 ? 3 : 0);
                PlaceProp(b, "Barrel", -w / 2 + .76f, y, d / 2 - .81f);
            }
            else
            {
                int s = k % 2 == 0 ? 1 : -1;
                Cot(b, s * (w / 2 - 1.37f), y, -d / 2 + 1.60f, 0, k % 2);
                Meal(b, -s * (w / 2 - .92f), y, .15f, 90 * s, k);
                Chair(b, -s * (w / 2 - 1.93f), y, .18f, -90 * s, k % 3 == 2 ? 3 : 0);
                PlaceProp(b, "Bookcase_2", s * (w / 2 - .56f), y, d / 2 - 1.24f, -s * 90, .95f);
                Asset(b, "brass_vase_02", -s * (w / 2 - .85f), y, -d / 2 + .74f, 0, .74f);
            }
            Pendant(b, upper ? -.48f : 0, y + h, 0, .72f);
            if (k % 4 == 0) Asset(b, "wooden-straw-broom", -1.49f, y - .15f, d / 2 + .22f, 8, 1.38f);
            b.distant = Residence(k, style, w, d, town, true);
            return b;
        }

        static SB VillageHome(int seed, int style)
        {
            var r = new Rng(seed * 79 + 13);
            return Residence(seed, style, r.Range(5.55f, 7.18f), r.Range(6.46f, 8.42f), false);
        }

        static SB RowHouse(int k)
        {
            TownSize(k, out float w, out float d);
            return Residence(k + 7, 1, Mathf.Max(5.22f, w * .81f), d * .94f, true);
        }
    }
}
