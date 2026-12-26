using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Medieval
{
    /// 將 WorldMap 的資料轉成地形網格（48x48 塊，每塊 128 公尺）
    public static class TerrainView
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vtx { public Vector3 p; public uint n; public Color32 w0; public Color32 w1; public Color32 ex; }

        const int Q = 32;
        // 與建築分層，避免只查建築的射線（遮蔽、音效等）也命中地形。
        public const int TerrainLayer = 8;
        public static readonly int Chunks = (WorldMap.N - 1) / Q;

        static uint PackN(Vector3 n)
        {
            unchecked
            {
                uint x = (byte)(sbyte)Mathf.RoundToInt(n.x * 127), y = (byte)(sbyte)Mathf.RoundToInt(n.y * 127), z = (byte)(sbyte)Mathf.RoundToInt(n.z * 127);
                return x | (y << 8) | (z << 16);
            }
        }

        public static IEnumerator Build(Transform root, Material mat, System.Action<float> progress)
        {
            var layout = new[] {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4) };
            int w = Q + 1, N = WorldMap.N;
            var idx = new ushort[Q * Q * 6];
            int k = 0;
            for (int z = 0; z < Q; z++) for (int x = 0; x < Q; x++)
                {
                    int i = z * w + x;
                    idx[k++] = (ushort)i; idx[k++] = (ushort)(i + w); idx[k++] = (ushort)(i + w + 1);
                    idx[k++] = (ushort)i; idx[k++] = (ushort)(i + w + 1); idx[k++] = (ushort)(i + 1);
                }
            var vs = new Vtx[w * w];
            float C = WorldMap.Cell;
            float next = Time.realtimeSinceStartup + 0.02f;
            for (int cz = 0; cz < Chunks; cz++)
            {
                for (int cx = 0; cx < Chunks; cx++)
                {
                    float lo = 9999, hi = -9999;
                    var org = new Vector3(cx * Q * C - WorldMap.Half, 0, cz * Q * C - WorldMap.Half);
                    for (int z = 0; z < w; z++) for (int x = 0; x < w; x++)
                        {
                            int gx = cx * Q + x, gz = cz * Q + z, g = gz * N + gx;
                            float h = WorldMap.H[g];
                            if (h < lo) lo = h; if (h > hi) hi = h;
                            float dx = WorldMap.H[gz * N + Mathf.Min(N - 1, gx + 1)] - WorldMap.H[gz * N + Mathf.Max(0, gx - 1)];
                            float dz = WorldMap.H[Mathf.Min(N - 1, gz + 1) * N + gx] - WorldMap.H[Mathf.Max(0, gz - 1) * N + gx];
                            var n = new Vector3(-dx, 2 * C, -dz).normalized;
                            float v = Noise.N(gx / 9f, gz / 9f, 90) * 0.6f + Noise.N(gx / 31f, gz / 31f, 91) * 0.4f;
                            vs[z * w + x] = new Vtx { p = new Vector3(x * C, h, z * C), n = PackN(n), w0 = WorldMap.W0[g], w1 = WorldMap.W1[g], ex = new Color32(WorldMap.Forest[g], (byte)(v * 255), 0, 0) };
                        }
                    if (hi < -14) continue;
                    var m = new Mesh { name = "地形" };
                    m.SetVertexBufferParams(vs.Length, layout);
                    m.SetVertexBufferData(vs, 0, 0, vs.Length);
                    m.SetIndexBufferParams(idx.Length, IndexFormat.UInt16);
                    m.SetIndexBufferData(idx, 0, 0, idx.Length);
                    m.subMeshCount = 1;
                    m.SetSubMesh(0, new SubMeshDescriptor(0, idx.Length));
                    m.bounds = new Bounds(new Vector3(Q * C / 2, (lo + hi) / 2, Q * C / 2), new Vector3(Q * C, hi - lo + 1, Q * C));
                    var go = new GameObject("地形 " + cx + "," + cz) { layer = TerrainLayer };
                    go.transform.SetParent(root, false);
                    go.transform.position = org;
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    // 趁網格仍可讀，直接用與 WorldMap.Height 相同的三角形建立碰撞。
                    go.AddComponent<MeshCollider>().sharedMesh = m;
                    m.UploadMeshData(true);
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
                if (Time.realtimeSinceStartup > next)
                {
                    progress((cz + 1f) / Chunks);
                    yield return null;
                    next = Time.realtimeSinceStartup + 0.03f;
                }
            }
        }
    }
}
