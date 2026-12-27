using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 全圖火焰：所有 SB.Fire 登記的火源（火把/營火/火盆/壁爐）統一繪製。
    /// 一個 draw call 的 billboard quad，PixelFlame shader 做程序化火舌+火星；
    /// 光源閃爍由 Lamps 系統既有的燈火閃爍負責。
    public class Flames : MonoBehaviour
    {
        public static readonly List<Vector4> All = new List<Vector4>(); // xyz 位置, w 大小
        static Flames inst;
        const int Max = 512;
        readonly Vector4[] dat = new Vector4[Max];
        Texture2D td; Mesh mesh; Material mat;

        public static void Add(Vector3 pos, float size)
        {
            All.Add(new Vector4(pos.x, pos.y, pos.z, size));
            if (!inst) inst = new GameObject("火焰").AddComponent<Flames>();
        }

        void Awake()
        {
            td = new Texture2D(Max, 1, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, name = "FlameDat" };
            var v = new Vector3[Max * 4]; var uv = new Vector2[Max * 4]; var ix = new int[Max * 6];
            for (int i = 0; i < Max; i++)
            {
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = new Vector3(i, 0, 0); uv[i * 4 + k] = new Vector2(k == 1 || k == 2 ? 1 : -1, k >= 2 ? 1 : -1); }
                int o = i * 4, j = i * 6; ix[j] = o; ix[j + 1] = o + 1; ix[j + 2] = o + 2; ix[j + 3] = o; ix[j + 4] = o + 2; ix[j + 5] = o + 3;
            }
            mesh = new Mesh { name = "火焰", vertices = v, uv = uv, triangles = ix, bounds = new Bounds(Vector3.zero, Vector3.one * 20000) };
            mat = new Material(Shader.Find("Medieval/PixelFlame"));
        }

        void OnDestroy() { if (td) Destroy(td); if (mesh) Destroy(mesh); if (mat) Destroy(mat); if (inst == this) inst = null; }

        void LateUpdate()
        {
            if (!G.cam || !G.cam.cam || All.Count == 0) return;
            var focus = G.cam.cam.transform.position;
            int n = 0;
            for (int i = 0; i < All.Count && n < Max; i++)
            {
                var f = All[i];
                float dx = f.x - focus.x, dz = f.z - focus.z;
                float reach = 240 + f.w * 60;
                if (dx * dx + dz * dz > reach * reach) continue;
                dat[n++] = f;
            }
            if (n == 0) return;
            td.SetPixelData(dat, 0); td.Apply(false);
            mat.SetTexture("_FlameDat", td);
            mat.SetFloat("_FlameCount", n);
            Graphics.DrawMesh(mesh, Matrix4x4.identity, mat, G.LayerGrass, G.cam.cam, 0, null, false, false);
        }
    }
}
