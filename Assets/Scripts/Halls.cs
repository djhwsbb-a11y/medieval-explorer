using UnityEngine;

namespace Medieval
{
    public static partial class Structures
    {
        static SB InnHall(bool guild)
        {
            var b = new SB();
            float w = guild ? 11.5f : 13.5f, d = guild ? 11 : 10, y = .22f, h = 3.55f;
            int k = guild ? 4 : 7;
            BaseFloor(b, w, d, y, true);
            Facade(b, w, d, y, h, k, true, true, false, true, true);
            Facade(b, w, d, y + h, 3.2f, k + 5, false, false);
            UpperLanding(b, w, d, y, h);
            TileFloor(b, 0, y + h + 3.2f, 0, w, d, true);
            RoofKit(b, w, d, y + h + 3.2f, guild ? 7 : 6.6f, k, false, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Asset(b, side > 0 ? "Banner_1" : "Banner_2", side * 3.8f, 5.3f, d / 2 + .03f, 90, 1.27f);
                Pendant(b, side * 2.5f, y + h, 0, .92f);
            }
            Pendant(b, 0, y + h + 3.2f, 0, .83f);
            if (guild)
            {
                for (int i = 0; i < 4; i++)
                {
                    PlaceProp(b, "wooden_bookshelf_worn", -w / 2 + .69f, y, -3.3f + i * 2.16f, 90, 2.38f);
                    PlaceProp(b, "Bookcase_2", -w / 2 + .62f, y + h, -3.25f + i * 2.12f, 90);
                }
                Meal(b, -2.47f, y, 0, 90, 2, true);
                Chair(b, 2.18f, y, -3.6f, 10, 2);
                Asset(b, "brass_vase_02", 3.3f, y, -3.69f, 0, .82f);
                PlaceProp(b, "Workbench", -.5f, y + h, .1f);
                Asset(b, "medieval-castle-fortress", -.54f, y + h + .89f, 0, 180, .57f);
                Asset(b, "Book_Stack_1", .2f, y + h + .89f, .02f);
                Chair(b, -.5f, y + h, -1.15f, 0, 2);
                Asset(b, "Shield_Wooden", 1.55f, y + h + 1.52f, -d / 2 + .26f, 0, 1.55f);
            }
            else
            {
                PlaceProp(b, "Workbench", -3.08f, y, -2.04f, 0, 1.09f);
                Asset(b, "wine_bottles_01", -3.62f, y + .98f, -2.03f, 0, .36f);
                Asset(b, "Mug", -2.5f, y + .98f, -1.83f);
                for (int i = 0; i < 3; i++) PlaceProp(b, "wine_barrel_01", -5.43f + i * 1.36f, y, -3.89f, i * 13, 1.12f);
                Meal(b, -3.34f, y, 1.76f, 0, 0, true);
                Meal(b, 2.45f, y, -.26f, 90, 1, true);
                for (int i = 0; i < 3; i++)
                {
                    Cot(b, -4.9f + i * 3.44f, y + h, -3.2f, 0, i);
                    PlaceProp(b, "GothicCabinet_01", -4.79f + i * 3.41f, y + h, 3.83f, 180, 1.8f);
                }
                Chair(b, -.6f, y + h, .88f, -128, 2);
                // 對齊 Town.cs 在戶外餐桌安排的旅人。
                for (int i = 0; i < 4; i++) Meal(b, -6 + i * 4.4f, 0, 9 + i % 2 * 2.4f, 0, i, true, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Push(Mat.T(side * 8.92f, 0, 7.35f));
                    IronLamp(b, 1.06f);
                    b.Pop();
                }
            }
            return b;
        }

