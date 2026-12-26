using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    public class PartDef { public string name; public int parent; public Vector3 pos; public MB mb; public Vector3 euler; }

    /// 由多個關節組成的模型定義
    public class RigDef
    {
        public float headRatio=1;
        public readonly List<PartDef> parts = new List<PartDef>(); public int fine = 1; public float scale = 1;
        public int Add(string name, int parent, float x, float y, float z, Action<MB> draw = null)
        {
            var mb = new MB { ts = 1f, fine = fine };
            if (draw != null) draw(mb);
            parts.Add(new PartDef { name = name, parent = parent, pos = new Vector3(x, y, z), mb = mb });
            return parts.Count - 1;
        }
        public int Id(string n) { for (int i = 0; i < parts.Count; i++) if (parts[i].name == n) return i; return -1; }
        Mesh[] cache; Mesh skinMesh, fpMesh; public Skin gen; public string[] genBones; Mesh genMesh; public Bounds genBounds = new Bounds(new Vector3(0, 0, -1.5f), new Vector3(16, 14, 26)); public readonly List<KeyValuePair<string, Skin>> plates = new List<KeyValuePair<string, Skin>>(); Mesh[] plateMesh; public Skin skin; public CloakDef cloak; public FaceDef face;
        public Rig Spawn(string name, Material mat, Transform parent = null)
        {
            if (cache == null || (cache.Length > 0 && !cache[0]))
            {
                cache = new Mesh[parts.Count];
                if (skin != null && !skinMesh)
                {
                    for (int i = 0; i < parts.Count; i++) { int bi = Array.IndexOf(Motion.Bones, parts[i].name); if (bi >= 0 && bi != Motion.Head && parts[i].mb.v.Count > 0) { skin.Rigid(parts[i].mb, bi); parts[i].mb = new MB(); } }
                    skinMesh = skin.mb.Build(name + "_身體"); skinMesh.boneWeights = skin.w.ToArray(); var bp = new Matrix4x4[Motion.N]; for (int i = 0; i < bp.Length; i++) bp[i] = Skin.BindOf(skin.m, i).inverse; skinMesh.bindposes = bp;
                }
                for (int i = 0; i < parts.Count; i++) if (parts[i].mb.v.Count > 0) cache[i] = parts[i].mb.Build(name + "_" + parts[i].name);
            }
            var rig = new Rig { root = new GameObject(name).transform };
            if (parent) rig.root.SetParent(parent, false);
            var tr = new Transform[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                var go = new GameObject(parts[i].name); tr[i] = go.transform;
                tr[i].SetParent(parts[i].parent < 0 ? rig.root : tr[parts[i].parent], false); tr[i].localPosition = parts[i].pos; tr[i].localRotation = Quaternion.Euler(parts[i].euler);
                if (cache[i]) { go.AddComponent<MeshFilter>().sharedMesh = cache[i]; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; rig.renderers.Add(r); }
                rig.t[parts[i].name] = tr[i]; rig.rest[parts[i].name] = parts[i].pos;
            }
            if (gen != null)
            {
                Vector3 At(int i) { var q = Vector3.zero; for (; i >= 0; i = parts[i].parent) q += parts[i].pos; return q; } int root0 = Id(genBones[0]); var bones = new Transform[genBones.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = tr[Id(genBones[i])];
                if (!genMesh) { genMesh = gen.mb.Build(name + "_外皮"); genMesh.boneWeights = gen.w.ToArray(); var bp = new Matrix4x4[genBones.Length]; for (int i = 0; i < bp.Length; i++) bp[i] = Matrix4x4.Translate(At(root0) - At(Id(genBones[i]))); genMesh.bindposes = bp; }
                var go = new GameObject("外皮"); go.transform.SetParent(rig.root, false); var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = genMesh; r.sharedMaterial = mat; r.bones = bones; r.rootBone = bones[0]; r.localBounds = genBounds; r.quality = SkinQuality.Bone4; rig.renderers.Add(r);
                // 可穿脫的鎧甲：與外皮共用骨架
                if (plateMesh == null || plateMesh.Length > 0 && !plateMesh[0]) { plateMesh = new Mesh[plates.Count]; for (int i = 0; i < plates.Count; i++) { plateMesh[i] = plates[i].Value.mb.Build(name + "_" + plates[i].Key); plateMesh[i].boneWeights = plates[i].Value.w.ToArray(); plateMesh[i].bindposes = genMesh.bindposes; } }
                for (int i = 0; i < plates.Count; i++) { var pg = new GameObject(plates[i].Key); pg.transform.SetParent(rig.root, false); var pr = pg.AddComponent<SkinnedMeshRenderer>(); pr.sharedMesh = plateMesh[i]; pr.sharedMaterial = mat; pr.bones = bones; pr.rootBone = bones[0]; pr.localBounds = genBounds; pr.quality = SkinQuality.Bone4; rig.renderers.Add(pr); rig.t[plates[i].Key] = pg.transform; rig.rest[plates[i].Key] = Vector3.zero; }
            }
            if (skin != null)
            {
                var go = new GameObject("身體"); go.transform.SetParent(rig.root, false); var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = skinMesh; r.sharedMaterial = mat; var bn = new Transform[Motion.N]; for (int i = 0; i < bn.Length; i++) bn[i] = rig.t[Motion.Bones[i]]; r.bones = bn; r.rootBone = rig.root; r.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(3.6f, 4.2f, 3.6f)); r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = false; rig.renderers.Add(r);
                if (skin.hero)
                {
                    if (!fpMesh) { fpMesh = skin.FirstPersonBody(out var fw).Build(name + "_第一人稱"); fpMesh.boneWeights = fw.ToArray(); fpMesh.bindposes = skinMesh.bindposes; }
                    var g2 = new GameObject("身體_第一人稱"); g2.transform.SetParent(rig.root, false); var r2 = g2.AddComponent<SkinnedMeshRenderer>(); r2.sharedMesh = fpMesh; r2.sharedMaterial = mat; r2.bones = bn; r2.rootBone = rig.root; r2.localBounds = r.localBounds; r2.quality = SkinQuality.Bone4; r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r2.enabled = false; rig.renderers.Add(r2); rig.bodyFull = r; rig.bodyFp = r2;
                }
            }
            if (headRatio!=1) rig.t["head"].localScale=Vector3.one*headRatio;
            if (face != null) rig.face = Face.Attach(rig, face, name);
            if (scale != 1) rig.root.localScale = Vector3.one * scale;
            if (cloak != null) Cloak.Attach(rig, cloak);
            return rig;
        }
    }

    public static partial class Models
    {
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Vector3[] P(params float[] a) { var o = new Vector3[a.Length / 3]; for (int i = 0; i < o.Length; i++) o[i] = new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]); return o; }
        static float[] F(params float[] a) { return a; }
        static int[] I(params int[] a) { return a; }
        static int Mix(int a, int b, float k) { int f(int s) { int x = a >> s & 255, y = b >> s & 255; return (int)(x + (y - x) * k) << s; } return f(16) | f(8) | f(0); }
        static readonly string[] LegN = { "FL", "FR", "BL", "BR" };

        static void Eye(MB b, float x, float y, float z, float r, int iris, bool glow = false)
        {
            int s = x < 0 ? -1 : 1; b.Tint(0x17120f); b.Blob(x, y, z, r * 0.55f, r, r * 1.15f, 1, 0, 1, L.Flat);
            if (glow) b.emis = 2; b.Tint(iris); b.Blob(x + s * r * 0.24f, y, z + r * 0.1f, r * 0.42f, r * 0.74f, r * 0.74f, 1, 0, 1, L.Flat); b.emis = 0;
            b.Tint(0x0c0a0c); b.Blob(x + s * r * 0.46f, y, z + r * 0.16f, r * 0.3f, r * 0.42f, r * 0.36f, 1, 0, 1, L.Flat);
            b.Tint(0xffffff); b.Box(x + s * r * 0.72f, y + r * 0.34f, z + r * 0.36f, r * 0.2f, r * 0.26f, r * 0.26f, L.Flat);
        }

        // ================= 馬 =================
        public static RigDef Horse(int coat, int mane, bool saddle)
        {
            var d = new RigDef { fine = 2, genBounds = new Bounds(new Vector3(0, 0, .1f), new Vector3(2.4f, 3.6f, 4.2f)) }; var B = HorseMesh.Body; var H = HorseMesh.H; bool pale = (coat >> 8 & 255) > 200, blaze = !pale && ((coat >> 4) * 7 + (coat & 255)) % 3 != 0; int low = Mix(coat, 0x181210, pale ? .42f : .74f), belly = Mix(coat, 0xe8d8c0, .16f), top = Mix(coat, 0x1c1412, .14f);
            float Hd(int i) { float w = 0; for (int j = 0; j < 3; j++) if (B.b[i, j] == 2) w += B.w[i, j]; return w; } float Lg(int i) { float w = 0; for (int j = 0; j < 3; j++) if (B.b[i, j] >= 3) w += B.w[i, j]; return w; }
            var sk = new Skin(B, 0); sk.paint = (i, t) =>
            {
                if (t != coat) return t; float ty = B.blush[i]; var p = B.p[i]; if (ty > .5f && ty < 1.5f) return Mix(0x2c2622, 0x5a4c40, .5f + .5f * Mathf.Sin(p.y * 260 + p.x * 40)); if (ty > 1.5f && ty < 2.5f) return 0x120c0c; if (ty > 2.5f) return Mix(coat, 0x2a1a18, .62f);
                float dap = Mathf.Sin(p.x * 31 + p.z * 23) * Mathf.Sin(p.y * 29 - p.z * 17 + 1.3f); int c = Mix(coat, B.n[i].y < 0 ? belly : top, Mathf.Clamp01(Mathf.Abs(B.n[i].y))); c = Mix(c, 0xffffff, Mathf.Max(0, dap) * .07f); c = Mix(c, low, Mathf.Clamp01(B.sock[i])); return blaze ? Mix(c, 0xf0ebe2, B.lips[i]) : c;
            };
            sk.Shell(i => 1, i => 0, L.Fur, coat, -1, -1, -1, 0, false, .60f); sk.paint = null;
            if (saddle)
            {
                // 鞍墊、肚帶、胸帶、籠頭全部貼著身體的曲面
                sk.Shell(i => B.p[i].y > .5f || Lg(i) > .6f ? -1 : Mathf.Min(Mathf.Min(B.p[i].z + .43f, .35f - B.p[i].z), B.p[i].y + .10f + .10f * Mathf.Cos((B.p[i].z + .04f) * 7)), i => .016f, L.Cloth, 0x9c2a38, -1, -1, 0xd8aa48, .030f);
                sk.skip = i => B.p[i].y > .12f || Lg(i) > .75f || B.p[i].z > .30f; sk.Shell(i => B.p[i].z - .123f, i => .024f, L.Leather, 0x4a2c1c, -1, -1, -1, 0, true, .42f, .064f);
                sk.skip = i => B.p[i].z < .22f || Lg(i) > .8f; sk.Shell(i => B.p[i].y - (.125f - .30f * (B.p[i].z - .24f) + .16f * (B.p[i].z - .24f) * (B.p[i].z - .24f)), i => .014f, L.Leather, 0x5c3420, -1, -1, -1, 0, true, .42f, .042f);
                sk.skip = i => Hd(i) < .45f; sk.Shell(i => H[i].z - .262f, i => .006f, L.Leather, 0x4a2c1c, -1, -1, -1, 0, true, .42f, .026f);
                sk.skip = i => Hd(i) < .45f || Mathf.Abs(H[i].x) < .028f || H[i].z > .355f || H[i].z < -.02f; sk.Shell(i => H[i].y - (-.004f - .175f * H[i].z + .055f * H[i].z * H[i].z - .0115f), i => .006f, L.Leather, 0x4a2c1c, -1, -1, -1, 0, true, .42f, .023f); sk.skip = i => Hd(i) < .45f || H[i].y < -.012f || H[i].y > .125f; sk.Shell(i => H[i].z + .030f + .32f * Mathf.Max(0, H[i].y), i => .0065f, L.Leather, 0x4a2c1c, -1, -1, -1, 0, true, .42f, .022f);
                sk.skip = i => Hd(i) < .45f || H[i].y < .015f || H[i].y > .135f; sk.Shell(i => H[i].z - .008f, i => .006f, L.Leather, 0x6e4028, -1, -1, -1, 0, true, .42f, .021f);
            }
            sk.skip = null; d.gen = sk; d.genBones = HorseMesh.Bones;
            // ── 馬鎧 ──
            int steel = 0x8c929c, steel2 = 0x767c86, gold = 0xc89a40; Skin Plate(string n, System.Action<Skin> f) { var q = new Skin(B, 0) { }; q.mb.fine = 1; f(q); d.plates.Add(new KeyValuePair<string, Skin>(n, q)); return q; }
            if (saddle)
            {
                float EyeD(int i) { float y = (H[i].y - .046f) / .032f, z = (H[i].z - .084f) / .048f; return (Mathf.Sqrt(y * y + z * z) - 1) * .036f; }
                Plate("hbH", q =>
                {
                    q.Shell(i => Hd(i) < .5f || H[i].y > .135f ? -1 : Mathf.Min(Mathf.Min(Mathf.Min(H[i].z + .035f, .415f - H[i].z), H[i].y - (.005f - .10f * H[i].z)), EyeD(i)), i => .013f + .014f * Mathf.Exp(-H[i].x * H[i].x / .00025f), L.Metal, steel, 2, -1, gold, .010f, true, .55f);
                    q.Shell(i => Hd(i) < .5f ? -1 : Mathf.Min(Mathf.Min(.115f - H[i].z, H[i].z + .070f), Mathf.Min(.020f - H[i].y, H[i].y + .165f)), i => .012f, L.Metal, steel2, 2, -1, gold, .010f, true, .55f);
                });
                Plate("hbN", q =>
                {
                    // 六節頸甲，像蝦殼一樣由上往下交疊
                    for (int j = 0; j < 6; j++) { float t0 = .06f + j * .118f, t1 = t0 + .150f; int jj = j; float T(int i) { var p = B.p[i]; return (p.y - .17f) * .85f + (p.z - .64f) * .53f; } float Cr(int i) { var p = B.p[i]; return (p.y - .17f) * -.53f + (p.z - .64f) * .85f; } q.Shell(i => Hd(i) > .55f || Lg(i) > .2f ? -1 : Mathf.Min(Mathf.Min(T(i) - t0, t1 - T(i)), .085f - jj * .010f - Cr(i) + .02f), i => { float u = (T(i) - t0) / .150f; return .012f + .016f * u; }, L.Metal, j % 2 == 0 ? steel : steel2, -1, -1, gold, .010f, true, .55f); }
                });
                Plate("hbC", q =>
                {
                    for (int j = 0; j < 3; j++) { float y1 = .16f - j * .15f, y0 = y1 - .20f; int jj = j; q.Shell(i => { var p = B.p[i]; if (p.z < .3f || Lg(i) > .72f) return -1; return Mathf.Min(Mathf.Min(p.y - y0, y1 - p.y + .10f * (.8f - p.z)), p.z - .43f - jj * .03f); }, i => { float u = (y1 - B.p[i].y) / .20f; return .020f + .018f * u + .012f * Mathf.Exp(-B.p[i].x * B.p[i].x / .0008f); }, L.Metal, j == 1 ? steel2 : steel, 0, -1, gold, .013f, true, .55f); }
                });
                Plate("hbF", q => { for (int j = 0; j < 2; j++) { float z0 = j == 0 ? -.40f : -.04f, z1 = j == 0 ? .0f : .37f; q.Shell(i => { var p = B.p[i]; if (Lg(i) > .5f || Mathf.Abs(p.x) < .1f) return -1; return Mathf.Min(Mathf.Min(p.z - z0, z1 - p.z), Mathf.Min(p.y + .27f, -.03f - p.y)); }, i => j == 0 ? .030f : .038f, L.Metal, j == 0 ? steel2 : steel, 0, -1, gold, .014f, true, .55f); } });
                Plate("hbR", q =>
                {
                    for (int j = 0; j < 3; j++) { float z1 = -.40f - j * .19f, z0 = z1 - .25f; int jj = j; q.Shell(i => { var p = B.p[i]; if (p.y > .5f) return -1; float tl = Mathf.Sqrt(p.x * p.x + (p.y - .20f) * (p.y - .20f) + (p.z + 1.0f) * (p.z + 1.0f)) - .10f; return Mathf.Min(Mathf.Min(j == 2 ? 1 : p.z - z0, z1 - p.z), Mathf.Min(p.y + .20f - .05f * jj, tl)); }, i => { float u = (z1 - B.p[i].z) / .25f; return .016f + .016f * Mathf.Clamp01(u) + .012f * Mathf.Exp(-B.p[i].x * B.p[i].x / .0008f) * (B.n[i].y > .5f ? 1 : 0); }, L.Metal, j == 1 ? steel2 : steel, 0, -1, gold, .014f, true, .55f); }
                });
            }
            int body = d.Add("body", -1, 0, 1.27f, 0, b =>
            {
                if (saddle)
                {
                    b.Tint(0x5c3420); b.Loft(P(0, .42f, -.34f, 0, .365f, -.22f, 0, .345f, -.02f, 0, .365f, .16f, 0, .44f, .25f), F(.38f, .42f, .36f, .28f, .15f), F(.10f, .13f, .13f, .13f, .16f), L.Leather, 10);
                    b.Tint(0x6e4028); for (int s = -1; s <= 1; s += 2) { b.Loft(P(s * .27f, .26f, -.02f, s * .350f, .04f, 0, s * .358f, -.14f, .01f), F(.05f, .05f, .04f), F(.40f, .34f, .26f), L.Leather, 6); b.Tint(0x3c2418); b.Box(s * .380f, -.26f, .06f, .025f, .26f, .05f, L.Leather); b.Tint(0xc8ccd4); b.Box(s * .385f, -.475f, .06f, .125f, .016f, .055f, L.Metal); b.Loft(P(s * .385f - .060f, -.475f, .06f, s * .385f - .058f, -.42f, .06f, s * .385f - .030f, -.365f, .06f, s * .385f, -.350f, .06f, s * .385f + .030f, -.365f, .06f, s * .385f + .058f, -.42f, .06f, s * .385f + .060f, -.475f, .06f), F(.016f, .016f, .016f, .018f, .016f, .016f, .016f), F(.024f, .022f, .020f, .020f, .020f, .022f, .024f), L.Metal, 6); b.Tint(0x6e4028); }
                }
            });
            if (saddle) d.Add("bags", body, 0, 0, 0, b => { for (int s = -1; s <= 1; s += 2) { b.Tint(0x6e4028); b.Loft(P(s * .27f, .20f, -.46f, s * .36f, .14f, -.46f, s * .38f, -.08f, -.45f), F(.08f, .14f, .13f), F(.22f, .25f, .23f), L.Leather, 6); } b.Tint(0xb49a6c); b.Push(Mat.T(-.30f, .41f, -.47f) * Mat.RZ(-90)); b.Cyl(0, 0, 0, .095f, .095f, .60f, 10, L.Cloth, L.Cloth); b.Pop(); });
            // 鬃毛：一束束貼著頸側垂下
            var np = V(0, .17f, .64f); int neck = d.Add("neck", body, np.x, np.y, np.z); d.Add("mane", neck, 0, 0, 0, b =>
            {
                b.fine = 1; var r = new Rng(3); Vector3[] cr = { V(0, .395f, .455f), V(0, .50f, .50f), V(0, .655f, .635f), V(0, .81f, .815f), V(0, .925f, .975f), V(0, .985f, 1.075f) }; Vector3 Crest(float k) { k *= cr.Length - 1.001f; int i = (int)k; return cr[i] + (cr[i + 1] - cr[i]) * (k - i); }
                b.Tint(Mix(mane, 0x000000, .12f)); b.Loft(new[] { Crest(0) - np, Crest(.2f) - np, Crest(.4f) - np, Crest(.6f) - np, Crest(.8f) - np, Crest(1) - np }, F(.016f, .030f, .034f, .034f, .030f, .018f), F(.030f, .052f, .056f, .054f, .050f, .034f), L.Fur, 6);
                for (int lay = 0; lay < 3; lay++) for (int i = 0; i < 28; i++)
                    {
                        float k = (i + r.Next() * .7f) / 28f; var c = Crest(k); float len = (.21f + .11f * (float)Math.Sin(k * 3.0f)) * (1 - lay * .20f) * (.82f + .36f * r.Next()), o = .012f + lay * .008f, wv = (r.Next() - .5f) * .035f; b.sway = 2; b.Tint(Mix(mane, r.Next() < .5f ? 0xffffff : 0x000000, r.Next() * .14f)); var q = new Vector3[6]; q[0] = V(0, c.y + .016f + lay * .004f, c.z) - np; float mx = 0;
                        for (int u = 1; u < 6; u++) { float t = u / 5f, y = c.y + .010f - len * t, z = c.z + .012f * t - .045f * t * t + wv * t; float hw = HorseMesh.Side(y, z); if (hw < .02f) hw = mx; mx = Mathf.Max(mx * .96f, Mathf.Min(hw, .05f + .30f * t)); q[u] = V(mx + o, y, z) - np; }
                        b.Loft(q, F(.010f, .014f, .014f, .012f, .008f, .002f), F(.034f, .044f, .042f, .035f, .023f, .003f), L.Fur, 4);
                    }
                b.sway = 0;
            });
            // 穿頸甲時改成修短、立起來的鬃毛
            if (saddle) d.Add("mane2", neck, 0, 0, 0, b =>
            {
                b.fine = 1; var r = new Rng(12); Vector3[] cr = { V(0, .43f, .455f), V(0, .52f, .505f), V(0, .665f, .635f), V(0, .82f, .81f), V(0, .93f, .97f), V(0, .985f, 1.07f) }; b.sway = 1;
                for (int i = 0; i < 52; i++) { float k = (i + r.Next() * .5f) / 52f * (cr.Length - 1.001f); int q = (int)k; var c = cr[q] + (cr[q + 1] - cr[q]) * (k - q) - np; var t = (cr[q + 1] - cr[q]).normalized; var u = V(0, t.z, -t.y); float h = .085f + .03f * r.Next(), x = (r.Next() - .5f) * .030f; b.Tint(Mix(mane, r.Next() < .5f ? 0xffffff : 0x000000, r.Next() * .16f)); b.Loft(new[] { c - u * .02f, c + u * h * .55f + V(x, 0, 0), c + u * h + V(x * 2, 0, 0) - t * .025f }, F(.024f, .026f, .004f), F(.034f, .036f, .008f), L.Fur, 5); }
                b.sway = 0;
            });
            var bit = V(.066f, -.243f, .232f); if (saddle) d.Add("slack", neck, 0, 0, 0, b => { b.Tint(0x5c3622); var hb = V(0, .702f, .445f); for (int s = -1; s <= 1; s += 2) b.Loft(new[] { hb + V(s * bit.x, bit.y, bit.z), V(s * .125f, .36f, .46f), V(s * .165f, .20f, .10f), V(s * .10f, .20f, -.24f) }, F(.018f, .018f, .018f, .018f), F(.018f, .018f, .018f, .018f), L.Leather, 5); });
            d.Add("head", neck, 0, .702f, .445f, b =>
            {
                b.Push(Mat.RX(37)); for (int s = -1; s <= 1; s += 2) { Eye(b, s * .0835f, .0465f, .084f, .0245f, 0x3a2414); if (saddle) { b.Tint(0xc8a050); b.Blob(s * .064f, -.056f, .332f, .008f, .020f, .020f, 1, 0, 1, L.Metal); b.Blob(s * .090f, .040f, .010f, .008f, .013f, .013f, 1, 0, 1, L.Metal); } }
                var fr = new Rng(8); b.fine = 1; b.sway = 2; for (int lay = 0; lay < 2; lay++) for (int i = 0; i < 11; i++) { float x = (i - 5) * .0095f, l = .8f + .4f * fr.Next(); b.Tint(Mix(mane, fr.Next() < .5f ? 0xffffff : 0x000000, fr.Next() * .13f)); b.Loft(P(x * .6f, .120f, -.085f, x * .9f, .140f + lay * .006f, -.030f, x * 1.2f, .128f + lay * .007f, .035f * l, x * 1.45f, .117f + lay * .006f, .085f * l, x * 1.6f + (fr.Next() - .5f) * .015f, .104f + lay * .003f, .150f * l), F(.014f, .017f, .015f, .011f, .002f), F(.012f, .013f, .012f, .009f, .002f), L.Fur, 5); }
                b.sway = 0; b.Pop();
            });
            for (int i = 0; i < 4; i++)
            {
                int s = i % 2 == 0 ? -1 : 1; bool back = i >= 2; int up = d.Add("up" + LegN[i], body, s * .185f, -.15f, back ? -.62f : .56f); int lo = d.Add("lo" + LegN[i], up, 0, -.52f, back ? -.08f : .01f);
                d.Add("ft" + LegN[i], lo, 0, -.43f, .01f, b => { var r = new Rng(20); b.fine = 1; for (int q = 0; q < 7; q++) { float a = (q - 3) * .42f; b.Tint(Mix(mane, 0x000000, r.Next() * .2f)); float sx = (float)Math.Sin(a), cz = -(float)Math.Cos(a); b.Loft(P(sx * .030f, .015f, cz * .034f - .012f, sx * .036f, -.030f, cz * .050f - .008f, sx * .030f, -.080f, cz * .044f + .006f), F(.018f, .016f, .003f), F(.018f, .016f, .003f), L.Fur, 5); } });
            }
            // 尾巴：三節，每節都是一把毛束
            void Tuft(MB b, float y0, float y1, float w0, float w1, float z0, float z1, int n, int seed, bool tip) { var r = new Rng(seed); b.fine = 1; b.Tint(Mix(mane, 0x000000, .22f)); b.Loft(P(0, y0, z0, 0, (y0 + y1) / 2, (z0 + z1) / 2, 0, y1 + (tip ? .10f : 0), z1), F(w0 * .8f, (w0 + w1) * .42f, tip ? .02f : w1 * .8f), F(w0 * .8f, (w0 + w1) * .40f, tip ? .02f : w1 * .75f), L.Fur, 7); for (int i = 0; i < n; i++) { float a = i * 2.39996f, q = .55f + .45f * r.Next(), sx = (float)Math.Cos(a) * q, sz = (float)Math.Sin(a) * q, l = tip ? .70f + .45f * r.Next() : 1.05f; b.sway = 2; b.Tint(Mix(mane, r.Next() < .5f ? 0xffffff : 0x000000, r.Next() * .16f)); float ym = y0 + (y1 - y0) * .5f * l, ye = y0 + (y1 - y0) * l; b.Loft(P(sx * w0 * .5f, y0 + .02f, z0 + sz * w0 * .5f, sx * (w0 + w1) * .27f, ym, (z0 + z1) / 2 + sz * (w0 + w1) * .25f, sx * w1 * (tip ? .30f : .5f), ye, z1 + sz * w1 * (tip ? .25f : .45f)), F(.030f, .040f, tip ? .004f : .036f), F(.030f, .040f, tip ? .004f : .036f), L.Fur, 5); } b.sway = 0; }
            int t0 = d.Add("tail", body, 0, .20f, -.98f, b => { b.Tint(Mix(mane, 0x000000, .1f)); b.Loft(P(0, .02f, .05f, 0, .005f, -.05f, 0, -.06f, -.11f), F(.085f, .080f, .07f), F(.075f, .075f, .07f), L.Fur, 8); Tuft(b, -.005f, -.25f, .085f, .150f, -.055f, -.135f, 16, 4, false); });
            int t1 = d.Add("tail2", t0, 0, -.22f, -.135f, b => Tuft(b, .02f, -.32f, .150f, .165f, 0, -.02f, 18, 5, false));
            d.Add("tail3", t1, 0, -.30f, -.02f, b => Tuft(b, .03f, -.40f, .165f, .10f, 0, .02f, 20, 6, true));
            return d;
        }
        /// 穿脫馬鎧：面、頸、胸、側、臀
        public static void Barding(Rig r, bool h, bool n, bool c, bool f, bool b) { r.Active("hbH", h); r.Active("hbN", n); r.Active("mane", !n); r.Active("mane2", n); r.Active("hbC", c); r.Active("hbF", f); r.Active("hbR", b); r.Active("bags", !b); }

        // ================= 龍 =================
        public const int NeckN = 5, TailN = 8;
        /// 雙足飛龍：一整塊蒙皮的身體，頭與下顎分開；翅膀在地上當前肢
        public static RigDef Dragon(int main, int belly, int wing, int horn)
        {
            var d = new RigDef { fine = 2 }; int dark = Mix(main, 0x0c080a, .62f), deep = Mix(main, 0x0c080a, .30f); var B = DragonMesh.Body; var bs = new Skin(B, 0); int iron = 0x35302e, gold = 0xb88a3c;
            // 上色：背深腹淺、斑紋、角與爪
            System.Func<BodyMesh, System.Func<int, int, int>> Paint = m => (i, t) => { if (t != main) return t; float h = m.blush[i]; if (h >= 3.5f) return Mix(0x6a2028, 0x2a0c10, Skin.S(.6f, .1f, m.ao[i])); if (h >= 2.5f) return Mix(0xb8a880, 0xf2ead2, Skin.S(.5f, 1, m.ao[i])); if (h >= .9f) return Mix(Mix(horn, 0x000000, .45f), Mix(horn, 0xe8dcc8, .42f), Skin.S(.15f, 1, h - 1)); int c = Mix(main, belly, m.lips[i]); return Mix(c, dark, Mathf.Clamp01(m.sock[i]) * .85f); };
            bs.paint = Paint(B); bs.Shell(i => 1, i => 0, L.Scale, main, -1, -1, -1, 0, false, .62f); bs.paint = null; for (int i = 0; i < bs.mb.uv.Count; i++) { var u = bs.mb.uv[i]; bs.mb.uv[i] = new Vector4(u.x * 1.5f, u.y * 1.5f, u.z, u.w); }
            // 鞍布與肚帶貼著身體
            float Bk(int i) { return B.blush[i] > .5f || Mathf.Abs(B.p[i].x) > 1.25f && B.p[i].y > .5f ? -1 : 1; } float Ang(int i) { var p = B.p[i]; return Mathf.Atan2(Mathf.Abs(p.x), p.y - DragonMesh.Cy(p.z)) * Mathf.Rad2Deg; }
            bs.Shell(i => Bk(i) < 0 ? -1 : Mathf.Min(Mathf.Min(B.p[i].z - .20f, 1.46f - B.p[i].z), (88 - Ang(i)) * .018f), i => .035f, L.Cloth, 0x8a2430, 0, -1, 0xc89a40, .07f); bs.Shell(i => Bk(i) < 0 ? -1 : Mathf.Min(B.p[i].z - .72f, .92f - B.p[i].z), i => .055f, L.Leather, 0x4a2c1c, 0);
            d.gen = bs; d.genBones = DragonMesh.Bones;
            int body = d.Add("body", -1, 0, 2.75f, 0, b => { b.Tint(0x6a3c24); b.Loft(P(0, 1.46f, .30f, 0, 1.33f, .50f, 0, 1.29f, .85f, 0, 1.35f, 1.18f, 0, 1.52f, 1.36f), F(.95f, 1.05f, .92f, .75f, .36f), F(.30f, .34f, .34f, .34f, .38f), L.Leather, 12); });
            // 胸甲：三層交疊
            void Armor(string name, int parent, Vector3 at, System.Action<Skin> f, BodyMesh m) { d.Add(name, parent, 0, 0, 0, b => { b.fine = 1; var q = new Skin(m, 0, b); f(q); for (int i = 0; i < b.v.Count; i++) b.v[i] -= at; }); }
            Armor("armC", body, Vector3.zero, q =>
            {
                for (int j = 0; j < 3; j++) { float z0 = .50f + j * .60f, z1 = z0 + .74f, o = .07f + .03f * j; q.Shell(i => Bk(i) < 0 ? -1 : Mathf.Min(Mathf.Min(B.p[i].z - z0, z1 - B.p[i].z), Mathf.Min((Ang(i) - (j == 2 ? 62 : 82)) * .020f, (1.22f - Mathf.Abs(B.p[i].x)))), i => { float u = (B.p[i].z - z0) / .74f, kl = Mathf.Exp(-B.p[i].x * B.p[i].x / .02f) * (Ang(i) > 120 ? .05f : 0); return o * .72f + .060f * (1 - u) + kl; }, L.Metal, j == 1 ? Mix(iron, 0xffffff, .10f) : iron, 0, -1, gold, .055f, true, .55f); }
            }, B);
            // 頸甲：每節兩片，像蝦殼一樣交疊
            int p0 = body; for (int i = 0; i < NeckN; i++)
            {
                p0 = d.Add("neck" + i, p0, 0, i == 0 ? .62f : 0, i == 0 ? 2.35f : .92f); int ii = i; float zb = 2.35f + .92f * i; Armor("armN" + i, p0, V(0, .62f, zb), q => { for (int j = 0; j < 2; j++) { float z0 = zb + .02f + j * .46f, z1 = z0 + .56f; q.Shell(k => B.blush[k] > .5f ? -1 : Mathf.Min(Mathf.Min(B.p[k].z - z0, z1 - B.p[k].z), (112 - Ang(k)) * .011f), k => { float u = (B.p[k].z - z0) / .56f; return .030f + .055f * (1 - u) + (Ang(k) < 14 ? .03f : 0); }, L.Metal, j == 0 ? iron : Mix(iron, 0xffffff, .10f), 0, -1, gold, .040f, true, .55f); } }, B);
            }
            // 身甲、尾甲、翼甲、腿甲：貼著外皮並跟著骨架彎曲
            void Suit(string n, System.Action<Skin> f) { var q = new Skin(B, 0); q.mb.fine = 1; f(q); d.plates.Add(new KeyValuePair<string, Skin>(n, q)); }
            float Bw(int i, int a, int b2) { float w = 0; for (int j = 0; j < 3; j++) if (B.b[i, j] >= a && B.b[i, j] <= b2) w += B.w[i, j]; return w; } int iron2 = Mix(iron, 0xffffff, .10f); float Ridge(int i) { return B.n[i].y > .4f ? Mathf.Exp(-B.p[i].x * B.p[i].x / .012f) * .05f : 0; }
            Suit("armB", q => { for (int j = 0; j < 6; j++) { float z1 = .24f - j * .47f, z0 = z1 - .62f; int jj = j; q.Shell(i => { var p = B.p[i]; if (B.blush[i] > .5f || Bw(i, 21, 26) > .5f) return -1; return Mathf.Min(Mathf.Min(p.z - z0, z1 - p.z), Mathf.Min((104 - Ang(i)) * .016f, .62f - Bw(i, 15, 20))); }, i => { float u = (z1 - B.p[i].z) / .62f; return .035f + .060f * Mathf.Clamp01(u) + Ridge(i); }, L.Metal, j % 2 == 0 ? iron : iron2, -1, -1, gold, .050f, true, .55f); } });
            Suit("armT", q => { float z = -2.62f; for (int j = 0; j < 22; j++) { float ln = Mathf.Lerp(.66f, .42f, j / 21f), z1 = z, z0 = z1 - ln, sc = Mathf.Lerp(1, .26f, j / 21f); z -= ln * .76f; q.Shell(i => { var p = B.p[i]; if (B.blush[i] > .5f || p.z > -2.4f) return -1; return Mathf.Min(Mathf.Min(p.z - z0, z1 - p.z), (118 - Ang(i)) * .010f * sc); }, i => { float u = (z1 - B.p[i].z) / ln; return (.025f + .055f * Mathf.Clamp01(u) + Ridge(i)) * sc; }, L.Metal, j % 2 == 0 ? iron : iron2, -1, -1, gold, .040f * sc, true, .55f); } });
            Suit("armW", q =>
            {
                float Ax(int i) { return Mathf.Abs(B.p[i].x); } float Fc(int i) { return Mathf.Max(B.n[i].z + .72f, Mathf.Abs(B.n[i].y) - .45f) * .22f; }
                for (int j = 0; j < 2; j++) { float x0 = 1.12f + j * .62f, x1 = x0 + .82f; q.Shell(i => B.blush[i] > .5f || B.p[i].y < .3f ? -1 : Mathf.Min(Mathf.Min(Ax(i) - x0, x1 - Ax(i)), Fc(i)), i => .035f + .050f * (1 - Mathf.Clamp01((Ax(i) - x0) / .82f)), L.Metal, j == 0 ? iron : iron2, -1, -1, gold, .040f, true, .55f); }
                for (int j = 0; j < 4; j++) { float x0 = 3.05f + j * .57f, x1 = x0 + .72f; q.Shell(i => B.blush[i] > .5f || B.p[i].y < .3f ? -1 : Mathf.Min(Mathf.Min(Ax(i) - x0, x1 - Ax(i)), Fc(i)), i => .028f + .042f * (1 - Mathf.Clamp01((Ax(i) - x0) / .72f)), L.Metal, j % 2 == 0 ? iron : iron2, -1, -1, gold, .034f, true, .55f); }
                float Sp(int i, float x, float rr) { float a = Ax(i) - x, b1 = B.p[i].y - 1.0f, c = B.p[i].z - 1.30f; return rr - Mathf.Sqrt(a * a + b1 * b1 * .6f + c * c * .6f); }
                q.Shell(i => B.blush[i] > .5f || B.p[i].y < .3f || B.n[i].z < -.2f ? -1 : Sp(i, 2.84f, .34f), i => .075f + .10f * Mathf.Max(0, Sp(i, 2.84f, .34f)), L.Metal, iron2, -1, -1, gold, .040f, true, .55f); q.Shell(i => B.blush[i] > .5f || B.p[i].y < .3f || B.n[i].z < -.2f ? -1 : Sp(i, 5.52f, .27f), i => .055f + .08f * Mathf.Max(0, Sp(i, 5.52f, .27f)), L.Metal, iron2, -1, -1, gold, .032f, true, .55f);
            });
            Suit("armL", q =>
            {
                float Side(int i) { return Mathf.Max(B.n[i].x * Mathf.Sign(B.p[i].x), B.n[i].z * .9f); } bool Leg(int i) { return B.blush[i] < .5f && Bw(i, 15, 20) > .24f; }
                for (int j = 0; j < 4; j++) { float y1 = .46f - j * .36f, y0 = y1 - .50f; q.Shell(i => !Leg(i) ? -1 : Mathf.Min(Mathf.Min(B.p[i].y - y0, y1 - B.p[i].y), Mathf.Min((Side(i) + .10f) * .30f, Bw(i, 15, 20) - .24f)), i => .040f + .060f * Mathf.Clamp01((y1 - B.p[i].y) / .50f), L.Metal, j % 2 == 0 ? iron2 : iron, -1, -1, gold, .042f, true, .55f); }
                float Kn(int i) { float a = Mathf.Abs(B.p[i].x) - .95f, b1 = B.p[i].y + 1.28f, c = B.p[i].z + 1.30f; return .30f - Mathf.Sqrt(a * a * .7f + b1 * b1 + c * c * .5f); } q.Shell(i => !Leg(i) || B.n[i].z < -.1f ? -1 : Kn(i), i => .060f + .16f * Mathf.Max(0, Kn(i)), L.Metal, iron, -1, -1, gold, .036f, true, .55f);
                for (int j = 0; j < 2; j++) { float y1 = -1.42f - j * .36f, y0 = y1 - .48f; q.Shell(i => !Leg(i) ? -1 : Mathf.Min(Mathf.Min(B.p[i].y - y0, y1 - B.p[i].y), (B.n[i].z + .88f) * .22f), i => .030f + .035f * Mathf.Clamp01((y1 - B.p[i].y) / .48f), L.Metal, j == 0 ? iron2 : iron, -1, -1, gold, .034f, true, .55f); }
                for (int j = 0; j < 2; j++) { float z0 = -1.90f + j * .24f; q.Shell(i => !Leg(i) || B.n[i].y < .15f || B.p[i].y > -2.20f ? -1 : Mathf.Min(B.p[i].z - z0, z0 + .34f - B.p[i].z), i => .024f + .02f * j, L.Metal, j == 0 ? iron : iron2, -1, -1, gold, .028f, true, .55f); }
            });
            var H = DragonMesh.Head; var JW = DragonMesh.Jaw;
            int head = d.Add("head", p0, 0, 0, .95f, b =>
            {
                b.fine = 1; var q = new Skin(H, 0, b); q.paint = Paint(H); q.Shell(i => 1, i => 0, L.Scale, main, -1, -1, -1, 0, false, .62f); q.paint = null; for (int i = 0; i < b.uv.Count; i++) { var u = b.uv[i]; b.uv[i] = new Vector4(u.x * 2.4f, u.y * 2.4f, u.z, u.w); }
                for (int s = -1; s <= 1; s += 2) { b.emis = 2; b.Tint(0xd8860e); b.Blob(s * .400f, .262f, .605f, .066f, .072f, .080f, 2, 0, 1, L.Flat); b.Tint(0xffc83c); b.Blob(s * .416f, .262f, .615f, .056f, .054f, .056f, 2, 0, 1, L.Flat); b.emis = 0; b.Tint(0x080406); b.Blob(s * .432f, .262f, .622f, .043f, .058f, .012f, 2, 0, 1, L.Flat); }
            });
            d.Add("bridle", head, 0, 0, 0, b => { b.fine = 1; var q = new Skin(H, 0, b); float Sk(int i) { return H.blush[i] > .5f ? -1 : 1; } q.Shell(i => Sk(i) < 0 ? -1 : Mathf.Min(H.p[i].z - 1.06f, 1.17f - H.p[i].z), i => .014f, L.Leather, 0x5c3622); q.Shell(i => Sk(i) < 0 ? -1 : Mathf.Min(H.p[i].z + .10f, .02f - H.p[i].z), i => .016f, L.Leather, 0x5c3622); b.fine = 3; for (int s = -1; s <= 1; s += 2) { b.Tint(0x5c3622); b.Loft(P(s * .56f, .02f, -.02f, s * .53f, -.02f, .42f, s * .40f, -.04f, .80f, s * .325f, -.05f, 1.10f), F(.030f, .030f, .028f, .028f), F(.075f, .075f, .070f, .070f), L.Leather, 6); b.Tint(gold); b.Loft(P(s * .335f, -.09f, 1.03f, s * .345f, -.09f, 1.11f, s * .335f, -.09f, 1.19f), F(.05f, .05f, .05f), F(.13f, .17f, .13f), L.Metal, 10); } });
            // 頭甲：額板、鼻樑脊、頰板
            Armor("armH", head, Vector3.zero, q =>
            {
                var b = q.mb; float Eye(int i) { var p = H.p[i]; float y = (p.y - .25f) / .11f, z = (p.z - .60f) / .20f; return (Mathf.Sqrt(y * y + z * z) - 1) * .11f; } float Sk(int i) { return H.blush[i] > .5f ? -1 : 1; }
                q.Shell(i => Sk(i) < 0 ? -1 : Mathf.Min(Mathf.Min(H.p[i].z + .02f, 1.60f - H.p[i].z), Mathf.Min(H.n[i].y - .15f, .34f - .10f * H.p[i].z - Mathf.Abs(H.p[i].x)) * (H.p[i].y > .12f ? 1 : -1)), i => .026f + .020f * Mathf.Exp(-H.p[i].x * H.p[i].x / .004f), L.Metal, iron, -1, -1, gold, .030f, true, .55f);
                q.Shell(i => Sk(i) < 0 ? -1 : Mathf.Min(Mathf.Min(Mathf.Min(H.p[i].z + .06f, .92f - H.p[i].z), Mathf.Min(H.p[i].y + .13f, .20f - H.p[i].y)), Mathf.Min(Eye(i), Mathf.Abs(H.p[i].x) - .26f)), i => .024f, L.Metal, Mix(iron, 0xffffff, .10f), -1, -1, gold, .026f, true, .55f);
                b.fine = 2; b.Tint(gold); for (int i = 0; i < 4; i++) { float z = .30f + i * .30f, l = .20f - i * .025f, y = .50f - i * .085f; b.Loft(P(0, y - .05f, z, 0, y + l * .6f, z - .05f, 0, y + l, z - .16f), F(.05f, .035f, .004f), F(.12f, .07f, .004f), L.Metal, 6); }
            }, H);
            d.Add("jaw", head, 0, -.14f, .18f, b =>
            {
                b.fine = 1; var q = new Skin(JW, 0, b); q.paint = Paint(JW); q.Shell(i => 1, i => 0, L.Scale, main, -1, -1, -1, 0, false, .62f); q.paint = null; for (int i = 0; i < b.uv.Count; i++) { var u = b.uv[i]; b.uv[i] = new Vector4(u.x * 2.4f, u.y * 2.4f, u.z, u.w); }
                b.fine = 3; b.Tint(0x9a3440); b.Loft(P(0, -.06f, .25f, 0, -.035f, .75f, 0, -.03f, 1.20f, 0, .01f, 1.52f), F(.20f, .19f, .14f, .03f), F(.07f, .07f, .05f, .02f), L.Flat, 8);
            });
            p0 = body; for (int i = 0; i < TailN; i++) p0 = d.Add("tail" + i, p0, 0, i == 0 ? .02f : 0, i == 0 ? -2.6f : -1.12f);
            for (int i = 0; i < 4; i++) { int s = i % 2 == 0 ? -1 : 1; bool back = i >= 2; int up = d.Add("up" + LegN[i], body, s * (back ? .80f : 1.75f), back ? -.25f : -.30f, back ? -1.75f : 1.55f); int lo = d.Add("lo" + LegN[i], up, s * .15f, -1.06f, back ? .20f : -.12f); d.Add("ft" + LegN[i], lo, 0, -.98f, back ? -.30f : .08f); }
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1; string q = i == 0 ? "L" : "R"; const float A1 = 1.95f, A2 = 2.75f; int hu = d.Add("wing" + q, body, s * .88f, 1.0f, 1.25f); int fo = d.Add("elb" + q, hu, s * A1, 0, 0); int ha = d.Add("hand" + q, fo, s * A2, 0, 0);
                for (int k = 0; k < 4; k++) { float ln = WingMesh.Len[k], r0 = .20f - k * .018f; int fa = d.Add("fa" + k + q, ha, 0, 0, 0, b => { b.Tint(deep); b.Loft(P(0, 0, 0, s * ln * .10f, .02f, 0, s * ln * .30f, .03f, 0, s * ln * .55f, 0, 0), F(r0, r0 * .80f, r0 * .62f, r0 * .66f), F(r0, r0 * .84f, r0 * .62f, r0 * .66f), L.Scale, 7); }); d.Add("fb" + k + q, fa, s * ln * .55f, 0, 0, b => { b.Tint(deep); b.Blob(0, 0, 0, r0 * .44f, r0 * .44f, r0 * .44f, 2, 0, 1, L.Scale); b.Loft(P(0, 0, 0, s * ln * .12f, .02f, 0, s * ln * .28f, .02f, 0, s * ln * .45f, 0, 0), F(r0 * .60f, r0 * .46f, r0 * .32f, .014f), F(r0 * .60f, r0 * .46f, r0 * .32f, .014f), L.Scale, 6); b.Tint(Mix(horn, 0xffffff, .2f)); b.Loft(P(s * ln * .43f, 0, 0, s * ln * .47f, -.01f, -.05f, s * ln * .49f, -.04f, -.14f), F(.045f, .03f, .003f), F(.045f, .03f, .003f), L.Flat, 5); }); }
            }
            return d;
        }

        // ================= 四足動物 0 羊 1 牛 2 鹿 3 狐狸 4 狼 5 雪狼 =================
        public static RigDef Animal(int kind)
        {
            var d = new RigDef(); bool dog = kind >= 3; int coat = kind == 0 ? 0xf0eadc : kind == 1 ? 0xf2ece2 : kind == 2 ? 0xa56e3c : kind == 3 ? 0xd46a28 : kind == 4 ? 0x6a665e : 0xe6eaf0, under = kind == 2 ? 0xf0e0c4 : kind == 3 ? 0xf6ece0 : kind == 4 ? 0xb8b0a0 : kind == 5 ? 0xffffff : Mix(coat, 0xffffff, .2f), dark = kind == 0 ? 0x3a3432 : kind == 3 ? 0x33241e : kind == 5 ? 0xb8c0cc : Mix(coat, 0x140e0c, .55f);
            // 尺寸：站高, 體長, 寬, 高, 腿長
            float bodyY = new[] { .68f, 1.12f, 1.02f, .40f, .78f, .84f }[kind], len = new[] { .92f, 1.55f, 1.12f, .56f, 1.02f, 1.1f }[kind], w = new[] { .50f, .74f, .38f, .20f, .36f, .40f }[kind], h = new[] { .52f, .80f, .44f, .21f, .40f, .44f }[kind]; float q = len / 2;
            int body = d.Add("body", -1, 0, bodyY, 0, b =>
            {
                b.Tint(coat); b.Loft(P(0, h * .10f, -q * 1.02f, 0, h * .06f, -q * .82f, 0, h * .03f, -q * .5f, 0, dog ? h * .06f : -h * .04f, -q * .1f, 0, 0, q * .3f, 0, h * .03f, q * .66f, 0, h * .10f, q * .95f), F(w * .5f, w * .82f, w, w * (dog ? .86f : 1.04f), w * 1.04f, w * .98f, w * .6f), F(h * .5f, h * .84f, h, h * (dog ? .84f : 1.02f), h * 1.06f, h * 1.10f, h * .7f), L.Fur, 12, null, under, kind == 1 || kind == 0 ? .2f : .95f);
                if (kind == 0) { var r = new Rng(3); for (int i = 0; i < 46; i++) { float a = r.Next() * 6.28f, z = r.Range(-q, q * .85f); float cy = (float)Math.Cos(a), sx = (float)Math.Sin(a); if (cy < -.75f) continue; b.Tint(Mix(0xf6f1e6, 0xd8cfbc, r.Next())); b.Blob(sx * w * .5f, cy * h * .52f + .02f, z, .10f, .10f, .12f, 1, .12f, i, L.Fur); } }
                if (kind == 1) { b.Tint(0x4c3226); b.Loft(P(0, .02f, .02f, 0, .02f, .42f), F(w * 1.075f, w * 1.07f), F(h * 1.09f, h * 1.12f), L.Fur, 12, null, -1, 1, false, false, -.12f, .30f); b.Loft(P(0, .02f, -.62f, 0, .02f, -.34f), F(w * .98f, w * 1.03f), F(h * .98f, h * 1.02f), L.Fur, 12, null, -1, 1, false, false, -.33f, .08f); b.Tint(0xeab0a4); b.Blob(0, -h * .5f, -q * .45f, .17f, .12f, .2f, 1, 0, 1, L.Fur); }
                if (kind == 2) { b.Tint(0xf4e6cc); var r = new Rng(5); for (int i = 0; i < 26; i++) { int s = i % 2 == 0 ? -1 : 1; float z = -q * .85f + (i / 26f) * q * 1.5f, a = .55f + r.Next() * .8f; b.Blob(s * w * .53f * (float)Math.Sin(a), h * .54f * (float)Math.Cos(a), z, .018f, .022f, .026f, 0, 0, 1, L.Fur); } b.Loft(P(0, h * .1f, -q * 1.02f, 0, h * .0f, -q * 1.06f), F(w * .5f, w * .4f), F(h * .5f, h * .4f), L.Fur, 8); }
                if (kind >= 4) { b.Tint(Mix(coat, 0x18161a, kind == 4 ? .5f : .12f)); b.Loft(P(0, h * .36f, -q * .8f, 0, h * .42f, 0, 0, h * .5f, q * .6f, 0, h * .52f, q * .9f), F(w * .34f, w * .5f, w * .7f, w * .5f), F(.09f, .13f, .18f, .14f), L.Fur, 7); }
                for (int s = -1; s <= 1; s += 2) { b.Tint(coat); b.Loft(P(s * w * .30f, h * .28f, -q * .62f, s * w * .40f, -h * .05f, -q * .70f, s * w * .34f, -h * .34f, -q * .64f), F(w * .3f, w * .38f, w * .3f), F(h * .5f, h * .74f, h * .5f), L.Fur, 7); b.Loft(P(s * w * .32f, h * .24f, q * .62f, s * w * .40f, -h * .08f, q * .66f, s * w * .34f, -h * .34f, q * .66f), F(w * .22f, w * .32f, w * .26f), F(h * .4f, h * .56f, h * .4f), L.Fur, 7); }
            });
            float nl = new[] { .24f, .34f, .56f, .16f, .30f, .32f }[kind], nup = new[] { .55f, .35f, .86f, .5f, .5f, .5f }[kind], sc = new[] { .92f, 1.4f, .92f, .55f, .98f, 1.05f }[kind];
            float ny = nl * nup, nz = nl * (float)Math.Sqrt(1 - nup * nup);
            int neck = d.Add("neck", body, 0, h * .22f, q * .80f, b => { b.Tint(coat); b.Loft(P(0, -h * .16f, -.10f * sc, 0, ny * .45f, nz * .45f, 0, ny, nz), F(w * .66f, w * (kind == 2 ? .42f : .56f), .19f * sc), F(h * .80f, h * (kind == 2 ? .48f : .62f), .23f * sc), L.Fur, 10, null, under, kind == 1 || kind == 0 ? .2f : .95f); if (dog) { b.Tint(Mix(coat, under, .35f)); var r = new Rng(8); for (int i = 0; i < 12; i++) { float a = i * .5236f; b.Loft(P((float)Math.Sin(a) * w * .30f, (float)Math.Cos(a) * h * .34f + ny * .4f, nz * .4f, (float)Math.Sin(a) * w * .46f, (float)Math.Cos(a) * h * .48f + ny * .1f, nz * .1f - .10f), F(.12f * sc, .03f), F(.10f * sc, .02f), L.Fur, 5); } } });
            int head = d.Add("head", neck, 0, ny, nz, b =>
            {
                int hc = kind == 0 ? dark : coat; b.Tint(hc); float mz = dog ? .36f : kind == 1 ? .30f : .30f; int nose = kind == 1 ? 0xe0a89c : 0x1c1618;
                b.Loft(P(0, .02f * sc, -.10f * sc, 0, .05f * sc, .02f * sc, 0, .025f * sc, .13f * sc, 0, -.03f * sc, .23f * sc, 0, -.05f * sc, mz * sc), F(.17f * sc, .235f * sc, .19f * sc, .115f * sc, (kind == 1 ? .15f : .085f) * sc), F(.19f * sc, .235f * sc, .19f * sc, .12f * sc, (kind == 1 ? .13f : .085f) * sc), L.Fur, 10, kind == 1 ? I(0x4c3226, coat, coat, coat, 0xe0a89c) : null, kind == 0 ? -1 : under, .95f);
                b.Tint(nose); b.Blob(0, -.035f * sc, (mz + .025f) * sc, .036f * sc, .028f * sc, .024f * sc, 1, 0, 1, L.Flat);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tint(hc); if (dog) { b.Loft(P(s * .068f * sc, .13f * sc, -.02f * sc, s * .08f * sc, .20f * sc, -.025f * sc, s * .075f * sc, .275f * sc, -.01f * sc), F(.085f * sc, .065f * sc, .008f), F(.05f * sc, .035f * sc, .008f), L.Fur, 6); b.Tint(dark); b.Loft2(V(s * .072f * sc, .15f * sc, .008f * sc), V(s * .075f * sc, .235f * sc, .006f * sc), .045f * sc, .012f, .008f, .006f, L.Fur, 4); }
                    else { b.Loft(P(s * .09f * sc, .10f * sc, -.04f * sc, s * .17f * sc, (kind == 2 ? .17f : .09f) * sc, -.06f * sc, s * .24f * sc, (kind == 2 ? .22f : .05f) * sc, -.06f * sc), F(.06f * sc, .09f * sc, .02f), F(.05f * sc, .035f * sc, .01f), L.Fur, 6); }
                    Eye(b, s * (dog ? .078f : .098f) * sc, .062f * sc, (dog ? .125f : .085f) * sc, (kind == 2 ? .034f : .027f) * sc, kind == 4 ? 0xe8b030 : kind == 5 ? 0x8ad0f0 : kind == 3 ? 0xc87820 : 0x3a2414, false);
                    if (kind == 1) { b.Tint(0xeee2c8); b.Loft(P(s * .10f, .20f, -.06f, s * .24f, .24f, -.05f, s * .30f, .38f, .02f), F(.075f, .055f, .01f), F(.075f, .055f, .01f), L.Flat, 6); }
                    if (kind == 0) { b.Tint(0xc8b894); b.Loft(P(s * .07f, .13f, -.04f, s * .15f, .16f, -.12f, s * .20f, .06f, -.13f, s * .19f, -.02f, -.03f), F(.075f, .07f, .05f, .012f), F(.075f, .07f, .05f, .012f), L.Flat, 6); }
                    if (kind == 2) { b.Tint(0xccb890); Vector3 a0 = V(s * .05f, .14f, -.03f), a1 = V(s * .17f, .32f, -.13f), a2 = V(s * .27f, .52f, -.10f), a3 = V(s * .22f, .74f, .0f); b.Loft(new[] { a0, a1, a2, a3 }, F(.042f, .036f, .028f, .008f), F(.042f, .036f, .028f, .008f), L.Flat, 6); b.Loft(new[] { a0 + V(s * .02f, .04f, 0), V(s * .08f, .24f, .10f), V(s * .07f, .34f, .18f) }, F(.03f, .022f, .006f), F(.03f, .022f, .006f), L.Flat, 5); b.Loft(new[] { a1, V(s * .20f, .44f, .04f), V(s * .18f, .55f, .12f) }, F(.028f, .022f, .006f), F(.028f, .022f, .006f), L.Flat, 5); b.Loft(new[] { a2, V(s * .38f, .64f, -.14f) }, F(.024f, .006f), F(.024f, .006f), L.Flat, 5); }
                }
                if (kind == 3) { b.Tint(under); b.Loft(P(0, -.055f * sc, .10f * sc, 0, -.07f * sc, .30f * sc), F(.16f * sc, .07f * sc), F(.07f * sc, .04f * sc), L.Fur, 6); }
                if (dog) { b.Tint(0xf8f2e4); for (int s = -1; s <= 1; s += 2) b.Loft2(V(s * .028f * sc, -.075f * sc, .33f * sc), V(s * .028f * sc, -.115f * sc, .33f * sc), .014f * sc, .014f * sc, .003f, .003f, L.Flat, 4); }
            });
            if (dog) d.Add("jaw", head, 0, -.055f * sc, .06f * sc, b => { b.Tint(under); b.Loft(P(0, 0, 0, 0, -.025f * sc, .14f * sc, 0, -.02f * sc, .26f * sc), F(.12f * sc, .08f * sc, .045f * sc), F(.06f * sc, .04f * sc, .025f * sc), L.Fur, 7); b.Tint(0xc05a66); b.Box(0, .006f * sc, .15f * sc, .045f * sc, .012f, .18f * sc, L.Flat); });
            float hipY = bodyY - h * .18f; float foot = kind == 1 ? .10f : dog ? .05f : .08f; float L1 = (hipY - foot) * .52f, L2 = (hipY - foot) * .52f, t = new[] { .10f, .19f, .095f, .06f, .10f, .11f }[kind];
            for (int i = 0; i < 4; i++)
            {
                int s = i % 2 == 0 ? -1 : 1; bool back = i >= 2; float z = back ? -q * .66f : q * .64f, kz = back ? -.05f * sc : .0f; int lc = kind == 0 ? dark : kind == 3 ? dark : coat, lc2 = kind == 1 ? coat : kind == 0 || kind == 3 ? dark : Mix(coat, dark, kind == 2 ? .35f : .2f);
                int up = d.Add("up" + LegN[i], body, s * w * .32f, -h * .18f, z, b => { b.Tint(coat); b.Loft(P(0, h * .16f, 0, 0, -L1 * .35f, back ? .03f * sc : 0, 0, -L1, kz), F(t * 1.5f, t * 1.45f, t), F(back ? h * .62f : h * .44f, back ? t * 2.6f : t * 1.9f, t * 1.15f), L.Fur, 8, I(coat, coat, lc2)); });
                int lo = d.Add("lo" + LegN[i], up, 0, -L1, kz, b => { b.Tint(lc2); b.Loft(P(0, .02f, 0, 0, -L2 * .3f, 0, 0, -L2, back ? .02f : .01f), F(t * 1.02f, t * .74f, t * .74f), F(t * 1.2f, t * .85f, t * .8f), L.Fur, 7, I(lc2, lc2, kind == 1 ? coat : dark)); });
                d.Add("ft" + LegN[i], lo, 0, -L2, back ? .02f : .01f, b => { if (dog) { b.Tint(kind == 5 ? 0xf0f4f8 : dark); b.Loft(P(0, .01f, -.01f, 0, -foot * .55f, .02f * sc, 0, -foot * .72f, .065f * sc), F(t * .85f, t * 1.15f, t * .95f), F(t * .85f, foot * 1.0f, foot * .7f), L.Fur, 7); } else { b.Tint(0x2a2220); b.Loft(P(0, .015f, 0, 0, -foot * .5f, .01f, 0, -foot * .92f, .025f), F(t * .8f, t * .95f, t * 1.15f), F(t * .85f, t * 1.05f, t * 1.4f), L.Flat, 7); } });
            }
            int t0 = d.Add("tail", body, 0, h * .20f, -q * 1.0f, b => { b.Tint(coat); if (dog) b.Loft(P(0, 0, .03f, 0, -.05f * sc, -.13f * sc, 0, -.12f * sc, -.26f * sc), F(.07f * sc, .13f * sc, .16f * sc), F(.07f * sc, .13f * sc, .16f * sc), L.Fur, 7); else if (kind == 1) b.Loft(P(0, .02f, .02f, 0, -.10f, -.05f, 0, -.34f, -.05f), F(.07f, .05f, .04f), F(.07f, .05f, .04f), L.Fur, 6); else b.Loft(P(0, .02f, .02f, 0, -.04f, -.08f, 0, -.13f, -.10f), F(.07f, .09f, .04f), F(.05f, .06f, .03f), L.Fur, 6, null, 0xffffff, 1); });
            d.Add("tail2", t0, 0, dog ? -.12f * sc : kind == 1 ? -.34f : -.12f, dog ? -.26f * sc : -.05f, b => { if (dog) { b.Tint(coat); b.Loft(P(0, .01f, .02f, 0, -.05f * sc, -.13f * sc, 0, -.07f * sc, -.28f * sc), F(.16f * sc, .17f * sc, .03f), F(.16f * sc, .17f * sc, .03f), L.Fur, 7, I(coat, coat, kind == 3 ? 0xf8f0e6 : dark)); } else if (kind == 1) { b.Tint(0x4c3226); b.Loft(P(0, .02f, 0, 0, -.10f, 0, 0, -.24f, 0), F(.04f, .10f, .02f), F(.04f, .10f, .02f), L.Fur, 6); } });
            return d;
        }
        /// 四足動物的腿長資訊，供動作系統使用
        public static float FootH(int kind) { return kind == 1 ? .10f : kind >= 3 ? .05f : .08f; }

        public static RigDef Bird(int col)
        {
            var d = new RigDef(); int body = d.Add("body", -1, 0, 0, 0, b => { b.Tint(col); b.Loft(P(0, .0f, -.30f, 0, 0, -.14f, 0, 0, .04f, 0, .03f, .16f, 0, .04f, .24f), F(.10f, .10f, .15f, .10f, .06f), F(.02f, .08f, .14f, .10f, .06f), L.Fur, 8); b.Tint(0xe8a838); b.Loft2(V(0, .035f, .25f), V(0, .025f, .33f), .03f, .03f, .006f, .006f, L.Flat, 4); });
            for (int s = -1; s <= 1; s += 2) { int k = s; int w = d.Add(s < 0 ? "wL" : "wR", body, k * .04f, .03f, .05f, b => { b.Tint(col); b.Double(V(0, 0, -.17f), V(0, 0, .08f), V(k * .32f, .02f, .10f), V(k * .32f, .0f, -.15f), L.Fur); }); d.Add(s < 0 ? "wL2" : "wR2", w, k * .32f, .01f, 0, b => { b.Tint(Mix(col, 0x202024, .35f)); b.Double(V(0, 0, -.15f), V(0, 0, .10f), V(k * .38f, 0, -.06f), V(k * .30f, 0, -.14f), L.Fur); }); }
            return d;
        }
    }
}
