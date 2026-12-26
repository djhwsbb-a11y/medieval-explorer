using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 現成的真實模型（武器、盔甲、傢俱、建築）。由 Mod.bytes 載入，貼圖頁接在一般材質後面，編號從 100 開始
    public class Mod
    {
        public const int Base = 100; public string name; public Vector3[] p, n; public Vector4[] uv; public int[] t; public byte[] b, w; public Vector3[] joint; public float unit = 1, hand = .095f; /* 怪物自己的關節、原始大小、手掌長 */ public Vector3 lo, hi; public Vector3 Size { get { return hi - lo; } }
        static Dictionary<string, Mod> all; static List<byte[][]> pages = new List<byte[][]>(); public static byte[] kinds; /* 每頁用途：0 一般 1 皮膚 2 毛髮 3 眼睛 */ public Vector3[][] md, mn; /* 表情位移、法線差 */ public static int Pages { get { return pages.Count; } }
        public static bool Has(string k) { return all != null && all.ContainsKey(k); }
        public static Mod Get(string k) { Mod m; if (all == null || !all.TryGetValue(k, out m)) throw new Exception("找不到模型 " + k); return m; }
        public static IEnumerable<string> Names { get { return all.Keys; } }
        /// 多個檔案依序載入，貼圖頁接在一起
        public static void Load(params byte[][] files) { all = new Dictionary<string, Mod>(); pages = new List<byte[][]>(); kinds = new byte[0]; foreach (var d in files) if (d != null) Add(d); }
        static void Add(byte[] d)
        {
            int pg = pages.Count, o = 4, ns = BitConverter.ToUInt16(d, o); o += 2; Array.Resize(ref kinds, pg + ns); if (d[3] == '2') { Buffer.BlockCopy(d, o, kinds, pg, ns); o += ns; }
            for (int i = 0; i < ns; i++) { var q = new byte[3][]; for (int k = 0; k < 3; k++) { int l = BitConverter.ToInt32(d, o); o += 4; q[k] = new byte[l]; Buffer.BlockCopy(d, o, q[k], 0, l); o += l; } pages.Add(q); }
            int nm = BitConverter.ToUInt16(d, o); o += 2; for (int i = 0; i < nm; i++)
            {
                int ln = d[o++]; var m = new Mod { name = System.Text.Encoding.ASCII.GetString(d, o, ln) }; o += ln; int fl = d[o++]; bool sk = (fl & 1) != 0; int nv = BitConverter.ToInt32(d, o), nt = BitConverter.ToInt32(d, o + 4); o += 8; float F(int k) { return BitConverter.ToSingle(d, o + k * 4); } var lo = new Vector3(F(0), F(1), F(2)); var ex = new Vector3(F(3), F(4), F(5)); o += 24; m.lo = lo; m.hi = lo + ex;
                m.p = new Vector3[nv]; m.n = new Vector3[nv]; m.uv = new Vector4[nv]; int U(int k) { return d[k] | d[k + 1] << 8; } for (int v = 0; v < nv; v++, o += 6) m.p[v] = lo + new Vector3(ex.x * U(o) / 65535f, ex.y * U(o + 2) / 65535f, ex.z * U(o + 4) / 65535f);
                for (int v = 0; v < nv; v++, o += 3) m.n[v] = new Vector3((sbyte)d[o] / 127f, (sbyte)d[o + 1] / 127f, (sbyte)d[o + 2] / 127f); for (int v = 0; v < nv; v++, o += 4) m.uv[v] = new Vector4(U(o) / 65535f, U(o + 2) / 65535f, 0, 0); for (int v = 0; v < nv; v++, o++) { m.uv[v].z = Base + pg + d[o]; m.uv[v].w = -kinds[pg + d[o]]; }
                // 只標記場景模型的一般材質，避免與角色共用貼圖頁時一併做舊。
                if (m.name.StartsWith("wld_", StringComparison.Ordinal))
                    for (int v = 0; v < nv; v++)
                        if (m.uv[v].w == 0) m.uv[v].w = -9;
                if (sk) { m.b = new byte[nv * 3]; m.w = new byte[nv * 3]; Buffer.BlockCopy(d, o, m.b, 0, nv * 3); o += nv * 3; Buffer.BlockCopy(d, o, m.w, 0, nv * 3); o += nv * 3; }
                if ((fl & 2) != 0) { m.joint = new Vector3[18]; for (int k = 0; k < 18; k++) m.joint[k] = new Vector3(F(k * 3), F(k * 3 + 1), F(k * 3 + 2)); m.unit = F(54); m.hand = F(55); o += 224; }
                if ((fl & 4) != 0) { int nm2 = d[o++]; m.md = new Vector3[nm2][]; m.mn = new Vector3[nm2][]; for (int q = 0; q < nm2; q++) { float k = F(0) / 32767f; o += 4; var a = m.md[q] = new Vector3[nv]; var b = m.mn[q] = new Vector3[nv]; for (int v = 0; v < nv; v++, o += 6) a[v] = new Vector3((short)U(o), (short)U(o + 2), (short)U(o + 4)) * k; for (int v = 0; v < nv; v++, o += 3) b[v] = new Vector3((sbyte)d[o] / 63f, (sbyte)d[o + 1] / 63f, (sbyte)d[o + 2] / 63f); } }
                m.t = new int[nt * 3]; Buffer.BlockCopy(d, o, m.t, 0, nt * 12); o += nt * 12; all[m.name] = m;
            }
        }
        /// 在主執行緒把貼圖頁解壓、壓成顯示卡格式後放進貼圖陣列
        public static System.Collections.IEnumerator Upload(Action<float> prog)
        {
            const int S = 1024; int drop=PixelTextures.Drop; int n = Mathf.Max(1, pages.Count); var A = new Texture2DArray(S>>drop, S>>drop, n, TextureFormat.DXT5, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, name = "ModTex" }; var M = new Texture2DArray(S>>drop, S>>drop, n, TextureFormat.DXT5, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 2, name = "ModMat" };
            // Keep just the selected mip chain resident, including normal/surface pages.
            void UploadPage(Texture2D from,Texture2DArray dst,int slice){
                if(drop==0) Graphics.CopyTexture(from,0,dst,slice);
                else for(int level=0;level<dst.mipmapCount;level++)
                    Graphics.CopyTexture(from,0,level+drop,dst,slice,level);
            }
            var ta = new Texture2D(2, 2, TextureFormat.RGB24, false, true); var tm = new Texture2D(2, 2, TextureFormat.RGB24, false, true); var tt = new Texture2D(2, 2, TextureFormat.RGB24, false, true);
            for (int i = 0; i < pages.Count; i++)
            {
                ta.LoadImage(pages[i][0]); tt.LoadImage(pages[i][2]); var e = tt.GetPixels32(); var ca = ta.GetPixels32(); bool holes = i < kinds.Length && (kinds[i]==2 || kinds[i]==5 || kinds[i]==6); for (int k = 0; k < ca.Length; k++) ca[k].a = holes ? (byte)(255 - e[k].g) : (byte)255; var a = new Texture2D(S, S, TextureFormat.RGBA32, true, true); a.SetPixels32(ca); a.Apply(true); a.Compress(false); UploadPage(a,A,i); UnityEngine.Object.Destroy(a);
                tm.LoadImage(pages[i][1]); var c = tm.GetPixels32(); for (int k = 0; k < c.Length; k++) c[k].a = e[k].r; var m = new Texture2D(S, S, TextureFormat.RGBA32, true, true); m.SetPixels32(c); m.Apply(true); m.Compress(false); UploadPage(m,M,i); UnityEngine.Object.Destroy(m);
                if (i % 3 == 2) { prog?.Invoke((i + 1f) / n); yield return null; }
            }
            UnityEngine.Object.Destroy(ta); UnityEngine.Object.Destroy(tm); UnityEngine.Object.Destroy(tt); Shader.SetGlobalTexture("_ModTex", A); Shader.SetGlobalTexture("_ModMat", M); pages.Clear();
        }
    }
}
