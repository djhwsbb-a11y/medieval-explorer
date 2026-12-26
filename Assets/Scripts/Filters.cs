using UnityEngine;

namespace Medieval
{
    /// 畫面風格濾鏡：在最後一道後製調整飽和、對比與明暗部色調，不影響文字介面
    public static class Filters
    {
        public readonly struct Look
        {
            public readonly string name; public readonly Vector4 a, s, h, l;
            public Look(string name, float sat, float con, float red, Vector4 s, Vector4 h, Vector4 l) { this.name = name; a = new Vector4(sat, con, red, 0); this.s = s; this.h = h; this.l = l; }
        }
        static Vector4 V(float x, float y, float z) { return new Vector4(x, y, z, 0); }
        public static readonly Look[] All =
        {
            new Look("原色", 1f, 1f, 0f, V(1f, 1f, 1f), V(1f, 1f, 1f), V(0f, 0f, 0f)),
            new Look("灰暗中世紀", 0.44f, 1.1f, 0.3f, V(0.8f, 0.87f, 0.92f), V(0.88f, 0.85f, 0.78f), V(0.006f, 0.01f, 0.014f)),
            new Look("亡國灰燼", 0.24f, 1.2f, 0.45f, V(0.84f, 0.85f, 0.9f), V(0.86f, 0.83f, 0.79f), V(0.012f, 0.012f, 0.014f)),
            new Look("古羊皮紙", 0.34f, 0.98f, 0.1f, V(1.02f, 0.9f, 0.74f), V(1.1f, 0.99f, 0.78f), V(0.03f, 0.021f, 0.01f)),
            new Look("北境寒霜", 0.58f, 1.06f, 0.15f, V(0.76f, 0.93f, 1.18f), V(0.93f, 1f, 1.08f), V(0.004f, 0.012f, 0.026f)),
            new Look("燭光金輝", 0.92f, 1.06f, 0f, V(0.96f, 0.9f, 0.84f), V(1.13f, 1f, 0.78f), V(0.012f, 0.006f, 0f)),
            new Look("血色戰場", 0.36f, 1.2f, 1f, V(1.04f, 0.86f, 0.88f), V(1.05f, 0.93f, 0.88f), V(0.022f, 0.004f, 0.004f)),
            new Look("迷霧森林", 0.62f, 0.9f, 0.1f, V(0.88f, 1.02f, 0.94f), V(0.97f, 1.03f, 0.92f), V(0.024f, 0.036f, 0.03f)),
            new Look("黑白史詩", 0f, 1.24f, 0f, V(1f, 1f, 1.02f), V(1.02f, 1f, 0.98f), V(0.004f, 0.004f, 0.006f)),
            new Look("暗夜月光", 0.42f, 1.1f, 0.2f, V(0.56f, 0.68f, 0.98f), V(0.6f, 0.71f, 0.92f), V(0f, 0.006f, 0.02f))
        };
        static readonly int A = Shader.PropertyToID("_GrA"), S = Shader.PropertyToID("_GrS"), H = Shader.PropertyToID("_GrH"), Lf = Shader.PropertyToID("_GrL"), Vg = Shader.PropertyToID("_GrV");
        public static void Apply(Material m)
        {
            var s = G.hud ? G.hud.save : null; if (s == null) return; int i = Mathf.Clamp(s.filter, 0, All.Length - 1); var k = All[i]; var a = k.a; a.w = i == 0 ? 0 : Mathf.Clamp01(s.filterK);
            m.SetVector(A, a); m.SetVector(S, k.s); m.SetVector(H, k.h); m.SetVector(Lf, k.l); m.SetVector(Vg, new Vector4(Mathf.Clamp01(s.filterV), Mathf.Clamp01(s.filterG), 0, 0));
        }
    }
}
