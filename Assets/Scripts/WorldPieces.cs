using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    // 顯示網格和碰撞網格分開，木紋、燈罩、瓶口等細節不會阻擋角色移動。
    public partial class SB
    {
        public readonly List<(Vector3 pos,int kind)> stations=new List<(Vector3,int)>();
        public readonly List<Resting.Spot> seats = new List<Resting.Spot>();
        internal List<Mat> outdoorBenches;
        public SB distant;
        public MB proxy;
        public void Block(float x, float y, float z, float w, float h, float d)
        {
            if (w <= 0 || h <= 0 || d <= 0) return;
            proxy ??= new MB();
            proxy.Push(m);
            proxy.BoxB(x, y, z, w, h, d, L.Brick);
            proxy.Pop();
        }

        public Mesh Hull(string key)
        {
            if (proxy == null && solidT.Count == 0) return null;
            if (proxy == null && v.Count < 4096) return BuildCollider(key);
            var positions = new List<Vector3>();
            var indices = new List<int>();
            void Collect(MB b, Mat at)
            {
                if (b == null || b.solidT.Count == 0) return;
                var ids = new Dictionary<int, int>();
                foreach (int index in b.solidT)
                {
                    if (!ids.TryGetValue(index, out int id))
                    {
                        ids[index] = id = positions.Count;
                        positions.Add(at.P(b.v[index]));
                    }
                    indices.Add(id);
                }
            }
            Collect(this, Mat.I);
            Collect(proxy, Mat.I);
            if (indices.Count == 0) return null;
            var mesh = new Mesh { name = key + "_col" };
            if (positions.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(positions);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }

        public void MergeContents(SB other)
        {
            mounts.Include(other.mounts, m, v.Count);
            foreach (var p in other.fires) { var q = m.P(new Vector3(p.x, p.y, p.z)); fires.Add(new Vector4(q.x, q.y, q.z, p.w * m.y.magnitude)); }
            foreach(var basin in other.basins) basins.Add(m*basin);
            foreach(var d in other.doors) Door(d.at,d.style);
            foreach(var st in other.stations) stations.Add((m.P(st.pos),st.kind));
            foreach (var seat in other.seats)
            {
                var s = seat;
                s.pos = m.P(s.pos); s.height*=m.y.magnitude;
                s.forward = m.D(s.forward).normalized;
                seats.Add(s);
            }
            if (other.proxy == null) return;
            proxy ??= new MB();
            int start = proxy.v.Count;
            foreach (var p in other.proxy.v) proxy.v.Add(m.P(p));
            foreach (var i in other.proxy.solidT) proxy.solidT.Add(start + i);
        }
    }

    public static partial class Structures
    {
        // 直接使用模型原點，門框、窗戶和地板保留 Quaternius 的模組接點。
        static void Asset(SB b, string key, float x, float y, float z, float yaw = 0, float size = 1)
            => Asset(b, key, Mat.T(x, y, z) * Mat.RY(yaw) * Mat.S(size));

        static void Asset(SB b, string key, Mat at)
        {
            bool solid = b.solid;
            b.solid = false;
            var model = Mod.Get("wld_" + key);
            b.mounts.Record(key, model, b.m * at, b.v.Count);
            b.Put(model, at);
            b.solid = solid;
        }

        static void PlaceProp(SB b, string key, float x, float y, float z, float yaw = 0, float scale = 1, float width = .86f)
        {
            var q = Mod.Get("wld_" + key);
            b.Push(Mat.T(x, y, z) * Mat.RY(yaw) * Mat.S(scale));
            Asset(b, key, 0, 0, 0);
            b.Block((q.hi.x + q.lo.x) * .5f, q.lo.y, (q.hi.z + q.lo.z) * .5f,
                q.Size.x * width, q.Size.y * .92f, q.Size.z * width);
            b.Pop();
        }

        public static SB Prop(string key, float height = 1, float y = 0, float yaw = 0)
        {
            var b = new SB();
            PlaceProp(b, key, 0, y, 0, yaw, height);
            return b;
        }

        static void Chair(SB b, float x, float y, float z, float yaw, int kind = 0, bool usable = true)
        {
            var at = Mat.T(x, y, z) * Mat.RY(yaw);
            b.Push(at);
            float h=.50f,depth=-.045f;
            switch (kind)
            {
                case 1:
                    h=.454f;depth=-.038f;
                    Asset(b, "Bench", Mat.S(.85f, .90f, 1));
                    b.Block(0, 0, 0, 2.32f, .47f, .48f);
                    break;
                case 2:
                    h=.463f;depth=-.037f;
                    Asset(b, "ArmChair_01", 0, 0, 0, 0, 1.0f);
                    b.Block(0, 0, 0, .78f, .47f, .65f);
                    break;
                case 3:
                    h=.475f;depth=0;
                    Asset(b, "wooden_stool_02", 0, 0, 0, 0, .48f);
                    b.Block(0, 0, 0, .58f, .46f, .42f);
                    break;
                case 4:
                    h=.389f;depth=.028f;
                    KingsSeat(b);
                    break;
                default:
                    Asset(b, "Chair_1", 0, 0, 0);
                    b.Block(0, 0, 0, .48f, .48f, .49f);
                    break;
            }
            if (usable) b.seats.Add(new Resting.Spot(b.m * Mat.T(0,h,depth),false,kind,h));
            b.Pop();
        }

        static void Cot(SB b, float x, float y, float z, float yaw, int k)
        {
            b.Push(Mat.T(x, y, z) * Mat.RY(yaw));
            if (k == 2) Asset(b, "GothicBed_01", Mat.S(1.55f, 1.64f, 1.73f));
            else Asset(b, k == 1 ? "Bed_Twin1" : "Bed_Twin2", 0, 0, 0);
            b.Block(0, 0, 0, 1.51f, .49f, 2.26f);
            b.seats.Add(new Resting.Spot(b.m * Mat.T(0, k == 2 ? .49f : .52f, 0), true));
            b.Pop();
        }

        static void Meal(SB b, float x, float y, float z, float yaw, int set, bool benches = false, bool reserved = false)
        {
            b.Push(Mat.T(x, y, z) * Mat.RY(yaw));
            b.stations.Add((b.m.P(new Vector3(0,.8f,0)),0));
            Asset(b, "Table_Large", Mat.S(.84f, 1, .89f));
            b.Block(0, 0, 0, 2.32f, .81f, .90f);
            Asset(b, "Mug", -.68f, .81f, -.2f, 53);
            Asset(b, "Mug", .65f, .81f, .18f, 172);
            if (set % 3 == 0) Asset(b, "wine_bottles_01", 0, .81f, 0, 15, .32f);
            else if (set % 3 == 1) Asset(b, "brass_vase_03", -.12f, .81f, .01f, 0, .31f);
            else Asset(b, "wooden_bowl_01", 0, .81f, 0, 0, .13f);
            if (benches)
                for (int side = -1; side <= 1; side += 2)
                    Chair(b, 0, 0, side * .95f, side > 0 ? 180 : 0, 1, !reserved);
            b.Pop();
        }

        static void Pendant(SB b, float x, float y, float z, float size)
        {
            Asset(b, "Chandelier_02", x, y - size, z, 0, size);
            b.Lamp(x, y - size * .88f, z, Mathf.Max(6, size * 5.5f), 1.31f, .85f, .52f, true);
        }

        static void IronLamp(SB b, float scale)
        {
            b.Push(Mat.T(0, -.10f, 0) * Mat.S(scale));
            Asset(b, "lamp", 0, 0, 0);
            b.emis = 1;
            Asset(b, "lamp_glass", 0, 0, 0);
            b.emis = 0;
            b.Block(0, -.15f, 0, .24f, 3.62f, .24f);
            b.Lamp(0, 3.28f, 0, 15 * scale, 1.38f, .90f, .47f);
            b.Pop();
        }

        static void Market(SB b, int k)
        {
            b.Tint(k % 3 == 0 ? 0xffdbb4 : k % 3 == 1 ? 0xb6c9ea : 0xe7d0be);
            b.stations.Add((b.m.P(new Vector3(0,.96f,0)),1+k%3));
            Asset(b, "Stall_Empty", Mat.S(1.78f, 1.13f, 1.45f));
            b.White();
            b.Block(0, -.15f, 0, 3.1f, 1.12f, 1.13f);
            if (k % 3 == 0)
            {
                Asset(b, "FarmCrate_Apple", -.72f, .96f, 0, 6, 1.25f);
                Asset(b, "FarmCrate_Apple", .65f, .96f, .03f, -5, 1.25f);
            }
            else if (k % 3 == 1)
            {
                Asset(b, "brass_vase_02", -.9f, .96f, 0, 0, .62f);
                Asset(b, "brass_vase_03", -.52f, .96f, .16f, 0, .34f);
                Asset(b, "wooden_bowl_01", .39f, .96f, 0, 0, .16f);
                Asset(b, "Lantern_01", 1.04f, .96f, 0, 0, .43f);
            }
            else
            {
                Asset(b, "Book_Stack_1", -1, .96f, .03f, 8, 1.34f);
                Asset(b, "Book_Stack_1", -.54f, .96f, -.04f, -4);
                Asset(b, "CandleStick_Triple", .72f, .96f, 0);
            }
        }

        static void Heraldry(SB b, float x, float y, float z, float w, float h, int col)
        {
            if (w < .1f) return;
            b.Tint(col == 0x3f5c90 ? 0x9caadd : 0xffc9b5);
            b.sway = 12;
            Asset(b, "Banner_1_Cloth", Mat.T(x, y, z) * Mat.S(w / .81f, h / 2.25f, 1));
            b.sway = 0;
            b.White();
        }

        static SB Pennant(bool camp)
        {
            var b = new SB();
            float h = camp ? 3.85f : 5.1f;
            b.Tint(0x73523d);
            // 旗架的牆端在局部 y=.73，城旗的放大倍率也要算進柱高。
            float top = h - .53f + .80f * (camp ? 1.05f : 1.48f);
            b.BoxB(0, -.3f, 0, .14f, top + .3f, .14f, L.Plank);
            b.White();
            Asset(b, camp ? "Banner_2" : "Banner_1", 0, h - .53f, 0, 180, camp ? 1.05f : 1.48f);
            return b;
        }

        static SB Supplies()
        {
            var b = new SB();
            PlaceProp(b, "wooden_crate_01", 0, 0, 0, 0, .68f);
            PlaceProp(b, "Crate_Wooden", .24f, .7f, 0, 13, .76f);
            PlaceProp(b, "wine_barrel_01", -1.31f, 0, 0, -18, 1.06f);
            PlaceProp(b, "Barrel", 1.17f, 0, .07f);
            return b;
        }

        public static SB FieldAsset(string key)
        {
            switch (key)
            {
                case "tent1": case "tent4": return Prop("bell-tent", 2.64f, -.16f);
                case "tent0": case "tent2": case "tent3": return Prop("a-frame-canvas-tent", 2.44f, -.16f);
                case "bandflag": return Pennant(true);
                case "dummy": return Prop("Dummy");
                case "loot": return Supplies();
                case "campfire":
                {
                    // 石坑、炭床及原木長椅依各營地的地表另行安裝。
                    var b = new SB(); b.solid = false;
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.0472f + .3f;
                        b.Tint(i % 2 == 0 ? 0x3a2c22 : 0x4a3626);
                        b.Limb(new Vector3(Mathf.Cos(a) * .46f, .20f, Mathf.Sin(a) * .46f),
                               new Vector3(Mathf.Cos(a) * .06f, .66f, Mathf.Sin(a) * .06f), .13f, .13f, .09f, .09f, L.Bark);
                    }
                    b.Tint(0x2a201c);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.094f + .8f;
                        b.Limb(new Vector3(Mathf.Cos(a) * .40f, .225f, Mathf.Sin(a) * .40f),
                               new Vector3(-Mathf.Cos(a) * .36f, .30f, -Mathf.Sin(a) * .36f), .11f, .11f, .10f, .10f, L.Bark);
                    }
                    b.emis = 2; b.Tint(0xff8a3c); b.Blob(0, .30f, 0, .30f, .13f, .30f, 1, .3f, 99, L.Fire); b.emis = 0;
                    b.White(); b.Fire(0, .36f, 0, .95f, 16);
                    return b;
                }
                default: return null;
            }
        }

        // 在開口兩側安裝 Poly Haven 原始門扇，保持通道暢通。
        static void OpenGate(SB b, float x, float y, float z, float width, float height,bool closed=false)
        {
            b.Push(Mat.T(x, y, z) * Mat.S(width / 1.91f, height / 2.83f, width / 2));
            Asset(b, "frame", 0, 0, 0);
            b.Door(Mat.I,closed?9:0);
            b.Pop();
        }
    }
}
