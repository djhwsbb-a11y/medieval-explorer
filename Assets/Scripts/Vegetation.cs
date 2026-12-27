using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Medieval
{
    /// 樹木、岩石與草的大量繪製（GPU Instancing）
    public partial class Vegetation : MonoBehaviour
    {
        const int Kinds = 9, CN = 48; const float CS = 128;
        class Chunk { public Bounds b; public Matrix4x4[][] m = new Matrix4x4[Kinds][]; public List<Vector3> col = new List<Vector3>(); }
        Chunk[] chunks;
        Mesh[] near, mid, far, horizon; const int BN = 8, BS = CN / BN; class Block { public Bounds b; public List<Matrix4x4[]>[] m = new List<Matrix4x4[]>[Kinds]; } Block[] blocks;
        Mesh[] grassMesh;
        readonly Mesh[] meadow = new Mesh[3];
        readonly List<Matrix4x4>[] closeGrass = {new List<Matrix4x4>(),new List<Matrix4x4>(),new List<Matrix4x4>()};
        Material detailGrass;
        int patchX=int.MinValue, patchZ;
        static void Blossoms(SB b){
            var rng=new Rng(661);
            for(int j=0;j<3;j++){
                float angle=j*2.4f;
                var d=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var foot=d*rng.Range(.08f,.27f);
                var elbow=foot+Vector3.up*rng.Range(.27f,.46f)+d*.07f;
                var tip=elbow+Vector3.up*rng.Range(-.06f,.08f)+d*.084f;
                b.Tint(0x716046);
                b.Loft2(foot,elbow,.010f,.010f,.006f,.006f,L.Flat,4);
                b.Loft2(elbow,tip,.006f,.006f,.004f,.004f,L.Flat,4);
                Vector3 n=(Vector3.up*rng.Range(.19f,.86f)+d).normalized;
                Vector3 x=Vector3.Cross(d,n).normalized,z=Vector3.Cross(n,x);
                float size=rng.Range(.034f,.057f);
                // 一株只剩種莢，另外兩株保留不規則、向下捲的乾花瓣。
                for(int k=0;k<9;k++){
                    if(j==0 || rng.Next()<.32f)continue;
                    float a=k*Mathf.PI*2/9;
                    var r=x*Mathf.Cos(a)+z*Mathf.Sin(a);
                    var w=Vector3.Cross(r,n)*(.154f*size);
                    var c=tip+(r*.66f-n*.09f)*size;
                    b.Tint(j==1?0xab9060:0xa18c73);
                    b.Tri(tip,c-w,c+w,n,L.Flat);
                    b.Tri(c-w,c+w,tip+(r*rng.Range(.79f,1.1f)-n*.37f)*size,n,L.Flat);
                }
                b.Tint(0x66482e);b.Loft2(tip-n*.008f,tip+n*.012f,.024f,.024f,.016f,.016f,L.Flat,7);
            }
            b.White();
        }
        void MakeMeadow(){
            detailGrass=new Material(G.matGrass){name="近景草花"};
            detailGrass.SetFloat("_FadeEnd",23);
            for(int j=0;j<3;j++){
                var b=new SB{solid=false};
                b.Put("wld_grass"+j);
                if(j==2)Blossoms(b);
                for(int i=0;i<b.v.Count;i++){
                    var col=b.c[i];float t=Mathf.Clamp01(b.v[i].y/.4f);
                    byte v=(byte)(144+111*t);
                    b.c[i]=new Color32((byte)(v*col.r/255),(byte)(v*col.g/255),(byte)(v*col.b/255),(byte)(t*29));
                }
                meadow[j]=b.Build("草花"+j);
            }
        }
        void DrawMeadow(Vector3 cp,RenderParams rp){
            int x=Mathf.FloorToInt(cp.x*.25f),z=Mathf.FloorToInt(cp.z*.25f);
            if(x!=patchX||z!=patchZ){
                patchX=x;patchZ=z;
                foreach(var list in closeGrass)list.Clear();
                for(int v=-3;v<=3;v++)for(int u=-3;u<=3;u++){
                    var cell=Cell(gx+u,gz+v,GC,cache,1);
                    for(int k=0;k<=1;k++){
                        if(cell[k]==null)continue;
                        foreach(var at in cell[k]){
                            float dx=at.m03-(x*4+2),dz=at.m23-(z*4+2);
                            if(dx*dx+dz*dz>(k==1?26*26:11*11))continue;
                            int variant=Mathf.FloorToInt(at.m03*7+at.m23*13)&1;
                            closeGrass[k==1?2:variant].Add(at);
                        }
                    }
                }
            }
            rp.material=detailGrass;
            for(int i=0;i<3;i++)if(closeGrass[i].Count>0)
                Graphics.RenderMeshInstanced(rp,meadow[i],0,closeGrass[i],closeGrass[i].Count);
        }
        static readonly int[] GrassL = { L.Tuft, L.Flower, L.WheatTuft, L.Reed };
        public float treeDistance = 1150, horizonDistance = 4300;
        public int Count;

        // ---- 背景執行緒 ----
        public void Scatter()
        {
            chunks = new Chunk[CN * CN];
            int total = 0;
            Parallel.For(0, CN * CN, ci =>
            {
                var c = new Chunk(); chunks[ci] = c;
                float ox = ci % CN * CS - WorldMap.Half, oz = ci / CN * CS - WorldMap.Half;
                var r = new Rng(ci + 991);
                var ls = new List<Matrix4x4>[Kinds];
                for (int k = 0; k < Kinds; k++) ls[k] = new List<Matrix4x4>();
                float lo = 9999, hi = -9999; const int G = 16; float s = CS / G;
                for (int i = 0; i < G * G; i++)
                {
                    float x = ox + (i % G + r.Next()) * s, z = oz + (i / G + r.Next()) * s;
                    float f = WorldMap.ForestAt(x, z), p = r.Next(), q = r.Next(), sc = r.Next(), rot = r.Next() * 360;
                    int kind = -1; float scale = 1;
                    float h = WorldMap.Height(x, z);
                    // 平原上的小樹林與樹籬：讓開闊地也有層次
                    if (f < 0.25f && h > 3.2f) { float cp = Noise.Fbm(x / 74, z / 74, 3, 41), hd = Math.Abs(Noise.Fbm(x / 130, z / 130, 2, 57) - .5f); float add = Math.Max((cp - .60f) * 5f, hd < .012f ? .55f : 0); if (add > .02f && Free(x, z)) f = Math.Max(f, Math.Min(.62f, add)); else if (r.Next() < .020f && Free(x, z)) f = 1; }
                    if (p < f * 0.9f)
                    {
                        if (WorldMap.SwampMask(x, z) > 0.5f) kind = q < 0.75f ? 4 : 6;
                        else if (WorldMap.AutumnMask(x, z) > 0.5f) kind = q < 0.86f ? 2 : q < 0.94f ? 8 : 6;
                        else if (WorldMap.W0At(x, z).a > 70 || z > 1250) kind = q < 0.93f ? 5 : 1;
                        else if ((x - 640) * (x - 640) + (z - 380) * (z - 380) < 330 * 330) kind = q < 0.75f ? 3 : 0;
                        else if (WorldMap.WoodMask(x, z) > 0.5f) kind = q < 0.52f ? 0 : q < 0.84f ? 1 : q < 0.9f ? 8 : 6;
                        else if (h > 85 || z > 900) kind = q < 0.6f ? 1 : q < 0.9f ? 0 : 6;
                        else kind = q < 0.62f ? 0 : q < 0.86f ? 8 : q < 0.93f ? 1 : 6;
                        scale = kind == 6 ? 0.8f + sc * 0.9f : 0.95f + sc * sc * 0.95f;
                    }
                    else if (h > 1.2f && r.Next() < 0.006f + 0.05f * (WorldMap.W0At(x, z).b / 255f) && WorldMap.RoadAt(x, z) < 0.1f && !NearPoi(x, z)) { kind = 7; scale = 0.5f + sc * sc * 2.6f; }
                    else if (f > 0.004f && r.Next() < 0.012f && h > 3) { kind = 6; scale = 0.6f + sc * 0.8f; }
                    if (kind < 0) continue;
                    var m = Mat.T(x, h - 0.05f * scale, z) * Mat.RY(rot) * Mat.S(scale);
                    ls[kind].Add(m.ToUnity());
                    lo = Math.Min(lo, h); hi = Math.Max(hi, h + 12 * scale);
                    if (kind != 6) c.col.Add(new Vector3(x, z, kind == 7 ? 1.15f * scale : 0.42f * scale));
                }
                if (lo > hi) { chunks[ci] = null; return; }
                int n = 0;
                for (int k = 0; k < Kinds; k++) if (ls[k].Count > 0) { c.m[k] = ls[k].ToArray(); n += ls[k].Count; }
                System.Threading.Interlocked.Add(ref total, n);
                c.b = new Bounds(new Vector3(ox + CS / 2, (lo + hi) / 2, oz + CS / 2), new Vector3(CS + 14, hi - lo + 4, CS + 14));
            });
            Count = total; blocks = new Block[BN * BN];
            Parallel.For(0, BN * BN, bi =>
            {
                var bk = new Block(); bool any = false; for (int k = 0; k < Kinds; k++)
                {
                    if (k == 6 || k == 7) continue; var all = new List<Matrix4x4>(); for (int j = 0; j < BS; j++) for (int i = 0; i < BS; i++) { var c = chunks[(bi / BN * BS + j) * CN + bi % BN * BS + i]; if (c == null || c.m[k] == null) continue; all.AddRange(c.m[k]); if (any) bk.b.Encapsulate(c.b); else { bk.b = c.b; any = true; } }
                    if (all.Count > 0) { bk.m[k] = new List<Matrix4x4[]>(); for (int s = 0; s < all.Count; s += 1000) bk.m[k].Add(all.GetRange(s, Math.Min(1000, all.Count - s)).ToArray()); }
                }
                blocks[bi] = any ? bk : null;
            });
        }
        static bool Free(float x, float z)
        {
            if (WorldMap.RoadAt(x, z) > 0.03f || NearPoi(x, z)) return false; Color32 a = WorldMap.W0At(x, z), b = WorldMap.W1At(x, z); if (a.r > 60 || a.g > 50 || a.b > 80 || b.b > 60 || b.a > 40 || b.g > 90) return false;
            foreach (var s in WorldMap.Sites) { float dx = x - s.p.x, dz = z - s.p.z; if (dx * dx + dz * dz < 34 * 34) return false; } foreach (var c in WorldMap.Lairs) { float dx = x - c.x, dz = z - c.z; if (dx * dx + dz * dz < 26 * 26) return false; } foreach (var c in WorldMap.Camps) { float dx = x - c.x, dz = z - c.z; if (dx * dx + dz * dz < 40 * 40) return false; } return true;
        }
        static bool NearPoi(float x, float z)
        {
            foreach (var p in WorldMap.Pois) { if (p.type == PoiType.Sky) continue; float dx = x - p.x, dz = z - p.z; if (dx * dx + dz * dz < p.r * p.r) return true; }
            return false;
        }

        public void Init()
        {
            near = new Mesh[Kinds]; mid = new Mesh[Kinds]; far = new Mesh[Kinds];
            for (int i = 0; i < Kinds; i++) { near[i] = Trees.Make(i, 0).Build("tree" + i); mid[i] = Trees.Make(i, 1).Build("treeMid" + i); far[i] = Trees.Make(i, 2).Build("treeFar" + i); }
            horizon = new Mesh[Kinds]; for (int i = 0; i < Kinds; i++) if (i != 6 && i != 7) horizon[i] = Trees.Far(i).Build("treeHorizon" + i);
            MakeMeadow();StartBlades();
            grassMesh = new Mesh[GrassL.Length];
            for (int i = 0; i < grassMesh.Length; i++) grassMesh[i] = Structures.GrassClump(GrassL[i]).Build("grass" + i);
        }

        void LateUpdate()
        {
            if (!G.Ready || chunks == null) return;
            var cam = G.cam.cam.transform; var cp = cam.position; var cf = cam.forward;
            DrawTrees(cp, cf);
            if (cp.y - WorldMap.Height(cp.x, cp.z) < 130) DrawGrass(cp);
        }

        readonly bool[] asBlock = new bool[BN * BN];
        void DrawTrees(Vector3 cp, Vector3 cf)
        {
            // 遠方整區合併繪製，一路延伸到地平線
            for (int i = 0; i < blocks.Length; i++)
            {
                float hs = CS * BS * .5f, bx = i % BN * CS * BS - WorldMap.Half + hs, bz = i / BN * CS * BS - WorldMap.Half + hs, ddx = Mathf.Max(0, Mathf.Abs(cp.x - bx) - hs), ddz = Mathf.Max(0, Mathf.Abs(cp.z - bz) - hs), nd = Mathf.Sqrt(ddx * ddx + ddz * ddz); asBlock[i] = nd > 400; if (!asBlock[i] || nd > horizonDistance) continue; var bk = blocks[i]; if (bk == null || Vector3.Dot(bk.b.center - cp, cf) < -bk.b.extents.magnitude) continue;
                var rb = new RenderParams(G.mat) { worldBounds = bk.b, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = 0, lightProbeUsage = LightProbeUsage.Off }; for (int k = 0; k < Kinds; k++) if (bk.m[k] != null) foreach (var a in bk.m[k]) Graphics.RenderMeshInstanced(rb, horizon[k], 0, a);
            }
            int c0 = Mathf.FloorToInt((cp.x - treeDistance + WorldMap.Half) / CS), c1 = Mathf.FloorToInt((cp.x + treeDistance + WorldMap.Half) / CS);
            int d0 = Mathf.FloorToInt((cp.z - treeDistance + WorldMap.Half) / CS), d1 = Mathf.FloorToInt((cp.z + treeDistance + WorldMap.Half) / CS);
            for (int z = Mathf.Max(0, d0); z <= Mathf.Min(CN - 1, d1); z++)
                for (int x = Mathf.Max(0, c0); x <= Mathf.Min(CN - 1, c1); x++)
                {
                    var c = chunks[z * CN + x];
                    if (c == null) continue;
                    var dv = c.b.center - cp; float d = Mathf.Sqrt(dv.x * dv.x + dv.z * dv.z);
                    if (asBlock[z / BS * BN + x / BS]) continue;
                    if (Vector3.Dot(dv, cf) < -260) continue;
                    var ms = G.hud.save.videoPreset==4 ? (d<45?near:d<128?mid:d<295?far:horizon) :
                             d < 78 ? near : d < 188 ? mid : d < 455 ? far : horizon;
                    var rp = new RenderParams(G.mat) { worldBounds = c.b, shadowCastingMode = d < 220 ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = d < 220, layer = 0, lightProbeUsage = LightProbeUsage.Off };
                    for (int k = 0; k < Kinds; k++)
                    {
                        var m = c.m[k]; if (m == null) continue;
                        if (k >= 6 && k < 8 && d > 620) continue; if (!ms[k]) continue;
                        Graphics.RenderMeshInstanced(rp, ms[k], 0, m);
                    }
                }
        }

        /// 樹幹與岩石的圓形碰撞
        public Vector3 Push(Vector3 p, float radius)
        {
            for (int oz = -1; oz <= 1; oz += 2) for (int ox = -1; ox <= 1; ox += 2)
                {
                    int cx = Mathf.FloorToInt((p.x + ox * 3 + WorldMap.Half) / CS), cz = Mathf.FloorToInt((p.z + oz * 3 + WorldMap.Half) / CS);
                    if (cx < 0 || cz < 0 || cx >= CN || cz >= CN) continue;
                    var c = chunks[cz * CN + cx]; if (c == null) continue;
                    var l = c.col;
                    for (int i = 0; i < l.Count; i++)
                    {
                        float dx = p.x - l[i].x, dz = p.z - l[i].y, r = l[i].z + radius, d2 = dx * dx + dz * dz;
                        if (d2 >= r * r || d2 < 1e-6f) continue;
                        float d = Mathf.Sqrt(d2); p.x += dx / d * (r - d); p.z += dz / d * (r - d);
                    }
                }
            return p;
        }

        // ---- 中景的草叢：八十公尺外換成較大較疏的草，地面不會突然變平 ----
        const float FC = 24; const int FR = 9; readonly List<Matrix4x4>[] fbuf = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() }; readonly Dictionary<long, List<Matrix4x4>[]> fcache = new Dictionary<long, List<Matrix4x4>[]>(); int fx = int.MinValue, fz;

        // ---- 草 ----
        const float GC = 10; const int GR = 8;
        readonly Dictionary<long, List<Matrix4x4>[]> cache = new Dictionary<long, List<Matrix4x4>[]>();
        readonly List<Matrix4x4>[] buf = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        int gx = int.MinValue, gz;

        int lastGrass=-1;
        void DrawGrass(Vector3 cp)
        {
            int density=G.hud.save.grassMode;
            if(density==3)return;
            DrawBlades(cp,density);
            if(density!=lastGrass){gx=fx=int.MinValue;lastGrass=density;}
            int radius=density==2?4:density==1?6:GR;
            int cx = Mathf.FloorToInt(cp.x / GC), cz = Mathf.FloorToInt(cp.z / GC);
            if (cx != gx || cz != gz)
            {
                gx = cx; gz = cz;
                if (cache.Count > 1600) cache.Clear();
                foreach (var b in buf) b.Clear();
                for (int j = -GR; j <= GR; j++) for (int i = -GR; i <= GR; i++)
                    {
                        if (i * i + j * j > radius * radius + 2) continue;
                        var cell = Cell(cx + i, cz + j, GC, cache, 1);
                        for (int k = 0; k < 4; k++) if (cell[k] != null) buf[k].AddRange(cell[k]);
                    }
            }
            int ex = Mathf.FloorToInt(cp.x / FC), ez = Mathf.FloorToInt(cp.z / FC);
            if (density==0 && (ex != fx || ez != fz))
            {
                fx = ex; fz = ez; if (fcache.Count > 1400) fcache.Clear(); foreach (var b in fbuf) b.Clear();
                for (int j = -FR; j <= FR; j++) for (int i = -FR; i <= FR; i++) { int q = i * i + j * j; if (q > FR * FR + 2 || q < 7) continue; var cell = Cell(ex + i, ez + j, FC, fcache, 1.75f); for (int k = 0; k < 4; k++) if (cell[k] != null) fbuf[k].AddRange(cell[k]); }
            }
            var rf = new RenderParams(G.matGrassFar) { worldBounds = new Bounds(cp, new Vector3(480, 400, 480)), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = G.LayerGrass, lightProbeUsage = LightProbeUsage.Off };
            if(density==0)for (int k = 2; k < 4; k++) for (int s = 0; s < fbuf[k].Count; s += 1000) Graphics.RenderMeshInstanced(rf, grassMesh[k], 0, fbuf[k], Mathf.Min(1000, fbuf[k].Count - s), s);
            var rp = new RenderParams(G.matGrass) { worldBounds = new Bounds(cp, new Vector3(200, 300, 200)), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = G.LayerGrass, lightProbeUsage = LightProbeUsage.Off };
            if(density<2&&Mathf.Abs(cp.y-WorldMap.Height(cp.x,cp.z))<16)DrawMeadow(cp,rp);
            for (int k = 2; k < 4; k++)
                for (int s = 0; s < buf[k].Count; s += 1000)
                    Graphics.RenderMeshInstanced(rp, grassMesh[k], 0, buf[k], Mathf.Min(1000, buf[k].Count - s), s);
        }

        List<Matrix4x4>[] Cell(int cx, int cz, float GC, Dictionary<long, List<Matrix4x4>[]> cache, float big)
        {
            long key = ((long)cx << 32) ^ (uint)cz;
            if (cache.TryGetValue(key, out var o)) return o;
            o = new List<Matrix4x4>[4];
            var r = new Rng(cx * 7919 + cz * 104729);
            for (int i = 0; i < 49; i++)
            {
                float x = (cx + (i % 7 + r.Next()) / 7f) * GC, z = (cz + (i / 7 + r.Next()) / 7f) * GC;
                float a = r.Next(), rot = r.Next() * 360, sc = (0.62f + r.Next() * 0.55f) * big;
                float h = WorldMap.Height(x, z);
                if (h < 0.15f) continue;
                Color32 w0 = WorldMap.W0At(x, z), w1 = WorldMap.W1At(x, z);
                if (w0.r > 85 || w0.g > 90 || w0.b > 95 || w0.a > 70 || w1.a > 60) continue;
                int k;
                if (w1.b > 90) { if (a > .55f) continue; k = 2; }
                else if (w1.g > 80) { if (a > .21f) continue; k = h < 2 ? 3 : 0; }
                else if (h < 2.8f) { if (a > .17f) continue; k = 3; }
                else
                {
                    float meadow = Noise.Fbm(x / 60, z / 60, 2, 95);
                    if (WorldMap.ForestAt(x, z) > 0.3f && a > .16f) continue;
                    if (a > .06f + .43f*meadow) continue;
                    k = meadow > .56f && a < .073f ? 1 : 0;
                    if (w1.r > 90 && k == 0) { if (a > .13f) continue; k = 2; sc *= .55f; }
                }
                sc *= k<2 ? .8f : .74f;
                if (o[k] == null) o[k] = new List<Matrix4x4>();
                var n = WorldMap.Normal(x, z);
                if (n.y < 0.72f) continue;
                o[k].Add(Matrix4x4.TRS(new Vector3(x, h, z), Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, rot, 0), Vector3.one * sc));
            }
            cache[key] = o;
            return o;
        }
    }
}
