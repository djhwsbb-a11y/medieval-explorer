using UnityEngine;

namespace Medieval
{
    /// 每格更新的繩索（韁繩、弓弦）
    public class Rope
    {
        const int N = 18, S = 6; readonly GameObject go; readonly Mesh m; readonly Vector3[] v = new Vector3[(N + 1) * S], n = new Vector3[(N + 1) * S]; readonly float r;
        public Rope(string name, float radius, Color32 col, int layer)
        {
            r = radius; go = new GameObject(name); m = new Mesh { name = name }; m.MarkDynamic(); var uv = new Vector4[v.Length]; var c = new Color32[v.Length]; col.a = 0; for (int i = 0; i <= N; i++) for (int k = 0; k < S; k++) { uv[i * S + k] = new Vector4(k * 0.03f, i * 0.12f, layer, 0); c[i * S + k] = col; }
            var t = new int[N * S * 6]; int q = 0; for (int i = 0; i < N; i++) for (int k = 0; k < S; k++) { int a = i * S + k, b = i * S + (k + 1) % S; t[q++] = a; t[q++] = b; t[q++] = b + S; t[q++] = a; t[q++] = b + S; t[q++] = a + S; }
            m.vertices = v; m.SetUVs(0, uv); m.colors32 = c; m.triangles = t; go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = G.mat; go.layer = G.LayerActor;
        }
        public void Show(bool on) { if (go && go.activeSelf != on) go.SetActive(on); }
        public const int Points = N + 1;
        public void Set(Vector3[] q)
        {
            var a = q[0]; go.transform.position = a; var u = Vector3.zero; for (int i = 0; i <= N; i++)
            {
                var d = (q[Mathf.Min(N, i + 1)] - q[Mathf.Max(0, i - 1)]).normalized; if (d.sqrMagnitude < 0.1f) d = Vector3.forward; if (i == 0) u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up); u = (u - d * Vector3.Dot(u, d)).normalized; var w = Vector3.Cross(d, u);
                for (int k = 0; k < S; k++) { float g = k * 6.2832f / S; var o = u * Mathf.Cos(g) + w * Mathf.Sin(g); v[i * S + k] = q[i] - a + o * r; n[i * S + k] = o; }
            }
            m.vertices = v; m.normals = n; m.RecalculateBounds();
        }
        public void Set(Vector3 a, Vector3 mid, Vector3 b)
        {
            go.transform.position = a; for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N; var p = Vector3.Lerp(Vector3.Lerp(a, mid, t), Vector3.Lerp(mid, b, t), t); var d = (Vector3.Lerp(mid, b, t) - Vector3.Lerp(a, mid, t)).normalized; if (d.sqrMagnitude < 0.1f) d = Vector3.forward; var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(d, u);
                for (int k = 0; k < S; k++) { float g = k * 6.2832f / S; var o = u * Mathf.Cos(g) + w * Mathf.Sin(g); v[i * S + k] = p - a + o * r; n[i * S + k] = o; }
            }
            m.vertices = v; m.normals = n; m.RecalculateBounds();
        }
        public void Kill() { if (go) Object.Destroy(go); }
    }

    /// 有重量的繩子：會垂、會晃，也會貼著坐騎的脖子滑動
    public class Cord
    {
        readonly Vector3[] p = new Vector3[Rope.Points], o = new Vector3[Rope.Points]; float len; bool init; public readonly Rope rope; Vector3 lastPos; Quaternion lastRot; Vector3 lastVel;
        public Cord(string n, float r, Color32 c) { rope = new Rope(n, r, c, L.Leather); }
        public void Reset() { init = false; }
        /// caps：脖子的膠囊（中心與半徑）；slack 繩長比例
        public void Step(Vector3 a, Vector3 b, float slack, float extra, Transform frame, Vector3 side, Vector4[] caps, int nc, float dt)
        {
            int N = Rope.Points - 1; float dist = (a - b).magnitude, want = dist * slack + extra; var vel = dt > 0 ? (frame.position - lastPos) / Mathf.Max(dt, 0.004f) : Vector3.zero;
            if (!init || (frame.position - lastPos).magnitude > 12) { init = true; len = want; for (int i = 0; i <= N; i++) { float u = i / (float)N; p[i] = o[i] = Vector3.Lerp(a, b, u) + (side - Vector3.up * 0.4f) * (Mathf.Sin(u * Mathf.PI) * want * 0.16f); } lastPos = frame.position; lastRot = frame.rotation; lastVel = vel = Vector3.zero; }
            // 跟著坐騎一起移動，只留下慣性與風造成的晃動
            var dq = frame.rotation * Quaternion.Inverse(lastRot); for (int i = 1; i < N; i++) { p[i] = frame.position + dq * (p[i] - lastPos); o[i] = frame.position + dq * (o[i] - lastPos); } lastPos = frame.position; lastRot = frame.rotation; var acc = Vector3.ClampMagnitude((vel - lastVel) / Mathf.Max(dt, 0.004f), 60); lastVel = Vector3.Lerp(lastVel, vel, 0.5f); len = Mathf.Lerp(len, want, 1 - Mathf.Exp(-3 * dt)); float L0 = Mathf.Max(len, dist * 1.004f) / N; float sp = vel.magnitude;
            const int SUB = 3; float h = Mathf.Min(dt, 0.04f) / SUB; for (int s = 0; s < SUB; s++)
            {
                float t = Time.time + s * h; for (int i = 1; i < N; i++) { var v = (p[i] - o[i]) * 0.984f; o[i] = p[i]; float gust = Mathf.Sin(t * 9 + i * 0.9f) * 0.5f + Mathf.Sin(t * 5.3f + i * 0.4f); p[i] += v + (Vector3.down * 9.8f - acc * 0.35f - vel * 0.22f + frame.right * (gust * Mathf.Min(sp, 40) * 0.10f)) * (h * h); }
                for (int k = 0; k < 10; k++)
                {
                    p[0] = a; p[N] = b; for (int i = 0; i < N; i++) { var d = p[i + 1] - p[i]; float l = d.magnitude; if (l < 1e-5f) continue; var c = d * ((l - L0) / l * 0.5f); if (i > 0) p[i] += c; if (i + 1 < N) p[i + 1] -= c; }
                    if (k % 3 == 0) for (int i = 1; i < N; i++) for (int j = 0; j + 1 < nc; j++) { Vector3 c0 = caps[j], c1 = caps[j + 1]; var e = c1 - c0; float u = Mathf.Clamp01(Vector3.Dot(p[i] - c0, e) / Mathf.Max(1e-5f, e.sqrMagnitude)); var c = c0 + e * u; float r = Mathf.Lerp(caps[j].w, caps[j + 1].w, u); var d = p[i] - c; float l = d.magnitude; if (l < r) { var n = l > 1e-4f ? d / l : side; if (Vector3.Dot(n, side) < 0.05f) n = (n + side * 0.5f).normalized; p[i] = c + n * r; o[i] = Vector3.Lerp(o[i], p[i], 0.35f); } }
                }
            }
            p[0] = a; p[N] = b; rope.Set(p);
        }
    }

    /// 坐騎的左右韁繩：銜鐵到雙手
    public class Reins
    {
        readonly Cord l, r, loop; readonly Rope gl, gr; readonly bool dragon; readonly Vector4[] caps = new Vector4[8]; bool shown;
        public Reins(bool d) { dragon = d; float w = d ? 0.030f : 0.011f; var c = new Color32(92, 54, 34, 255); l = new Cord("左韁繩", w, c); r = new Cord("右韁繩", w, c); loop = new Cord("韁繩尾", w * 0.85f, c); gl = new Rope("左手韁", w * .9f, c, L.Leather); gr = new Rope("右手韁", w * .9f, c, L.Leather); }
        public void Show(bool on) { if (on && !shown) { l.Reset(); r.Reset(); loop.Reset(); } shown = on; l.rope.Show(on); r.rope.Show(on); loop.rope.Show(on); gl.Show(on); gr.Show(on); }
        static Vector4 C(Vector3 p, float w) { return new Vector4(p.x, p.y, p.z, w); }
        public void Update(Rig mount, Rig rider)
        {
            float dt = Time.deltaTime; var h = mount.t["head"]; var HL = rider.t["handL"]; var HR = rider.t["handR"]; float sc = rider.root.lossyScale.y; var hl = HL.TransformPoint(BodyMesh.GripL); var hr = HR.TransformPoint(BodyMesh.GripR); if (G.player.drawn) hr = hl + rider.root.right * 0.03f; /* 韁繩從小指側進、拇指側出 */ var tl = hl + HL.forward * (.046f * sc); var tr = G.player.drawn ? tl + rider.root.right * .03f : hr + HR.forward * (.046f * sc); hl -= HL.forward * (.050f * sc); hr -= (G.player.drawn ? HL.forward : HR.forward) * (.050f * sc); Vector3 bl, br; var side = mount.root.right; int n = 0;
            if (dragon)
            {
                bl = h.TransformPoint(new Vector3(-0.35f, -0.09f, 1.11f)); br = h.TransformPoint(new Vector3(0.35f, -0.09f, 1.11f)); float[] w = { 0.80f, 0.64f, 0.57f, 0.53f, 0.51f }; for (int i = 0; i < 5; i++) caps[n++] = C(mount.t["neck" + i].position, w[i]); caps[n++] = C(h.position, 0.58f); caps[n++] = C(h.TransformPoint(new Vector3(0, 0.06f, 0.75f)), 0.46f);
                l.Step(bl, hl, 1.05f, 0, mount.root, -side, caps, n, dt); r.Step(br, hr, 1.05f, 0, mount.root, side, caps, n, dt);
            }
            else
            {
                bl = h.TransformPoint(new Vector3(-0.070f, -0.243f, 0.232f)); br = h.TransformPoint(new Vector3(0.070f, -0.243f, 0.232f)); var nk = mount.t["neck"]; caps[n++] = C(nk.TransformPoint(new Vector3(0, -0.06f, -0.12f)), 0.235f); caps[n++] = C(nk.TransformPoint(new Vector3(0, 0.10f, 0.06f)), 0.185f); caps[n++] = C(nk.TransformPoint(new Vector3(0, 0.30f, 0.21f)), 0.152f); caps[n++] = C(nk.TransformPoint(new Vector3(0, 0.50f, 0.33f)), 0.130f); caps[n++] = C(h.TransformPoint(new Vector3(0, -0.10f, 0.05f)), 0.100f);
                l.Step(bl, hl, 1.10f, 0, mount.root, -side, caps, n, dt); r.Step(br, hr, 1.10f, 0, mount.root, side, caps, n, dt);
            }
            loop.Step(tl, tr, 1, dragon ? 0.12f : 0.07f, mount.root, mount.root.forward, caps, 0, dt); gl.Set(hl, (hl + tl) * .5f + mount.root.forward * .004f, tl); gr.Set(hr, (hr + tr) * .5f + mount.root.forward * .004f, tr);
        }
    }

    /// 蝙蝠式龍翼：肩、肘、腕與四根翼指，翼膜依骨架即時變形
    public class WingMesh
    {
        const int R = 11, C = 9, AC = 14; readonly Mesh m; readonly Transform root, wr, el, sh, bodyT; readonly Transform[] fa = new Transform[4], fb = new Transform[4]; readonly int s; readonly Vector3[] v; readonly int half; public static readonly float[] Len = { 5.2f, 5.5f, 4.7f, 3.7f };
        public float slack, billow;
        public WingMesh(Rig rig, int side, int col)
        {
            s = side; string q = side < 0 ? "L" : "R"; root = rig.root; sh = rig.t["wing" + q]; el = rig.t["elb" + q]; wr = rig.t["hand" + q]; bodyT = rig.t["body"]; for (int i = 0; i < 4; i++) { fa[i] = rig.t["fa" + i + q]; fb[i] = rig.t["fb" + i + q]; }
            half = 3 * R * C + R * AC; v = new Vector3[half * 2]; var uv = new Vector4[v.Length]; var c = new Color32[v.Length]; var t = new System.Collections.Generic.List<int>(); var cc = new Color32((byte)(col >> 16), (byte)(col >> 8), (byte)col, 0);
            for (int k = 0; k < 2; k++)
            {
                int o = k * half; for (int p = 0; p < 3; p++) for (int i = 0; i < R; i++) for (int j = 0; j < C; j++) { int id = o + p * R * C + i * C + j; uv[id] = new Vector4(p + j / (float)(C - 1), i * 0.75f, L.Membrane, 0); c[id] = Shade(cc, i / (float)(R - 1), j / (float)(C - 1)); if (i + 1 < R && j + 1 < C) Quad(t, id, id + C, id + C + 1, id + 1, k == 1); }
                int a = o + 3 * R * C; for (int i = 0; i < R; i++) for (int j = 0; j < AC; j++) { int id = a + i * AC + j; uv[id] = new Vector4(j * 0.45f, i * 0.6f, L.Membrane, 0); c[id] = Shade(cc, i / (float)(R - 1), 0.5f); if (i + 1 < R && j + 1 < AC) Quad(t, id, id + AC, id + AC + 1, id + 1, k == 1); }
            }
            m = new Mesh { name = "翼膜" }; m.MarkDynamic(); m.vertices = v; m.SetUVs(0, uv); m.colors32 = c; m.SetTriangles(t, 0); var go = new GameObject("翼膜" + q); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = G.mat; rig.renderers.Add(r);
        }
        static Color32 Shade(Color32 c, float a, float b) { float f = 0.72f + 0.34f * a - 0.10f * Mathf.Abs(Mathf.Sin(b * 9.42f)); return new Color32((byte)Mathf.Min(255, c.r * f), (byte)Mathf.Min(255, c.g * f), (byte)Mathf.Min(255, c.b * f), 0); }
        static void Quad(System.Collections.Generic.List<int> t, int a, int b, int c, int d, bool flip) { if (flip) { t.Add(a); t.Add(c); t.Add(b); t.Add(a); t.Add(d); t.Add(c); } else { t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d); } }
        Vector3 Fin(int i, float u) { float l = Len[i], k = l * 0.55f; return root.InverseTransformPoint(u < 0.55f ? fa[i].TransformPoint(new Vector3(s * l * u, 0, 0)) : fb[i].TransformPoint(new Vector3(s * (l * u - k), 0, 0))); }
        public Vector3 Tip { get { return fb[0].TransformPoint(new Vector3(s * Len[0] * 0.45f, 0, 0)); } }
        public void Update()
        {
            if (!m) return; Vector3 w = root.InverseTransformPoint(wr.position), e = root.InverseTransformPoint(el.position), h = root.InverseTransformPoint(sh.position), hip = root.InverseTransformPoint(bodyT.TransformPoint(new Vector3(s * 0.66f, 0.42f, -2.0f))); var up = root.InverseTransformDirection(sh.up);
            for (int p = 0; p < 3; p++) for (int i = 0; i < R; i++)
                {
                    float u = i / (float)(R - 1); Vector3 A = Fin(p, u), B = Fin(p + 1, u); for (int j = 0; j < C; j++)
                    {
                        float x = j / (float)(C - 1), bell = Mathf.Sin(x * Mathf.PI); var q = Vector3.Lerp(A, B, x); q = Vector3.Lerp(q, w, bell * 0.17f * u); float width = (A - B).magnitude; q += up * (bell * u * width * (billow * 0.16f)); q -= up * (bell * u * slack * 0.32f) ; q += Vector3.up * (Mathf.Sin(x * 12.566f) * slack * 0.07f * u); Put(p * R * C + i * C + j, q);
                    }
                }
            int a0 = 3 * R * C; for (int j = 0; j < AC; j++)
            {
                float x = j / (float)(AC - 1); Vector3 top = x < 0.5f ? Vector3.Lerp(w, e, x * 2) : Vector3.Lerp(e, h, x * 2 - 1); Vector3 tip = Fin(3, 1); Vector3 bot = Vector3.Lerp(tip, hip, x); float bell = Mathf.Sin(x * Mathf.PI); bot = Vector3.Lerp(bot, top, bell * 0.20f);
                for (int i = 0; i < R; i++) { float u = i / (float)(R - 1); var q = x < 0.02f ? Fin(3, u) : Vector3.Lerp(top, bot, u); float sag = Mathf.Sin(u * Mathf.PI) * bell; q += up * (sag * billow * 0.42f); q -= Vector3.up * (sag * slack * 0.55f); q += up * (Mathf.Sin(x * 15.7f) * slack * 0.09f * u); Put(a0 + i * AC + j, q); }
            }
            m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds();
        }
        void Put(int i, Vector3 p) { v[i] = p; v[i + half] = p; }

        /// 飛行時的翼臂與翼指；ground 0 飛行 ~ 1 落地（翼指往後收，翼臂由 Walk 接手撐地）；flex 上抬時的半收
        static readonly float[] Fan={24,53,83,114}, Folded={128,135,143,152};
        static readonly string[] FingersA={"fa0L","fa1L","fa2L","fa3L","fa0R","fa1R","fa2R","fa3R"};
        static readonly string[] FingersB={"fb0L","fb1L","fb2L","fb3L","fb0R","fb1R","fb2R","fb3R"};
        public static void Pose(Rig r, int s, float flapZ, float twist, float sweep, float ground, float flex, float idle)
        {
            // The shoulder drives the stroke. Wrists and outer digits lag, then
            // extend on the power stroke to tension the membrane.
            float fold=Mathf.SmoothStep(0,1,ground), air=1-fold;
            float recovery=Mathf.SmoothStep(0,1,flex)*air;
            float load=Mathf.Clamp01(twist/13f)*air;
            float cant=flapZ*air;
            r.RotK(s<0?"wingL":"wingR",19,twist*.65f*air,s*Mathf.Lerp(12+sweep+13*recovery,82,fold),s*(cant+idle*fold));
            r.RotK(s<0?"elbL":"elbR",15,-twist*.22f*air,s*Mathf.Lerp(-28-sweep*.42f-34*recovery+7*load,-158,fold),s*(-.14f*cant-8*recovery));
            r.RotK(s<0?"handL":"handR",12,air*(twist*.28f-7*recovery),s*(sweep*.46f*air+24*recovery),s*(7*load-20*recovery-.09f*cant));
            for(int i=0;i<4;i++){
                int k=(s<0?0:4)+i;
                float open=Fan[i]+sweep*(.27f-.045f*i)+recovery*(18-3*i)-load*(3-i);
                float rake=Mathf.Lerp(open,Folded[i],fold);
                float bend=(2-i*1.5f+load*(6-i)-recovery*(8+i))*air;
                r.RotK(FingersA[k],13-.6f*i,-twist*.1f*air,s*rake,s*(bend+fold*(idle-3-i*1.5f)));
                r.RotK(FingersB[k],10-.55f*i,0,s*Mathf.Lerp(9-i*2,7,fold),s*Mathf.Lerp(-3-9*recovery+6*load+.16f*twist,1,fold));
            }
        }


        /// 落地：手腕踩在前腳的位置，手肘往外後方抬起
        public static void Walk(Rig r, int s, float k, float scale)
        {
            if (k < 0.001f) return; string q = s < 0 ? "L" : "R"; var sh = r.t["wing" + q]; var el = r.t["elb" + q]; var ha = r.t["hand" + q]; var ft = r.t[s < 0 ? "ftFL" : "ftFR"]; var root = r.root; float a = 1.95f * scale, b = 2.75f * scale; var S = sh.position; var T = ft.position + root.up * (0.10f * scale); var to = T - S; float d = Mathf.Clamp(to.magnitude, b - a + 0.1f, (a + b) * 0.995f); var n = to.normalized;
            var pole = root.TransformDirection(new Vector3(s * 0.70f, 0.55f, -0.62f)); pole = (pole - n * Vector3.Dot(pole, n)).normalized; float c = (a * a + d * d - b * b) / (2 * a * d); var E = S + n * (a * c) + pole * (a * Mathf.Sqrt(Mathf.Max(0, 1 - c * c))); var W = S + n * d; var fw = root.forward;
            Quaternion Q(Vector3 dir) { dir.Normalize(); var z = (fw - dir * Vector3.Dot(fw, dir)).normalized; return Quaternion.LookRotation(z, Vector3.Cross(z, dir * s)); }
            sh.rotation = Quaternion.Slerp(sh.rotation, Q(E - S), k); el.rotation = Quaternion.Slerp(el.rotation, Q(W - E), k); ha.rotation = Quaternion.Slerp(ha.rotation, Q((W - E).normalized * 0.75f + (-root.up * 0.75f + fw * 0.22f)), k);
        }
    }
}
