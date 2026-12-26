using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 一個姿勢：各關節相對父關節的旋轉、骨盆位置、兩肩位移
    public class Pose
    {
        public readonly Quaternion[] q = new Quaternion[Motion.N]; public Vector3 hips, aL, aR;
        public void Copy(Pose o) { Array.Copy(o.q, q, Motion.N); hips = o.hips; aL = o.aL; aR = o.aR; }
        static Quaternion N(Quaternion a, Quaternion b, float k)
        {
            float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, i = 1 - k; if (d < 0) k = -k; float x = a.x * i + b.x * k, y = a.y * i + b.y * k, z = a.z * i + b.z * k, w = a.w * i + b.w * k; float l = 1 / (float)Math.Sqrt(x * x + y * y + z * z + w * w + 1e-12f); return new Quaternion(x * l, y * l, z * l, w * l);
        }
        public void Blend(Pose b, float k) { if (k <= 0.001f) return; if (k >= 0.999f) { Copy(b); return; } for (int i = 0; i < Motion.N; i++) q[i] = N(q[i], b.q[i], k); hips += (b.hips - hips) * k; aL += (b.aL - aL) * k; aR += (b.aR - aR) * k; }
        /// 只混合指定的關節
        public void Blend(Pose b, float k, int from, int to) { if (k <= 0.001f) return; for (int i = from; i < to; i++) q[i] = N(q[i], b.q[i], k); if (from <= Motion.ArmL && to > Motion.ArmL) { aL += (b.aL - aL) * k; aR += (b.aR - aR) * k; } }
        public static Quaternion Mix(Quaternion a, Quaternion b, float k) { return N(a, b, k); }
    }

    /// 人物動作片段。動作來源：Quaternius「Universal Animation Library」1、2（CC0 公有領域）
    public class Motion
    {
        public const int N = 18, Hips = 0, Belly = 1, Torso = 2, Head = 3, ArmL = 4, ForeL = 5, HandL = 6, ArmR = 7, ForeR = 8, HandR = 9, LegL = 10, ShinL = 11, FootL = 12, ToeL = 13, LegR = 14, ShinR = 15, FootR = 16, ToeR = 17;
        public static readonly string[] Bones = { "hips", "belly", "torso", "head", "armL", "foreL", "handL", "armR", "foreR", "handR", "legL", "shinL", "footL", "toeL", "legR", "shinR", "footR", "toeR" };
        public static readonly int[] Parent = { -1, 0, 1, 2, 2, 4, 5, 2, 7, 8, 0, 10, 11, 12, 0, 14, 15, 16 };
        public static readonly Dictionary<string, Motion> All = new Dictionary<string, Motion>(); public static readonly Quaternion[] Bind = new Quaternion[N];
        public string name; public float EndU = .60f, Hit2; /* 刀刃真正揮到底的時刻、第二刀的時刻 */ public int n, strike; public bool loop; public float speed, length; short[] d; const int S = N * 4 + 9;
        public static Motion Get(string s) { return All[s]; }
        public static void Load(byte[] b)
        {
            All.Clear(); int o = 4, c = BitConverter.ToUInt16(b, 4); o = 8; for (int i = 0; i < N; i++) { Bind[i] = new Quaternion(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8), BitConverter.ToSingle(b, o + 12)); o += 16; }
            for (int i = 0; i < c; i++) { int l = b[o++]; var m = new Motion { name = System.Text.Encoding.ASCII.GetString(b, o, l) }; o += l; m.n = BitConverter.ToUInt16(b, o); m.loop = b[o + 2] != 0; m.speed = BitConverter.ToSingle(b, o + 3); m.strike = BitConverter.ToUInt16(b, o + 7); o += 9; m.length = (m.n - 1) / 30f; m.d = new short[m.n * S]; Buffer.BlockCopy(b, o, m.d, 0, m.d.Length * 2); o += m.d.Length * 2; All[m.name] = m; }
            foreach (var q in Cuts.Split(' ')) { var e = q.Split(':'); if (All.TryGetValue(e[0], out var m)) { m.EndU = float.Parse(e[2], System.Globalization.CultureInfo.InvariantCulture); m.Hit2 = float.Parse(e[3], System.Globalization.CultureInfo.InvariantCulture); } }
        }
        /// 每招：起手結束、揮到底、第二刀（由刀尖速度量出）
        const string Cuts = "M1:0.30:0.56:0.00 M2:0.24:0.55:0.00 M3:0.32:0.52:0.00 M4:0.31:0.51:0.00 M5:0.33:0.42:0.00 M6:0.25:0.56:0.00 M7:0.25:0.92:0.00 M8:0.15:0.78:0.00 M9:0.28:0.46:0.00 M10:0.22:0.61:0.00 MCast:0.29:0.43:0.00 MJump:0.34:0.49:0.00 K1:0.24:0.64:0.00 K2:0.08:0.55:0.00 K3:0.08:0.46:0.00 G1:0.29:0.59:0.00 G2:0.25:0.90:0.79 G3:0.18:0.82:0.72 G4:0.26:0.75:0.00 G5:0.05:0.58:0.00 G6:0.23:0.58:0.00 G7:0.08:0.81:0.69 GJump:0.29:0.52:0.00 GSlide:0.24:0.63:0.00 MKick:0.15:0.84:0.67 GKick:0.32:0.82:0.67";
        /// u：0..1
        public void Sample(float u, Pose p)
        {
            if (loop) u -= (float)Math.Floor(u); else u = u < 0 ? 0 : u > 1 ? 1 : u; float f = u * (n - 1); int i = (int)f; if (i > n - 2) i = n - 2; float k = f - i; int a = i * S, b = a + S; const float Q = 1 / 32767f, H = 1 / 8192f;
            for (int j = 0; j < N; j++) { int x = a + j * 4, y = b + j * 4; p.q[j] = Pose.Mix(new Quaternion(d[x] * Q, d[x + 1] * Q, d[x + 2] * Q, d[x + 3] * Q), new Quaternion(d[y] * Q, d[y + 1] * Q, d[y + 2] * Q, d[y + 3] * Q), k); }
            a += N * 4; b += N * 4; float V(int e) { return (d[a + e] + (d[b + e] - d[a + e]) * k) * H; } p.hips = new Vector3(V(0), V(1), V(2)); p.aL = new Vector3(V(3), V(4), V(5)); p.aR = new Vector3(V(6), V(7), V(8));
        }
        /// 攻擊：t 0..1，出手點固定在 0.40，片段依此前後伸縮
        public void Strike(float t, Pose p) { float s = strike / (float)(n - 1); Sample(t < 0.40f ? s * t / 0.40f : s + (1 - s) * (t - 0.40f) / 0.60f, p); }
    }

    /// 人體基底：連續外皮、權重、肌肉起伏。衣服與盔甲都由它往外長
    public class BodyMesh
    {
        public Vector3[] p, n, p2, n2; public Vector3[] pc, nc; /* 布料懸垂後的外形 */ public Vector2[] uv; public float[] ao; public float[,] w; public byte[,] b; public byte[] reg; public ushort[] t; public Vector3[] joint = new Vector3[Motion.N];
        public static BodyMesh Male, Female, HeadM, HeadF; public float[] lips, blush, sock; public Vector3 eye;
        /// 手：[姿勢 0 放鬆 1 握緊, 精細度 0 高 1 低, 0 右 1 左]。lips＝指甲、blush＝朝手背程度、sock＝手指編號×4＋指節
        public static readonly BodyMesh[,,] Hands = new BodyMesh[2, 2, 2]; public static readonly Vector3 GripR = new Vector3(-.029f, -.085f, -.002f), GripL = new Vector3(.029f, -.085f, -.002f);
        static BodyMesh ReadSculpt(byte[] d, ref int at, int bone, byte reg)
        {
            int o = at; float F() { float v = BitConverter.ToSingle(d, o); o += 4; return v; } Vector3 V() { float x = F(), y = F(); return new Vector3(x, y, F()); }
            var m = new BodyMesh(); int nv = BitConverter.ToUInt16(d, o), nt = BitConverter.ToUInt16(d, o + 2); o += 4; m.p = m.p2 = new Vector3[nv]; m.n = m.n2 = new Vector3[nv]; m.uv = new Vector2[nv]; m.ao = new float[nv]; m.w = new float[nv, 3]; m.b = new byte[nv, 3]; m.reg = new byte[nv]; m.lips = new float[nv]; m.blush = new float[nv]; m.sock = new float[nv]; m.t = new ushort[nt * 3];
            for (int i = 0; i < nv; i++) { m.p[i] = V(); m.n[i] = V(); float a = F(); m.uv[i] = new Vector2(a, F()); m.ao[i] = F(); m.lips[i] = F(); m.blush[i] = F(); m.sock[i] = F(); m.w[i, 0] = 1; m.b[i, 0] = (byte)bone; m.reg[i] = reg; } Buffer.BlockCopy(d, o, m.t, 0, nt * 6); o += nt * 6; m.eye = V(); at = o; return m;
        }
        /// 身型：-1 精瘦 ~ 1 壯碩。各部位往中心軸收放，關節不動，所以動作與裝備都通用
        readonly System.Collections.Generic.Dictionary<int, BodyMesh> shaped = new System.Collections.Generic.Dictionary<int, BodyMesh>();
        // A single rest topology and joint set for all humans. Shape the garment with the
        // same weights as the underlying body, without changing hand reach or boot height.
        public float shape;
        public bool feminine;
        public static BodyMesh Human(float build, bool female)
        {
            var src=Male;
            int index=Mathf.RoundToInt(Mathf.Clamp(build,-1,1)*10);
            int key=index+(female?32:0);
            lock(src.shaped)
            {
                if(src.shaped.TryGetValue(key,out var cached))return cached;
                var dst=(BodyMesh)src.MemberwiseClone();
                dst.shape=index*.1f; dst.feminine=female;
                dst.p=dst.ShapePoints(src.p);dst.p2=dst.ShapePoints(src.p2);
                dst.pc=dst.ShapePoints(src.pc);
                return src.shaped[key]=dst;
            }
        }
        Vector3[] ShapePoints(Vector3[] input)
        {
            if(input==null)return null;
            var output=new Vector3[input.Length];
            for(int i=0;i<output.Length;i++)
                output[i]=Fit(input[i],b[i,0],w[i,0],b[i,1],w[i,1],b[i,2],w[i,2]);
            return output;
        }
        public Vector3 Fit(Vector3 v,int a,float wa,int b1,float wb,int c,float wc)
        {
            float arm=0,leg=0;
            void Weight(int bone,float value)
            {
                if(bone>=Motion.ArmL && bone<=Motion.HandR) arm+=value;
                if(bone>=Motion.LegL && bone<=Motion.ToeR) leg+=value;
            }
            Weight(a,wa);Weight(b1,wb);Weight(c,wc);
            float S(float l,float h,float t){float u=Mathf.Clamp01((t-l)/(h-l));return u*u*(3-2*u);}
            float y=v.y, sex=feminine?1:0, ax=Math.Abs(v.x);
            float torso=Math.Max(0,1-arm-leg)*S(.78f,.96f,y)*S(1.55f,1.42f,y);
            float waist=Mathf.Exp(-Mathf.Pow((y-1.095f)/.145f,2));
            float hip=S(.72f,.89f,y)*S(1.07f,.925f,y);
            float shoulder=S(1.18f,1.40f,y)*S(1.56f,1.48f,y);
            float build=shape*(shape<0?.74f:1f);
            float width=torso*(build*(.085f+.054f*waist)-.024f*waist-sex*(.054f+.045f*waist+.025f*shoulder))+.047f*hip*sex;
            float depth=torso*(build*(.104f+.05f*waist)-.022f*waist-sex*(.018f+.05f*waist));
            float sleeve=1+arm*(.135f*build-.048f*sex)*S(.74f,.56f,ax);
            float thigh=1+leg*(.115f*build+.035f*sex*hip)*S(.115f,.24f,y);
            float center=v.x<0?-.089f:.089f;
            v.x=center+(v.x*(1+width)-center)*thigh;
            v.y=1.441f+(y-1.441f)*sleeve;
            v.z=-.01f+(v.z+.01f)*(1+depth);
            v.z=-.047f+(v.z+.047f)*sleeve;
            v.z=.012f+(v.z-.012f)*thigh;
            return v;
        }
        public static void LoadHeads(byte[] d) { int o = 4; HeadM = ReadSculpt(d, ref o, Motion.Head, 5); HeadF = ReadSculpt(d, ref o, Motion.Head, 5); }
        public static void LoadHands(byte[] d)
        {
            int o = 4; for (int k = 0; k < 2; k++) for (int l = 0; l < 2; l++)
                {
                    var r = Hands[k, l, 0] = ReadSculpt(d, ref o, Motion.HandR, 5); var m = Hands[k, l, 1] = (BodyMesh)r.MemberwiseClone(); int n = r.p.Length; m.p = m.p2 = new Vector3[n]; m.n = m.n2 = new Vector3[n]; m.t = new ushort[r.t.Length]; Vector3 X(Vector3 v) { return new Vector3(-v.x, v.y, v.z); }
                    for (int i = 0; i < n; i++) { m.p[i] = X(r.p[i]); m.n[i] = X(r.n[i]); } for (int i = 0; i < m.t.Length; i += 3) { m.t[i] = r.t[i]; m.t[i + 1] = r.t[i + 2]; m.t[i + 2] = r.t[i + 1]; }
                }
        }
        public static void Load(byte[] d)
        {
            int o = 4; BodyMesh R()
            {
                var m = new BodyMesh(); int nv = BitConverter.ToUInt16(d, o), nt = BitConverter.ToUInt16(d, o + 2); o += 4; float F() { float v = BitConverter.ToSingle(d, o); o += 4; return v; } Vector3 V() { float x = F(), y = F(); return new Vector3(x, y, F()); }
                m.p = new Vector3[nv]; m.n = new Vector3[nv]; m.p2 = new Vector3[nv]; m.n2 = new Vector3[nv]; m.uv = new Vector2[nv]; m.ao = new float[nv]; m.w = new float[nv, 3]; m.b = new byte[nv, 3]; m.reg = new byte[nv]; m.t = new ushort[nt * 3];
                for (int i = 0; i < nv; i++) { m.p[i] = V(); m.n[i] = V(); m.p2[i] = V(); m.n2[i] = V(); float a = F(); m.uv[i] = new Vector2(a, F()); m.ao[i] = F(); for (int k = 0; k < 3; k++) m.w[i, k] = F(); }
                for (int i = 0; i < nv; i++) { for (int k = 0; k < 3; k++) m.b[i, k] = d[o++]; m.reg[i] = d[o++]; }
                Buffer.BlockCopy(d, o, m.t, 0, nt * 6); o += nt * 6; for (int i = 0; i < Motion.N; i++) m.joint[i] = V(); m.pc = new Vector3[nv]; m.nc = new Vector3[nv]; for (int i = 0; i < nv; i++) { m.pc[i] = V(); m.nc[i] = V(); } return m;
            }
            Male = R(); Female = R();
        }
    }
}
