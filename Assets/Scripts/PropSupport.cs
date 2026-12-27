using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    public partial class SB
    {
        internal readonly PropSupport mounts = new PropSupport();
    }

    // 木架、燈、畫框等已烘進同一網格，不能用整棟的 Bounds 或碰撞盒判斷。
    // 在合併前記錄各自的接點及頂點區間，在合併後檢查牆、樑、層板的實際三角形。
    internal sealed class PropSupport
    {
        struct Socket
        {
            public string key;
            public int start, end;
            public Vector3 point, direction;
            public float width;
        }

        readonly List<Socket> probes = new List<Socket>();
        readonly List<Socket> feet = new List<Socket>();
        static int count, fixedMounts, fixedFeet, measuredFeet, signs, lights, carts, failures;
        int mountsAdded, invalid;
        float worstJoin;
        static float worstGap;
        const float Tolerance = .004f;

        public static void Reset()
        {
            count = fixedMounts = fixedFeet = measuredFeet = signs = lights = carts = failures = 0;
            worstGap = 0;
        }
        public static void Report()
        {
            Debug.Log($"[PropSupport] anchors={count} terrain={measuredFeet} signs/banners={signs} lights={lights} wagonPoints={carts} addedBrackets={fixedMounts} addedFeet={fixedFeet} maxGapMm={1000*worstGap:F2} unresolved={failures}");
        }

        public void Include(PropSupport source, Mat frame, int offset)
        {
            foreach (var old in source.probes)
            {
                var s = old;
                s.point = frame.P(s.point);
                s.direction = frame.D(s.direction).normalized;
                s.start += offset;
                s.end += offset;
                probes.Add(s);
            }
        }

        void Add(string key, int start, int end, Vector3 point, Vector3 direction, float width)
        {
            probes.Add(new Socket { key = key, start = start, end = end, point = point, direction = direction.normalized, width = width });
        }
        public void Wall(string key, Mat frame, Vector3 point, int start, int end)
        {
            Add(key, start, end, frame.P(point), -frame.z, .093f);
        }

        public void Record(string key, Mod model, Mat at, int start)
        {
            int end = start + model.p.Length;
            void Foot(float x, float y, float z, float width)
            {
                Add(key, start, end, at.P(new Vector3(x,y,z)), Vector3.down, width);
            }
            switch (key)
            {
                case "Torch_Metal": case "Shield_Wooden":
                    Wall(key, at, Vector3.zero, start, end); return;
                case "sconce":
                    Wall(key, at, new Vector3(0,.8f,-.035f), start, end); return;
                case "Banner_1": case "Banner_2":
                    // 這兩款招牌向局部 -X 伸出，固定端在 +X。
                    Add(key, start, end, at.P(new Vector3(0,.73f,0)), at.x, .11f); return;
                case "Banner_1_Cloth": case "Banner_2_Cloth":
                    for (int side = -1; side <= 1; side += 2)
                        Wall(key, at, new Vector3(side*.30f,0,0), start, end);
                    return;
                case "Chandelier_02": case "lamp_hand":
                    // 提燈把手的接點略偏離模型中軸，從環頂接到上方實體。
                    var high = model.p[0];
                    foreach (var v in model.p) if (v.y > high.y) high = v;
                    Add(key, start, end, at.P(high), Vector3.up, .038f); return;
                case "Prop_Wagon":
                    // 左右輪圈、兩支車轅的最低點分別量測，不能用車軸中心代替。
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Foot(side*.867f,.003f,-2.362f,.17f);
                        Foot(side*.69f,.025f,.853f,.105f);
                    }
                    return;
                case "Prop_WoodenFence_Single":
                    Foot(-.95f,model.lo.y,0,.116f); Foot(.95f,model.lo.y,0,.116f); return;
                case "Stall_Empty":
                case "Table_Large":
                case "chest":
                case "wooden_crate_01":
                    // 比較四個角的實際著地頂點。攤架、桌腳和寶箱不能只量單邊。
                    for (int x=-1; x<=1; x+=2)
                    for (int z=-1; z<=1; z+=2)
                    {
                        Vector3 foot = new Vector3(0,float.PositiveInfinity,0);
                        foreach (var v in model.p)
                            if (x*v.x > .25f*model.Size.x && z*v.z > .25f*model.Size.z && v.y < foot.y) foot = v;
                        if (!float.IsInfinity(foot.y)) Foot(foot.x,foot.y,foot.z,key=="chest" ? .095f : .14f);
                    }
                    return;
                case "lamp": case "wooden-arrow-signpost": case "wooden-signpost":
                    // 底圈在斜坡的下緣也必須有支撐。從模型最低一圈各取四方的外緣。
                    foreach (var dir in new [] {Vector3.left, Vector3.right, Vector3.back, Vector3.forward})
                    {
                        var edge = model.p[0];
                        float far = float.NegativeInfinity;
                        foreach (var v in model.p)
                        {
                            float d = Vector3.Dot(v,dir);
                            if (v.y < model.lo.y+.009f && d>far) { far=d; edge=v; }
                        }
                        Add(key,start,end,at.P(edge),Vector3.down,key=="lamp" ? .105f : .18f);
                    }
                    return;
                case "Barrel": case "wine_barrel_01": case "Crate_Wooden":
                case "wooden-straw-broom": case "Dummy": case "Whetstone": case "Anvil_Log":
                case "WeaponStand": case "Workbench": case "Bookcase_2":
                case "wooden_bookshelf_worn": case "GothicCabinet_01": case "Cauldron":
                case "old-stone-wishing-well": case "stone-cross-gravestone": case "fountain":
                case "effigy": case "gothic_statue": case "open-gold-treasure-chest":
                case "brazier": case "rectangular-hay-bale": case "a-frame-canvas-tent": case "bell-tent":
                case "Book_Stack_1": case "Mug": case "wooden_bowl_01": case "wine_bottles_01":
                case "brass_vase_02": case "brass_vase_03": case "FarmCrate_Apple":
                case "CandleStick_Triple": case "Lantern_01": case "medieval-castle-fortress":
                    var low = model.p[0];
                    foreach (var v in model.p) if (v.y < low.y) low = v;
                    float width = Mathf.Clamp(Mathf.Min(model.Size.x*at.x.magnitude,model.Size.z*at.z.magnitude)*.42f,.055f,.32f);
                    Add(key, start, end, at.P(low), Vector3.down, width);
                    return;
            }
        }

        // 每組只檢查一次，先以三角形批次包圍盒排除不相交的房間。
        const int Batch = 96 * 3;
        static float Trace(SB b, List<Bounds> boxes, Socket s, Vector3 direction, float limit)
        {
            var ray = new Ray(s.point - direction*.08f, direction);
            float best = limit + .08f;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (!boxes[i].IntersectRay(ray, out float near) || near > best) continue;
                int end = Mathf.Min(b.t.Count, (i+1)*Batch);
                for (int j=i*Batch; j < end; j+=3)
                {
                    int id = b.t[j];
                    if (id >= s.start && id < s.end) continue;
                    var p = b.v[id];
                    var a = b.v[b.t[j+1]]-p;
                    var c = b.v[b.t[j+2]]-p;
                    var n = Vector3.Cross(direction,c);
                    float det = Vector3.Dot(a,n);
                    if (Mathf.Abs(det)<1e-8f) continue;
                    var t = ray.origin-p;
                    float u = Vector3.Dot(t,n)/det;
                    if (u < -.00001f || u > 1.00001f) continue;
                    var q = Vector3.Cross(t,a);
                    float v = Vector3.Dot(direction,q)/det;
                    if (v < -.00001f || u+v > 1.00001f) continue;
                    float distance = Vector3.Dot(c,q)/det;
                    if (distance>=0 && distance<best) best = distance;
                }
            }
            return best >= limit+.08f ? float.PositiveInfinity : best-.08f;
        }

        public void Fit(SB b, string key)
        {
            if (key=="c_bunting")
            {
                Add(key,0,b.v.Count,new Vector3(-13,-.6f,0),Vector3.down,.46f);
                Add(key,0,b.v.Count,new Vector3( 13,-.6f,0),Vector3.down,.46f);
            }
            if (key=="bandflag" || key=="c_flag" || key=="scarecrow")
                Add(key,0,b.v.Count,new Vector3(0,-.3f,0),Vector3.down,.14f);
            if (probes.Count == 0) return;
            var boxes = new List<Bounds>();
            for (int i=0; i<b.t.Count; i+=Batch)
            {
                var box = new Bounds(b.v[b.t[i]],Vector3.zero);
                int end = Mathf.Min(i+Batch,b.t.Count);
                for (int j=i+1; j<end; j++) box.Encapsulate(b.v[b.t[j]]);
                box.Expand(.002f);
                boxes.Add(box);
            }
            bool solid = b.solid;
            b.solid = false;
            b.emis = b.sway = 0;
            var supports = new List<(Socket socket, Vector3 to)>();
            foreach (var s in probes)
            {
                bool basePoint = s.direction.y < -.99f;
                var dir = s.direction;
                float distance = Trace(b,boxes,s,dir,basePoint ? 6 : dir.y > .99f ? 14 : 3.4f);
                if (float.IsInfinity(distance) && !basePoint)
                {
                    // 沒有正對著牆的壁飾改從橫樑吊掛；無頂棚的燈改用側面的支架。
                    foreach (var axis in new [] { Vector3.up,Vector3.left,Vector3.right,Vector3.forward,Vector3.back })
                    {
                        float d = Trace(b,boxes,s,axis,4);
                        if (d < distance) { distance = d; dir = axis; }
                    }
                }
                if (float.IsInfinity(distance))
                {
                    feet.Add(s);
                    continue;
                }
                if (distance > Tolerance)
                    supports.Add((s,s.point+dir*distance));
                else worstJoin = Mathf.Max(worstJoin,distance);
            }
            foreach (var pair in supports)
            {
                var s = pair.socket;
                var d = (pair.to-s.point).normalized;
                bool metal = s.direction.y > -.99f;
                float w = s.width;
                b.Tint(metal ? 0x554a3c : 0x745238);
                int begin = b.v.Count;
                b.Limb(s.point-d*.026f,pair.to+d*.03f,w,w,w,w,metal ? L.Metal : L.Plank);
                // 用新支架實際頂點沿承力方向重新量兩端，不把已呼叫 Limb 當作接上。
                float startGap = float.PositiveInfinity, endGap = float.PositiveInfinity;
                for (int i=begin; i<b.v.Count; i++)
                {
                    startGap = Mathf.Min(startGap, Vector3.Dot(b.v[i]-s.point,d));
                    endGap = Mathf.Min(endGap, Vector3.Dot(pair.to-b.v[i],d));
                }
                float delta = Mathf.Max(startGap,endGap);
                if (delta > Tolerance) invalid++;
                worstJoin = Mathf.Max(worstJoin,delta);
                mountsAdded++;
            }
            b.White(); b.solid = solid;
        }

        public void Ground(Transform parent)
        {
            count += probes.Count;
            fixedMounts += mountsAdded;
            failures += invalid;
            worstGap = Mathf.Max(worstGap,worstJoin*parent.lossyScale.y);
            foreach (var s in probes)
            {
                switch (s.key)
                {
                    case "wooden-arrow-signpost": case "wooden-signpost": case "Banner_1": case "Banner_2":
                    case "Banner_1_Cloth": case "Banner_2_Cloth": signs++; break;
                    case "lamp": case "lamp_hand": case "Chandelier_02": case "sconce": case "Torch_Metal":
                    case "Lantern_01": lights++; break;
                    case "Prop_Wagon": carts++; break;
                }
            }
            MB post = null;
            foreach (var s in feet)
            {
                measuredFeet++;
                var at = parent.TransformPoint(s.point);
                float floor = WorldMap.Height(at.x,at.z);
                // 大型建物的外側、空島與棧橋不能用水底或島下的地表作支點。
                if (at.y > floor+.12f && Physics.Raycast(at+Vector3.up*.04f,Vector3.down,out var hit,12,1,QueryTriggerInteraction.Ignore))
                    floor = Mathf.Max(floor,hit.point.y);
                float gap = at.y-floor;
                if (gap <= Tolerance) { worstGap = Mathf.Max(worstGap,gap); continue; }
                if (gap > 12 || float.IsNaN(gap))
                {
                    failures++;
                    Debug.LogWarning($"[PropSupport] no support {parent.name}/{s.key} at {at} gap={gap:F3}");
                    continue;
                }
                post ??= new MB { solid=false };
                float h = gap / parent.lossyScale.y;
                float w = s.width;
                bool stone = s.key == "lamp" || s.key == "gothic_statue" || s.key == "fountain";
                post.Tint(stone ? 0x979188 : 0x745238);
                int begin = post.v.Count;
                post.BoxB(s.point.x,s.point.y-h-.065f,s.point.z,w,h+.09f,w,stone ? L.Cobble : L.Plank);
                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                for (int i=begin; i<post.v.Count; i++)
                {
                    float y = parent.TransformPoint(post.v[i]).y;
                    lo = Mathf.Min(lo,y);
                    hi = Mathf.Max(hi,y);
                }
                float residual = Mathf.Max(lo-floor,at.y-hi);
                if (residual > Tolerance) failures++;
                worstGap = Mathf.Max(worstGap,residual);
                fixedFeet++;
            }
            if (post == null) return;
            var go = new GameObject("道具支座");
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh = post.Build("PropSupport");
            go.AddComponent<MeshRenderer>().sharedMaterial = G.mat;
        }
    }
}