        static SB Smithy()
        {
            var b = new SB();
            const float y = .12f;
            BaseFloor(b, 10.5f, 8.4f, y, false);
            Facade(b, 10.5f, 8.4f, y, 4.24f, 5, false, true, openFront: true);
            for (int i = 0; i < 3; i++)
                Asset(b, "Wall_Arch", Mat.T(-3.5f + i * 3.5f, y, 4.13f) * Mat.S(1.75f, 1.42f, 1.2f));
            TileFloor(b, 0, y + 4.24f, 0, 10.5f, 8.4f, true);
            RoofKit(b, 10.5f, 8.4f, y + 4.24f, 4.4f, 3);
            Asset(b, "Prop_Chimney", Mat.T(-2.78f, y + .8f, -3.16f) * Mat.S(1.65f, 2.37f, 1.54f));
            PlaceProp(b, "stone_fire_pit", -2.67f, y, -2.67f, 0, .69f, .84f);
            b.Push(Mat.T(-2.67f, y, -2.67f));
            b.Tint(0x4f3931); b.Cyl(0, 0, 0, .85f, .75f, .18f, 16, L.Rock, L.Dirt); b.White();
            b.Pop();
            Asset(b, "unlit-campfire-log-pile", -2.67f, y + .168f, -2.67f, 0, .65f);
            b.Fire(-2.67f, y + .39f, -2.67f, .94f, 15);
            // 鐵匠站在 (1.45, -1.2) 朝向鐵砧。
            PlaceProp(b, "Anvil_Log", .58f, y, -1.2f, 90);
            PlaceProp(b, "Whetstone", -3.74f, y, .34f, 90);
            PlaceProp(b, "Workbench", 4.16f, y, .34f, -90);
            PlaceProp(b, "WeaponStand", 2.86f, y, -3.16f);
            Asset(b, "Shield_Wooden", .54f, 2.58f, -3.95f, 0, 1.65f);
            Chair(b, -3.83f, y, 2.68f, 76, 3);
            Asset(b, "Banner_2", 4.92f, 3.45f, 4.17f, 90);
            b.Push(Mat.T(-6.8f, 0, 1.5f) * Mat.RY(90));
            Merge(b, Supplies());
            b.Pop();
            Pendant(b, 1.7f, y + 4.24f, 0, .87f);
            return b;
        }

        static void GuardHall(SB b)
        {
            const float y = .22f;
            BaseFloor(b, 17.6f, 8, y, true);
            Facade(b, 17.6f, 8, y, 4.35f, 3, true, true, backDoor: true);
            TileFloor(b, 0, y + 4.35f, 0, 17.6f, 8, true);
            RoofKit(b, 17.6f, 8, y + 4.35f, 5, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                Cot(b, side * 6.9f, y, -1.93f, 0, 0);
                Cot(b, side * 4.04f, y, -1.93f, 0, 1);
                PlaceProp(b, "WeaponStand", side * 6.93f, y, 2.64f, 180);
                Chair(b, side * 3.16f, y, 2.98f, 180, 1);
                Asset(b, "Shield_Wooden", side * 3.16f, y + 2.1f, 3.72f, 180, 1.38f);
                Pendant(b, side * 3.74f, y + 4.35f, 0, 1.04f);
            }
        }

        static SB Chapel()
        {
            var b = new SB();
            const float y = .26f;
            BaseFloor(b, 11, 22, y, true);
            Facade(b, 11, 22, y, 5, 8, true, true, false, true);
            Facade(b, 11, 22, y + 5, 4, 2, false, true);
            TileFloor(b, 0, y + 9, 0, 11, 22, true);
            RoofKit(b, 11, 22, y + 9, 7, 1);
            PlaceProp(b, "medieval-bell-tower", -8.73f, -.56f, 6.84f, 0, 21, .65f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 5; i++) Chair(b, s * 2.85f, y, -3.94f + i * 2.52f, 180, 1);
                PlaceProp(b, "gothic_statue", s * 3.25f, y, -8.61f, -s * 16, 2.6f);
                Asset(b, "CandleStick_Triple", s * .91f, y + .81f, -8.74f, 0, 1.17f);
                b.Fire(s * .91f, y + 1.33f, -8.74f, .095f, 9);
            }
            PlaceProp(b, "Table_Large", 0, y, -8.74f);
            Asset(b, "Book_Stack_1", 0, y + .81f, -8.74f);
            for (int i = 0; i < 3; i++) Pendant(b, 0, y + 9, i * 6 - 6, 2.5f);
            return b;
        }

