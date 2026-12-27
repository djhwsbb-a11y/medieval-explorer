using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    public class Spin : MonoBehaviour { public Vector3 axis = Vector3.forward; public float speed = 20; void Update() { transform.Rotate(axis, speed * Time.deltaTime, Space.Self); } }
    public class Bob : MonoBehaviour
    {
        public float amp = 0.25f; Vector3 p; float o; Quaternion q;
        void Start() { p = transform.localPosition; q = transform.localRotation; o = p.x + transform.position.x; }
        void Update() { float t = Time.time * 0.8f + o; transform.localPosition = p + Vector3.up * Mathf.Sin(t) * amp; transform.localRotation = q * Quaternion.Euler(Mathf.Sin(t * 0.7f) * 1.5f, 0, Mathf.Cos(t * 0.9f) * 2.2f); }
    }

    /// 最近的燈火會傳進著色器，照亮周圍
    /// 全世界的燈火：以格子索引，畫面上不限數量
    public class Lamps : MonoBehaviour
    {
        public class Lamp { public Vector3 p; public float range; public Color col; public bool always; public Transform follow; public float power = 1; }
        public readonly List<Lamp> all = new List<Lamp>();
        const int GN = 128, CS = 8, K = 12, Max = 2048; readonly List<Lamp> use = new List<Lamp>();
        readonly ushort[] idx = new ushort[GN * GN * K]; readonly float[] score = new float[GN * GN * K]; readonly Vector4[] dat = new Vector4[Max * 2]; Texture2D ti, td; float next; Vector2 org; Mesh glow; Material gm;
        public Lamp Add(Vector3 p, float range, Color c, bool always) { var l = new Lamp { p = p, range = range, col = c, always = always }; all.Add(l); return l; }
        void Awake()
        {
            ti = new Texture2D(GN * 3, GN, TextureFormat.RGBA64, false, true) { filterMode = FilterMode.Point }; td = new Texture2D(Max, 2, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point };
            var v = new Vector3[Max * 4]; var uv = new Vector2[Max * 4]; var ix = new int[Max * 6]; for (int i = 0; i < Max; i++) { for (int k = 0; k < 4; k++) { v[i * 4 + k] = new Vector3(i, 0, 0); uv[i * 4 + k] = new Vector2(k == 1 || k == 2 ? 1 : -1, k >= 2 ? 1 : -1); } int o = i * 4, j = i * 6; ix[j] = o; ix[j + 1] = o + 1; ix[j + 2] = o + 2; ix[j + 3] = o; ix[j + 4] = o + 2; ix[j + 5] = o + 3; }
            glow = new Mesh { name = "燈暈", vertices = v, uv = uv, triangles = ix, bounds = new Bounds(Vector3.zero, Vector3.one * 20000) }; gm = new Material(Shader.Find("Medieval/PixelGlow"));
        }
        void OnDestroy() { if (ti) Destroy(ti); if (td) Destroy(td); if (glow) Destroy(glow); }
        void Build(float night)
        {
            var c = G.cam.focus + Vector3.ProjectOnPlane(G.cam.cam.transform.forward, Vector3.up).normalized * 150; org = new Vector2(Mathf.Floor(c.x / 32) * 32 - GN * CS / 2, Mathf.Floor(c.z / 32) * 32 - GN * CS / 2); use.Clear(); System.Array.Clear(idx, 0, idx.Length); System.Array.Clear(score, 0, score.Length); float sz = GN * CS;
            foreach (var l in all)
            {
                if (!l.always && night < .01f || l.power <= 0) continue; if (l.follow) l.p = l.follow.position; float x = l.p.x - org.x, z = l.p.z - org.y, r = l.range + (l.follow ? 3 : 0); if (x < -r || z < -r || x > sz + r || z > sz + r || use.Count >= Max - 1) continue; use.Add(l); int id = use.Count;
                int x0 = Mathf.Max(0, (int)((x - r) / CS)), x1 = Mathf.Min(GN - 1, (int)((x + r) / CS)), z0 = Mathf.Max(0, (int)((z - r) / CS)), z1 = Mathf.Min(GN - 1, (int)((z + r) / CS)); float br = l.col.r + l.col.g + l.col.b;
                for (int j = z0; j <= z1; j++) for (int i = x0; i <= x1; i++)
                    {
                        float dx = Mathf.Max(0, Mathf.Abs(x - (i + .5f) * CS) - CS * .5f), dz = Mathf.Max(0, Mathf.Abs(z - (j + .5f) * CS) - CS * .5f), q = 1 - (dx * dx + dz * dz) / (r * r); if (q <= 0) continue; q *= q * br; int o = (j * GN + i) * K, lo = o; for (int k = o; k < o + K; k++) { if (score[k] < score[lo]) lo = k; if (score[k] == 0) { lo = k; break; } } if (q > score[lo]) { score[lo] = q; idx[lo] = (ushort)id; }
                    }
            }
            ti.SetPixelData(idx, 0); ti.Apply(false); Shader.SetGlobalTexture("_LampIdx", ti); Shader.SetGlobalTexture("_LampDat", td); Shader.SetGlobalVector("_LampOrg", new Vector4(org.x, org.y, 1f / CS, GN));
        }
        void LateUpdate()
        {
            if (!G.cam) return; float night = G.sky ? G.sky.night : 0; if (Time.time > next) { next = Time.time + 0.3f; Build(night); }
            for (int i = 0; i < use.Count; i++)
            {
                var l = use[i]; if (l.follow) l.p = l.follow.position; float k = (l.always ? Mathf.Lerp(.56f,.94f,night) : night) * l.power * (0.92f + 0.08f * Mathf.Sin(Time.time * 9 + l.p.x) * Mathf.Sin(Time.time * 5.3f + l.p.z)); if(l.follow && !l.follow.gameObject.activeInHierarchy) k=0; dat[i + 1] = new Vector4(l.p.x, l.p.y, l.p.z, l.range); dat[Max + i + 1] = new Vector4(l.col.r * k, l.col.g * k, l.col.b * k, 0);
            }
            td.SetPixelData(dat, 0); td.Apply(false); if (use.Count > 0 && night > .02f) { gm.SetFloat("_Count", use.Count); gm.SetFloat("_Power", night * (1 + G.sky.overcast * .8f)); Graphics.DrawMesh(glow, Matrix4x4.identity, gm, G.LayerGrass, G.cam.cam, 0, null, false, false); }
        }
    }

    public class Chest { public int id; public Vector3 pos; public Transform lid; public bool open; public Lamps.Lamp lamp; }

    public static class WorldBuilder
    {
        class Built { public Mesh mesh, col, far; public SB sb; public Vector4 ext; }
        static Built Get(string key, System.Func<SB> make, bool collide = true)
        {
            if (!cache.TryGetValue(key, out var b) || !b.mesh)
            {
                var sb = Structures.FieldAsset(key) ?? make();
                var ext = Layout.Extent(sb);
                sb.mounts.Fit(sb, key);
                b = new Built { sb = sb, mesh = sb.Build(key), far = sb.distant?.Build(key + "_far"),
                    col = collide ? sb.Hull(key) : null, ext = ext };
                cache[key] = b;
            }
            return b;
        }
        static readonly Dictionary<string, Built> cache = new Dictionary<string, Built>();
        public static readonly List<Chest> Chests = new List<Chest>();
        public static readonly List<Vector3> Pens = new List<Vector3>();

        public static GameObject Place(string key, System.Func<SB> make, Vector3 pos, float yaw = 0, float scale = 1, bool collide = true, bool lamps = true)
        {
            var b = Get(key, make, collide); if (collide) { var lot = Layout.Make(key, b.ext, pos, yaw, scale); lot.flat = Flat(key); Layout.Add(lot); }
            var go = new GameObject(key); go.transform.SetParent(G.world, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); go.transform.localScale = Vector3.one * scale;
            b.sb.mounts.Ground(go.transform);
            FirePit.Support(go.transform,b.sb,key);
            var vis = go;
            vis.AddComponent<MeshFilter>().sharedMesh = b.mesh;
            var r = vis.AddComponent<MeshRenderer>(); r.sharedMaterial = G.mat;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            if (b.far)
            {
                var low = new GameObject("遠景"); low.transform.SetParent(go.transform,false);
                low.AddComponent<MeshFilter>().sharedMesh = b.far;
                var far = low.AddComponent<MeshRenderer>(); far.sharedMaterial = G.mat;
                far.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                far.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                var group = go.AddComponent<LODGroup>();
                group.SetLODs(new[]{ new LOD(.215f,new Renderer[]{r}), new LOD(.002f,new Renderer[]{far}) });
                group.RecalculateBounds();
            }
            Resting.Register(go.transform,b.sb.seats);
            Provinces.Register(go.transform,b.sb.stations);
            Doors.Register(go.transform,b.sb.doors);
            Cascade.Add(go.transform,b.sb.basins);
            if (b.col) go.AddComponent<MeshCollider>().sharedMesh = b.col;
            foreach (var fp in b.sb.fires) { var wp = go.transform.TransformPoint(new Vector3(fp.x, fp.y, fp.z)); if (fp.w * scale > .22f) Sfx.Fires.Add(wp); Flames.Add(wp, fp.w * scale); }
            if (lamps) foreach (var l in b.sb.lamps) G.lamps.Add(go.transform.TransformPoint(l.p), l.range * scale, l.col, l.always);
            return go;
        }

        static bool Flat(string k) { return k.StartsWith("island") || k.StartsWith("fence") || k == "c_square" || k == "circle" || k == "fort" || k == "nest" || k == "witch"; }
        static float Yaw(Vector3 from, Vector3 to) { return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg; }
        static Vector3 At(float x, float z, float up = 0) { return new Vector3(x, WorldMap.Height(x, z) + up, z); }

        /// 符合擺放規則才放；不行就回傳 false
        public static bool PlaceIf(string key, System.Func<SB> make, Vector3 pos, float yaw, float road, float pad, float slope, float scale = 1)
        {
            var b = Get(key, make); pos.y = WorldMap.Height(pos.x, pos.z); var l = Layout.Make(key, b.ext, pos, yaw, scale); if (!Layout.Ok(l, road, pad, slope)) return false;
            if(key.StartsWith("house")||key=="c_shed"||key=="postShed"){
                var rot=Quaternion.Euler(0,yaw,0);
                foreach(var d in b.sb.doors){
                    var a=pos+rot*d.at.t*scale;var f=rot*d.at.z.normalized;
                    float grade=WorldMap.Height(a.x,a.z)-a.y;
                    if(grade>.24f||grade<-.84f)return false;
                    pos.y+=Mathf.Clamp(grade+.09f,-.045f,.27f);
                    var step=a+f*(key.StartsWith("house")?1.68f:.51f);
                    if(!key.StartsWith("house") && pos.y+.16f-WorldMap.Height(step.x,step.z)>.39f)return false;
                }
            }
            Place(key, make, pos, yaw, scale); return true;
        }
        /// 從想要的位置開始往外找，找到第一個不壓路、不重疊的地方
        public static bool PlaceNear(string key, System.Func<SB> make, Vector3 pos, float yaw, float road = 5.8f, float pad = .5f, float slope = 1.2f, float reach = 22)
        {
            for (int i = 0; i < 160; i++) { float a = i * 2.39996f, q = reach * Mathf.Sqrt(i / 160f); if (PlaceIf(key, make, new Vector3(pos.x + Mathf.Cos(a) * q, 0, pos.z + Mathf.Sin(a) * q), yaw, road, pad, slope)) return true; } Debug.LogWarning("[中世紀] 找不到位置 " + key + " " + pos); return false;
        }
        public static void Village(Poi p, int count, int style, int seed, float r0, float r1, float gap) { Layout.Village(p, count, style, seed, r0, r1); }

        // Reserve buildings first. The outer wall encloses the whole town and is not a solid plot.
        static bool FitStreet(CityPlan.Item it,Vector3 center,ref Vector3 site)
        {
            var key=it.key;
            bool house=key.StartsWith("town"), shed=key=="c_shed", lamp=key=="lantern";
            if(!house && !shed && !lamp && !key.StartsWith("c_tree") && key!="cart" &&
               key!="c_crates" && key!="hay" && key!="c_garden" && key!="well")return true;
            var bounds=Get(key,it.make).ext;
            var origin=site;
            for(int i=0;i<=(house?320:shed?80:16);i++) {
                float a=i*2.399963f, range=(house?1.24f:.75f)*Mathf.Sqrt(i);
                var q=origin+new Vector3(Mathf.Cos(a)*range,0,Mathf.Sin(a)*range);
                var rx=q.x-center.x;var rz=q.z-center.z;
                if(i>0){
                    if(rx*rx+rz*rz>244*244||CityPlan.Dist(rx,rz)<(lamp?.22f:house?4.6f:1.6f))continue;
                    q.y=center.y+CityPlan.Height(rx,rz);
                    if(Mathf.Abs(q.y-origin.y)>.22f)continue;
                }
                if(!house&&Doors.BlocksEntry(q))continue;
                var lot=Layout.Make(key,bounds,q,it.yaw,it.scale);
                if(i>0 && house && Layout.RoadGap(lot)<.25f)continue;
                bool hit=false;
                foreach(var l in Layout.Lots){
                    if(l.key=="c_wall" || Mathf.Abs(l.x-lot.x)>l.hx+l.hz+lot.hx+lot.hz+1)continue;
                    if(!Layout.Clash(l,lot,house?.025f:.12f))continue;
                    hit=true;break;
                }
                if(hit)continue;
                site=q;it.x=rx;it.z=rz;it.y=q.y-center.y;return true;
            }
            if(house||shed) Debug.LogWarning("街區找不到空地 "+key+" "+site);
            return false;
        }

        public static IEnumerator Build(System.Action<float> progress)
        {
            PropSupport.Reset();
            FirePit.Reset();
            cache.Clear(); Chests.Clear(); Pens.Clear(); Layout.Reset();
            int n = 0;
            foreach (var p in WorldMap.Pois)
            {
                var c = p.Pos;
                switch (p.type)
                {
                    case PoiType.City:
                        { int cnt = 0; var city=CityPlan.Items();
                        // Site the sheds before loose objects while retaining the seeded order of the houses.
                        var ordered=System.Linq.Enumerable.OrderBy(city,it=>it.key=="c_shed"?1:
                            it.key=="lantern"||it.key.StartsWith("c_tree")||it.key=="c_garden"||it.key=="cart"||
                            it.key=="c_crates"||it.key=="hay"||it.key=="well"?2:0);
                        var placed=new List<CityPlan.Item>();
                        foreach (var it in ordered) {
                            var site=c+new Vector3(it.x,it.y,it.z);
                            if(!FitStreet(it,c,ref site))continue;
                            Place(it.key, it.make, site, it.yaw, it.scale, it.collide); placed.Add(it); if (++cnt % 24 == 0) yield return null; } CityPlan.Built=placed; }
                        break;
                    case PoiType.Village:
                        PlaceNear("well", Structures.Well, c + new Vector3(8, 0, 4), 0); PlaceNear("stall1", () => Structures.StallOnly(1), c + new Vector3(-9, 0, 8), 140); PlaceNear("stall2", () => Structures.StallOnly(2), c + new Vector3(12, 0, -8), -50); Village(p, 21, 0, 11, 17, 84, 13.5f);
                        Pen(At(p.x + 78, p.z - 66)); break;
                    case PoiType.Plains:
                        PlaceNear("well", Structures.Well, c + new Vector3(0, 0, 8), 0);
                        float[] wm = { -150, 60, 135, 120, 170, -90, -80, -160 };
                        for (int i = 0; i < 4; i++) { var q = Layout.Flat(p.x + wm[i * 2], p.z + wm[i * 2 + 1], 6, 9); q.y -= .2f; float yaw = 200 + i * 25; Place("mill", Structures.WindmillBody, q, yaw); var bl = Place("blades", Structures.WindmillBlades, q + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 11.8f, 5.0f), yaw, 1, false); bl.AddComponent<Spin>().speed = 16 + i * 4; }
                        Village(p, 26, 0, 12, 18, 102, 14); Pen(At(p.x - 30, p.z + 118)); break;
                    case PoiType.Port:
                        Place("quay", () => { var b = new SB(); b.BoxB(0, -11, 0, 196, 11.1f, 5, L.Brick, L.Cobble); return b; }, new Vector3(p.x, p.y, p.z - 47));
                        for (int i = 0; i < 4; i++)
                        {
                            float x = p.x - 66 + i * 44; Place("pier", () => Structures.Pier(46), new Vector3(x, p.y - 2.2f, p.z - 48), 180);
                            for (int s = 0; s < 6; s++) Place("step", () => { var b = new SB(); b.BoxB(0, -2, 0, 5, 2.4f, 0.8f, L.Brick, L.Cobble); return b; }, new Vector3(x, p.y - 0.4f - s * 0.4f, p.z - 49.8f - s * 0.75f));
                            if (i == 1) continue; int k = i; Place("ship" + k, () => Structures.Ship(k), new Vector3(x + 7.5f, 0.2f, p.z - 78), 180 + (i % 2) * 180).AddComponent<Bob>();
                        }
                        PlaceNear("stall3", () => Structures.StallOnly(3), c + new Vector3(-22, 0, -30), 10); PlaceNear("stall4", () => Structures.StallOnly(4), c + new Vector3(18, 0, -32), -10); PlaceNear("well", Structures.Well, c + new Vector3(8, 0, 0), 0); Village(p, 30, 1, 13, 18, 112, 14); break;
                    case PoiType.Lighthouse: Place("lighthouse", Structures.Lighthouse, c, Yaw(c, WorldMap.Get(PoiType.Port).Pos)); PlaceNear("house3_1", () => Structures.House(152, 3), c + new Vector3(18, 0, 10), 240); break;
                    case PoiType.Abbey: Place("abbey", Structures.Abbey, c, 60); break;
                    case PoiType.GreatTree: Place("greattree", Structures.GreatTree, c, 0); for(int i=0;i<6;i++){
                            float a=(i+.5f)*1.0471976f;
                            PlaceIf("groveBeacon",Structures.Lantern,At(p.x+Mathf.Sin(a)*35,p.z+Mathf.Cos(a)*35),a*57.3f,3,.4f,1.3f);
                        } break;
                    case PoiType.Post:
                        PlaceNear("postShed",Structures.Shed,c+new Vector3(-9,0,7),145,5.5f,1,.35f);
                        if(PlaceNear("wayPost",Structures.RestStop,c,0,5.1f,1,.26f)){
                            var lot=Layout.Lots[Layout.Lots.Count-1];
                            Provinces.postPoint=new Vector3(lot.x,lot.y,lot.z);
                        }
                        PlaceNear("courierCart",Structures.Cart,c+new Vector3(7,0,4),43,5.2f,1,.24f);break;
                    case PoiType.Spring:
                        Place("groveShrine",Structures.Shrine,c+Vector3.forward*5,180);
                        Place("groveWell",Structures.Well,c);
                        for(int i=-1;i<=1;i+=2) Place("rune",RuneStone,c+new Vector3(i*5,0,2),i*-55); break;
                    case PoiType.Vigil:
                        Place("signalTower",Structures.RuinTower,c+Vector3.forward*11);
                        Place("signalStone",RuneStone,c,180); break;
                    case PoiType.Fang:
                        Place("abandonedCart",Structures.BrokenCart,c,115);
                        Place("snag",Structures.DeadTree,c+new Vector3(5,0,4),34);break;
                    case PoiType.Cinder:
                        for(int i=0;i<6;i++){
                            float a=i*1.0472f;
                            Place(i%2==0?"emberStone":"snag",i%2==0?(System.Func<SB>)RuneStone:Structures.DeadTree,c+new Vector3(Mathf.Cos(a)*9,0,Mathf.Sin(a)*9),i*-60);
                        }
                        Place("ashShrine",Structures.Shrine,c+Vector3.forward*7,180);break;
                    case PoiType.Hollow:
                        Place("oathCrypt",Structures.Mausoleum,c+Vector3.forward*12,180);
                        for(int i=-1;i<=1;i+=2) for(int j=0;j<4;j++)Place("oathGrave",()=>Structures.Grave(1),c+new Vector3(i*8,0,1-j*3),90*i);break;
                    case PoiType.Hamlet: PlaceNear("well", Structures.Well, c + new Vector3(8, 0, -4), 0); Village(p, 11, 2, 14, 16, 58, 14); for (int i = 0; i < 6; i++) PlaceNear("logs", Logs, At(p.x - 20 + i * 9, p.z + 40 + i % 2 * 5), i * 37); break;
                    case PoiType.Circle: Place("circle", Structures.StoneCircle, c); break;
                    case PoiType.Mine: Place("mine", Structures.Mine, c + new Vector3(0, 0, 36), 180); Village(p, 10, 3, 15, 18, 66, 15); break;
                    case PoiType.Fort: Place("fort", Structures.Fort, c); break;
                    case PoiType.Nest: Place("nest", Structures.DragonNest, c); break;
                    case PoiType.Ruins: Place("temple", Structures.Temple, c + Vector3.up * 0.5f, 240); break;
                    case PoiType.Swamp: Place("witch", Structures.WitchHut, c, 330); break;
                    case PoiType.Colossus: Place("colossus", Structures.Colossus, c, 260); break;
                    case PoiType.DragonHill: for (int i = 0; i < 5; i++) { float a = i * 1.257f + 0.4f; PlaceIf("rune", RuneStone, At(p.x + Mathf.Cos(a) * 30, p.z + Mathf.Sin(a) * 30), -a * 57.3f, 5, .3f, 2); } break;
                    case PoiType.Sky:
                        Place("island0", () => Structures.Island(1, 58, true), c);
                        float[,] isl = { { 120, 18, 40, 30 }, { -105, -22, 70, 34 }, { -60, 30, -120, 26 }, { 70, -36, -115, 38 }, { 10, 58, 150, 22 } };
                        for (int i = 0; i < 5; i++) { int k = i; Place("island" + (k + 1), () => Structures.Island(k + 2, isl[k, 3], false), c + new Vector3(isl[k, 0], isl[k, 1], isl[k, 2]), i * 40); }
                        break;
                }
                Wayside.Poi(p, c); n++; progress(n / (float)WorldMap.Pois.Count * 0.9f);
                yield return null;
            }
            // 橋
            for (int i = 0; i < WorldMap.Bridges.Count; i++) { var br = WorldMap.Bridges[i]; int k = i; Place(br.kind == 1 ? "bridge" + i : "stonebridge" + i, () => Structures.Bridge(br, k), br.a, Yaw(br.a, br.b)); }
            // 路標
            foreach (var p in WorldMap.Pois)
            {
                if (p.type == PoiType.Sky || p.type == PoiType.Nest) continue;
                foreach (var l in WorldMap.RoadLines) { bool done = false; for (int i = 1; i + 1 < l.Count && !done; i++) { float d0 = Vector2.Distance(new Vector2(l[i].x, l[i].z), new Vector2(p.x, p.z)), d1 = Vector2.Distance(new Vector2(l[i + 1].x, l[i + 1].z), new Vector2(p.x, p.z)); if (d0 > p.r + 14 == d1 > p.r + 14 || l[i].y < 2) continue; var d = (l[i + 1] - l[i]).normalized; if (d1 > d0) d = -d; done = PlaceIf("sign", Structures.Sign, l[i] + new Vector3(d.z, 0, -d.x) * 7.2f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 5.2f, .4f, 1.2f) || PlaceIf("sign", Structures.Sign, l[i] - new Vector3(d.z, 0, -d.x) * 7.2f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 5.2f, .4f, 1.2f); } }
            }
            Wayside.Build(); yield return null; BuildChests();
            PropSupport.Report();
            FirePit.Audit();
            progress(1);
        }

        static SB RuneStone()
        {
            var b = new SB(); b.Taper(new Vector3(0, -1, 0), new Vector3(0, 3.6f, 0), 1.7f, 0.9f, 1.3f, 0.7f, L.Rock); b.solid = false; b.emis = 1;
            b.Face(new Vector3(-0.5f, 1.4f, 0.5f), new Vector3(-0.5f, 2.6f, 0.47f), new Vector3(0.5f, 2.6f, 0.47f), new Vector3(0.5f, 1.4f, 0.5f), new Vector3(0, 0, 1), L.Rune, true);
            b.Face(new Vector3(-0.5f, 1.4f, -0.5f), new Vector3(-0.5f, 2.6f, -0.47f), new Vector3(0.5f, 2.6f, -0.47f), new Vector3(0.5f, 1.4f, -0.5f), new Vector3(0, 0, -1), L.Rune, true); b.Lamp(0, 2, 1.5f, 10, 0.3f, 0.9f, 1.1f); return b;
        }
        public static SB Logs()
        {
            var b = new SB();
            for (int i = 0; i < 6; i++) { int row = i < 3 ? 0 : i < 5 ? 1 : 2; float x = (i < 3 ? i - 1 : i < 5 ? i - 3.5f : 0) * 0.88f; b.Push(Mat.T(x, 0.495f + row * 0.705f, -2) * Mat.RX(90)); b.Cyl(0, 0, 0, 0.46f, 0.44f, 4, 7, L.Bark, L.Plank); b.Pop(); }
            return b;
        }
        public static void Pen(Vector3 c)
        {
            Pens.Add(c);
            for (int s = 0; s < 4; s++) for (int i = 0; i < 6; i++)
                {
                    if (s == 0 && i == 2) continue;
                    var q = Quaternion.Euler(0, s * 90, 0) * new Vector3(-10 + i * 4, 0, 12); Place("fence", Structures.Fence, At(c.x + q.x, c.z + q.z), s * 90);
                }
        }

        static void BuildChests()
        {
            var chest = Structures.Chest(false);
            chest.mounts.Fit(chest,"chest");
            var body = chest.Build("chest"); var lid = Structures.Chest(true).Build("chestLid");
            var pts = new List<Vector3>(); var r = new Rng(2024);
            foreach (var p in WorldMap.Pois)
            {
                if (p.type >= PoiType.Willow) continue;
                if (p.type == PoiType.Sky) { pts.Add(p.Pos + new Vector3(26, 0.55f, 26)); pts.Add(p.Pos + new Vector3(10, 58.4f, 150) + new Vector3(4, 0, -3)); continue; }
                if (p.type == PoiType.City) { pts.Add(p.Pos + new Vector3(-17, CityPlan.HillH + 3.98f, CityPlan.HillZ + 18 + 6)); pts.Add(p.Pos + new Vector3(-176, .85f, -5)); pts.Add(p.Pos + new Vector3(44, CityPlan.HillH, CityPlan.HillZ + 34)); continue; }
                if (p.type == PoiType.Nest) { pts.Add(p.Pos + new Vector3(12, 0, -20)); pts.Add(p.Pos + new Vector3(-20, 0, 24)); continue; }
                if (p.type == PoiType.Ruins) { pts.Add(At(p.x + 40, p.z - 8)); continue; }
                float a = r.Next() * 6.28f, q = p.r * 0.82f; pts.Add(At(p.x + Mathf.Cos(a) * q, p.z + Mathf.Sin(a) * q));
            }
            for (int t = 0; t < 500 && pts.Count < 40; t++)
            {
                float x = r.Range(-2500, 2500), z = r.Range(-2400, 2400); float h = WorldMap.Height(x, z);
                if (h < 3 || WorldMap.Normal(x, z).y < 0.88f || WorldMap.ForestAt(x, z) < 0.2f) continue;
                pts.Add(At(x, z));
            }
            Camps.Build(pts); foreach (var p in WorldMap.Pois) if (p.type >= PoiType.Willow && p.type<=PoiType.Observatory) { for (int k = 0; k < 60; k++) { float a = r.Next() * 6.28f, q = p.r * r.Range(.55f, .95f); var v = At(p.x + Mathf.Cos(a) * q, p.z + Mathf.Sin(a) * q); if (v.y < 2 || WorldMap.RoadAt(v.x, v.z) > .1f || Physics.CheckSphere(v + Vector3.up * 1.3f, 1.1f, 1)) continue; pts.Add(v); break; } }
            for (int i = 0; i < pts.Count; i++)
            {
                var c = new Chest { id = i, pos = pts[i] }; Chests.Add(c);
                var go = new GameObject("寶箱 " + i); go.transform.SetParent(G.world, false); go.transform.SetPositionAndRotation(pts[i], Quaternion.Euler(0, i * 77, 0));
                chest.mounts.Ground(go.transform);
                go.AddComponent<MeshFilter>().sharedMesh = body; go.AddComponent<MeshRenderer>().sharedMaterial = G.mat;
                var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0,.29f,0); bc.size = new Vector3(.96f,.58f,.53f);
                var l = new GameObject("lid"); l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(0,.417f,-.26f);
                l.AddComponent<MeshFilter>().sharedMesh = lid; l.AddComponent<MeshRenderer>().sharedMaterial = G.mat; c.lid = l.transform;
                c.lamp = G.lamps.Add(pts[i] + Vector3.up * 1.2f, 7, new Color(1.1f, 0.85f, 0.35f), true);
                G.interacts.Add(new Interact { pos = () => c.pos, radius = 2.4f, label = () => c.open ? null : "打開寶箱", act = () => G.hud.OpenChest(c) });
            }
        }
    }
}
