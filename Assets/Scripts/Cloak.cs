using UnityEngine;

namespace Medieval
{
    public class CloakDef { public int color, trim; public float width = 1, back = -0.13f, length = 1.17f; public bool torn, hero; }

    /// 披風布料模擬：從左肩包到右肩的大圓弧剪裁，帶深摺、有重量，下襬撕裂；避開身體、手臂、腿、坐騎與地面
    public class Cloak : MonoBehaviour
    {
        int W, H; Vector3[] p, o, nn, v, n; float[] rx; float ry; CloakDef d; Rig r; Transform torso, hips, legL, legR, shL, shR, ftL, ftR, neck, sb, aL, aR, fL_, fR_, hL, hR; Mesh m; GameObject go; MeshRenderer mr;
        int[] src; float[] sgn; float acc, seed, slow; bool still, big; Vector3 lastA, lastT, bodyV; bool ready; int tick;
        public static void Attach(Rig rig, CloakDef def)
        {
            var c = rig.root.gameObject.AddComponent<Cloak>(); c.r = rig; c.d = def; var t = rig.t; c.torso = t["torso"]; c.hips = t["hips"]; c.legL = t["legL"]; c.legR = t["legR"]; c.shL = t["shinL"]; c.shR = t["shinR"]; c.ftL = t["footL"]; c.ftR = t["footR"]; c.neck = t["head"]; c.aL = t["armL"]; c.aR = t["armR"]; c.fL_ = t["foreL"]; c.fR_ = t["foreR"]; c.hL = t["handL"]; c.hR = t["handR"]; t.TryGetValue("shieldB", out c.sb); c.big = def.hero; c.Make();
        }
        void Make()
        {
            W = big ? 21 : 13; H = big ? 16 : 11; int G0 = W * H; p = new Vector3[G0]; o = new Vector3[G0]; nn = new Vector3[G0]; rx = new float[H]; seed = Random.value * 50; ry = d.length / (H - 1);
            for (int j = 0; j < H; j++) { float t = j / (H - 1f); rx[j] = Mathf.Lerp(0.74f, 1.92f, Mathf.Pow(t, 0.85f)) * d.width / (W - 1); }
            // 上半用粗布；下緣換成撕裂的破布（或滾邊）
            int K = Mathf.Max(1, H - 1 - Mathf.RoundToInt((d.torn ? .34f : .09f) / ry)), A = (K + 1) * W, B = (H - K) * W, N = (A + B) * 2; src = new int[N]; sgn = new float[N]; v = new Vector3[N]; n = new Vector3[N]; var uv = new Vector4[N]; var c = new Color32[N];
            Color32 C(int h, float k) { return new Color32((byte)((h >> 16 & 255) * k), (byte)((h >> 8 & 255) * k), (byte)((h & 255) * k), 0); } float ux = 1.55f / (W - 1);
            for (int s = 0; s < 2; s++) { int b0 = s * (A + B); for (int j = 0; j <= K; j++) for (int i = 0; i < W; i++) { int a = b0 + j * W + i; src[a] = j * W + i; sgn[a] = s == 0 ? 1 : -1; uv[a] = new Vector4(i * ux, 1 - j * ry, L.Cloth, 0); c[a] = C(d.color, s == 0 ? 1 : .55f); } for (int j = K; j < H; j++) for (int i = 0; i < W; i++) { int a = b0 + A + (j - K) * W + i; src[a] = j * W + i; sgn[a] = s == 0 ? 1 : -1; float t = (j - K) / (float)(H - 1 - K); uv[a] = d.torn ? new Vector4(i * ux, Mathf.Lerp(.97f, .06f, t), L.Rag, 0) : new Vector4(i * ux, 1 - j * ry, L.Cloth, 0); c[a] = C(d.torn ? d.color : d.trim, (s == 0 ? 1 : .55f) * (d.torn ? Mathf.Lerp(1, .74f, t) : 1)); } }
            var tr = new int[(W - 1) * (H - 1) * 12]; int q = 0; void Quad(int a, int b, int e, int f) { tr[q++] = a; tr[q++] = b; tr[q++] = e; tr[q++] = a; tr[q++] = e; tr[q++] = f; }
            for (int s = 0; s < 2; s++) for (int j = 0; j < H - 1; j++) for (int i = 0; i < W - 1; i++) { int a = s * (A + B) + (j < K ? j * W : A + (j - K) * W) + i; if (s == 0) Quad(a, a + 1, a + W + 1, a + W); else Quad(a, a + W, a + W + 1, a + 1); }
            go = new GameObject("cape_cloth"); m = new Mesh { name = "披風" }; m.MarkDynamic(); m.vertices = v; m.SetUVs(0, uv); m.colors32 = c; m.triangles = tr; go.AddComponent<MeshFilter>().sharedMesh = m; mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = G.mat; mr.name = "cape_cloth"; go.layer = G.LayerActor; r.renderers.Add(mr);
        }
        void OnDestroy() { if (go) Destroy(go); if (m) Destroy(m); }
        void OnEnable() { if (go) go.SetActive(true); ready = false; }
        void OnDisable() { if (go) go.SetActive(false); }