        static SB OpenStable()
        {
            var b = new SB();
            BaseFloor(b, 21.6f, 6.4f, .09f, false);
            Facade(b, 21.6f, 6.4f, .09f, 3.65f, 4, false, false, openFront: true);
            RoofKit(b, 21.6f, 6.4f, 3.74f, 4.2f, 5);
            for (int i = 0; i < 5; i++)
            {
                float x = -8.64f + i * 4.32f;
                Asset(b, "Wall_Arch", Mat.T(x, .09f, 3.16f) * Mat.S(2.16f, 1.22f, 1));
                if (i != 4) for (int j = 0; j < 3; j++)
                {
                    Asset(b, "Prop_WoodenFence_Single", Mat.T(x + 2.16f, .1f, -2 + j * 2) * Mat.RY(90) * Mat.S(1, 1.45f, 1));
                    b.Block(x + 2.16f, .09f, -2 + j * 2, .14f, 1.21f, 2);
                }
                PlaceProp(b, "rectangular-hay-bale", x - .93f, .09f, -1.97f, 0, 1.06f);
                if (i % 2 == 0) Pendant(b, x, 3.72f, 1.94f, .61f);
            }
            PlaceProp(b, "rectangular-hay-bale", 12.78f, 0, .91f, 30, 1.42f);
            b.Push(Mat.T(-10.73f, 0, 5.96f));
            IronLamp(b, 1);
            b.Pop();
            return b;
        }

        static SB ToolShed()
        {
            var b = new SB();
            BaseFloor(b, 3.55f, 3.08f, .16f, false);
            Facade(b, 3.55f, 3.08f, .16f, 2.88f, 2, true, false);
            RoofKit(b, 3.55f, 3.08f, 3.04f, 1.93f, 4);
            PlaceProp(b, "Barrel", -.94f, .16f, -.78f);
            PlaceProp(b, "Crate_Wooden", .86f, .16f, -.78f);
            Asset(b, "wooden-straw-broom", 1.16f, .16f, .43f, 0, 1.32f);
            return b;
        }

        static SB BogHouse()
        {
            var b = new SB();
            b.Push(Mat.T(0, 3.55f, 0));
            TileFloor(b, 0, 0, 0, 7.44f, 7.44f, true);
            Facade(b, 6.48f, 6.64f, 0, 3.43f, 4, true, false);
            RoofKit(b, 6.48f, 6.64f, 3.43f, 5.14f, 6, false, true);
            Cot(b, -1.78f, 0, -1.47f, 0, 1);
            Meal(b, 2.16f, 0, .14f, 90, 0);
            Chair(b, 1.13f, 0, .07f, 90, 3);
            PlaceProp(b, "Cauldron", -1.78f, 0, 1.61f);
            b.Lamp(-1.78f, 1.34f, 1.61f, 8, .42f, 1.22f, .47f, true);
            b.Pop();
            for (int s = -1; s <= 1; s += 2) for (int t = -1; t <= 1; t += 2)
                Asset(b, "Wall_Arch", Mat.T(s * 1.68f, -1.7f, t * 3.1f) * Mat.S(1.68f, 1.76f, 2));
            b.Push(Mat.T(0, -.03f, 8.4f) * Mat.S(1.29f, 1.19f, 1.11f));
            Asset(b, "Stair_Interior_Solid", 0, 0, 0);
            for (int i = 0; i < 15; i++) b.Block(0, -.42f, -(i + .5f) * .28f, 1.65f, .42f + (i + 1) * .2f, .281f);
            b.Pop();
            return b;
        }
    }
}