        /// 固定點：沿著左肩 → 背 → 右肩的弧線，布料打摺固定在披肩底下
        Vector3 Anchor(int i) { float u = i / (W - 1f) * 2 - 1, th = u * 98 * Mathf.Deg2Rad, s = Mathf.Sin(th), c = Mathf.Cos(th), pl = (i & 1) == 0 ? .010f : -.012f; return torso.TransformPoint(new Vector3((.196f * d.width + pl * .5f) * s, .222f - .030f * s * s, -.030f + (d.back + .030f - pl) * c)); }
        void Reset()
        {
            var up = Vector3.down; for (int i = 0; i < W; i++) { var a = Anchor(i); var l = torso.InverseTransformPoint(a); var dir = torso.TransformDirection(new Vector3(l.x * 1.0f, 0, Mathf.Min(l.z, -.02f) - .02f)); dir.y = 0; dir.Normalize(); for (int j = 0; j < H; j++) { int k = j * W + i; p[k] = o[k] = a + up * (j * ry * .97f) + dir * (j * .013f + ((i & 1) == 0 ? .020f : -.006f) * j / H); } } ready = true; lastA = torso.position; acc = 0;
        }
        static void Cap(ref Vector3 x, Vector3 a, Vector3 b, float rad) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(x - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude)); var c = a + ab * t; var e = x - c; float l = e.sqrMagnitude; if (l < rad * rad && l > 1e-8f) x = c + e * (rad / Mathf.Sqrt(l)); }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0 || !torso || !G.cam) return; var tp = torso.position; float cd = (tp - G.cam.cam.transform.position).magnitude; tick++; if (cd > 140) { if (go.activeSelf) go.SetActive(false); ready = false; return; } if (!go.activeSelf) go.SetActive(true);
            bodyV = (tp - lastT) / dt; lastT = tp; if (bodyV.sqrMagnitude > 4900) bodyV = Vector3.zero; bool hero = G.player && r == G.player.rig;
            if (!hero && cd > 26 && ready) { if (!still) { still = true; go.transform.SetParent(torso, true); } return; } if (still) { still = false; go.transform.SetParent(null, true); go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one; ready = false; }
            if (!ready) { Reset(); for (int k = 0; k < 40; k++) Step(1 / 60f, tp, tp, 4); } if ((tp - lastA).sqrMagnitude > 4) { var mv = tp - lastA; for (int k = 0; k < p.Length; k++) { p[k] += mv; o[k] += mv; } lastA = tp; }
            if (!hero && cd > 9) { slow += dt; if ((tick & 1) == 0) return; Step(Mathf.Min(slow, 1 / 30f), lastA, tp, 2); slow = 0; lastA = tp; Build(tp); return; }
            const float h = 1 / 80f; acc = Mathf.Min(acc + dt, h * (hero ? 3 : 2)); int s = Mathf.FloorToInt(acc / h); acc -= s * h; for (int k = 0; k < s; k++) Step(h, lastA, tp, hero ? 6 : cd < 22 ? 5 : 2); lastA = tp; Build(tp);
        }
        void Step(float h, Vector3 a0, Vector3 a1, int iter)
        {
            float sc = r.root.lossyScale.x, t = Time.time + seed; float gust = 0.6f + 0.7f * Mathf.PerlinNoise(t * 0.35f, seed) + (G.sky ? G.sky.rain * 1.2f : 0); var wind = new Vector3(Mathf.Sin(t * 0.21f) * 0.6f + 1.0f, 0, 0.7f) * gust; const float damp = 0.988f; var g = Vector3.down * (9.8f * h * h);
            for (int j = 1; j < H; j++)
            {
                float ex = Mathf.Lerp(.55f, 1.05f, j / (H - 1f)); // 肩上的厚布重、下襬輕
                for (int i = 0; i < W; i++)
                {
                    int k = j * W + i; var x = p[k]; var ve = x - o[k]; { var vr = ve - bodyV * h; float vm = vr.magnitude, vx = 5.5f * h; if (vm > vx) ve = bodyV * h + vr * (vx / vm); } var rel = wind - ve / h; float sp = rel.magnitude; var fl = new Vector3(Mathf.PerlinNoise(i * 0.24f + t * 1.9f, j * 0.3f) - 0.5f, Mathf.PerlinNoise(i * 0.22f, j * 0.35f + t * 2.3f) - 0.46f, Mathf.PerlinNoise(j * 0.33f + t * 2.1f, i * 0.23f + 7) - 0.5f) * (sp * .62f);
                    o[k] = x; p[k] = x + ve * damp + g + (rel * .52f + fl) * (ex * h * h);
                }
            }
            for (int i = 0; i < W; i++) p[i] = o[i] = Anchor(i); float dx, dy = ry * sc;
            Vector3 hp = hips.position, nk = neck.position, rt = torso.right * (0.075f * sc), fw = torso.forward * (0.012f * sc), lL = legL.position, lR = legR.position, sL = shL.position, sR = shR.position, fL = ftL.position, fR = ftR.position; Vector3 a1L = aL.position, a1R = aR.position, a2L = fL_.position, a2R = fR_.position, a3L = hL.position, a3R = hR.position; float br = Mathf.Min(-d.back * sc + 0.010f, .19f * sc); bool shield = sb && sb.gameObject.activeSelf; var mt = r.root.parent ? r.root.GetComponentInParent<Mount>() : null; Transform mb = mt ? mt.rig.t["body"] : null; float mr0 = mt is Dragon ? 1.05f : 0.34f; bool ground = WorldMap.H != null; float gy = ground ? Mathf.Max(WorldMap.Height(hp.x, hp.z), r.root.position.y - 0.6f) : -1e9f; if (!mt) gy = Mathf.Min(gy, r.root.position.y + 0.02f);
            bool dnL = a1L.y - a2L.y > .15f * sc, dnR = a1R.y - a2R.y > .15f * sc; float top = torso.position.y + .24f * sc; int mid = W / 2, side = Mathf.Max(2, W / 4), arms = Mathf.RoundToInt(.75f / ry); float dgk = 1.05f, isc = 1 / sc; Vector3 tp = torso.position, tfw = torso.forward, tup = torso.up, trt = torso.right, up17 = tup * (0.17f * sc); Vector3 c0a = hp - rt + fw, c0b = nk - rt - up17 + fw, c1a = hp + rt + fw, c1b = nk + rt - up17 + fw;
            for (int it = 0; it < iter; it++)
            {
                for (int j = 0; j < H; j++) { dx = rx[j] * sc; float dg = Mathf.Sqrt(dx * dx + dy * dy) * dgk; for (int i = 0; i < W; i++) { int k = j * W + i; if (i + 1 < W && j > 0) Rope(k, k + 1, dx); if (j + 1 < H) { Link(k, k + W, dy, j == 0 ? 0 : 0.5f, j == 0 ? 1 : 0.5f); if (i + 1 < W) { Soft(k, k + W + 1, dg, j == 0); Soft(k + 1, k + W, dg, j == 0); } } } }
                for (int j = 1; j < H; j++) for (int i = 0; i < W; i++)
                    {
                        int k = j * W + i; var x = p[k]; Cap(ref x, c0a, c0b, br); Cap(ref x, c1a, c1b, br); if (j * ry > .38f) { Cap(ref x, lL, sL, 0.115f * sc); Cap(ref x, lR, sR, 0.115f * sc); Cap(ref x, sL, fL, 0.095f * sc); Cap(ref x, sR, fR, 0.095f * sc); }
                        if (j <= arms) { if (dnL && i < side + 2) { Cap(ref x, a1L, a2L, .078f * sc); Cap(ref x, a2L, a3L, .062f * sc); } if (dnR && i > W - side - 3) { Cap(ref x, a1R, a2R, .078f * sc); Cap(ref x, a2R, a3R, .062f * sc); } }
                        // 不讓披風跑到身體前面：前緣最多到手臂側邊
                        { var l = x - tp; float lz = Vector3.Dot(l, tfw) * isc, ly = Vector3.Dot(l, tup) * isc; float lim = j * ry < .9f ? .030f : .10f; if (ly > -.9f && lz > lim) x -= tfw * ((lz - lim) * sc); if (shield && ly > -0.46f && ly < 0.42f && lz < d.back - 0.055f) { float lx = Vector3.Dot(l, trt) * isc; if (lx < .30f && lx > -.30f) x += tfw * ((d.back - 0.055f - lz) * sc); } }
                        if (mb) { var l = mb.InverseTransformPoint(x); if (l.z > -1.3f * mr0 / 0.34f && l.z < 1) { float rr = Mathf.Sqrt(l.x * l.x + l.y * l.y); float lim = mr0 + 0.05f; if (rr < lim && rr > 1e-3f) { l.x *= lim / rr; l.y *= lim / rr; x = mb.TransformPoint(l); } } }
                        if (x.y > top) { x.y = top; o[k].y = Mathf.Lerp(o[k].y, top, .5f); } if (x.y < gy + 0.03f) { x.y = gy + 0.03f; o[k] = Vector3.Lerp(o[k], x, 0.4f); } p[k] = x;
                    }
            }
        }
        void Link(int a, int b, float len, float wa, float wb) { var e = p[b] - p[a]; float l = e.magnitude; if (l < 1e-5f) return; e *= (l - len) / l; p[a] += e * wa; p[b] -= e * wb; }
        /// 橫向：拉太開會收，靠太近只輕輕推開 → 自然形成直向的深摺
        void Rope(int a, int b, float len) { var e = p[b] - p[a]; float l = e.magnitude; if (l < 1e-5f) return; float k = l > len ? .5f : l < len * .62f ? .20f : 0; if (k == 0) return; float tg = l > len ? len : len * .62f; e *= (l - tg) / l * k; p[a] += e; p[b] -= e; }
        void Soft(int a, int b, float len, bool pin) { var e = p[b] - p[a]; float l = e.magnitude; if (l <= len || l < 1e-5f) return; e *= (l - len) / l * 0.6f; if (!pin) p[a] += e * 0.5f; p[b] -= e * (pin ? 1 : 0.5f); }

        void Build(Vector3 c)
        {
            go.transform.position = c; for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { int k = j * W + i; var u = p[j * W + Mathf.Min(W - 1, i + 1)] - p[j * W + Mathf.Max(0, i - 1)]; var w = p[Mathf.Min(H - 1, j + 1) * W + i] - p[Mathf.Max(0, j - 1) * W + i]; nn[k] = Vector3.Cross(u, w).normalized; }
            for (int k = 0; k < v.Length; k++) { int q = src[k]; float s = sgn[k]; v[k] = p[q] - c + nn[q] * (.006f * s); n[k] = nn[q] * s; }
            m.vertices = v; m.normals = n; m.RecalculateBounds();
        }
    }
}
