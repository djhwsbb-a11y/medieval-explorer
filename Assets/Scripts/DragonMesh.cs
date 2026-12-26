using System;
using UnityEngine;

namespace Medieval
{
    /// 龍的雕塑網格：身體（26 根骨頭）、頭、下顎。lips＝腹色、blush＝角 1~2 / 牙 3 / 口腔 4、sock＝深色
    public static class DragonMesh
    {
        public static BodyMesh Body, Head, Jaw;
        public static readonly string[] Bones = { "body", "neck0", "neck1", "neck2", "neck3", "neck4", "head", "tail0", "tail1", "tail2", "tail3", "tail4", "tail5", "tail6", "tail7", "upBL", "loBL", "ftBL", "upBR", "loBR", "ftBR", "wingL", "elbL", "handL", "wingR", "elbR", "handR" };
        static readonly float[] Z = { -11.7f, -3.5f, -2.75f, -1.4f, .1f, .9f, 1.6f, 2.2f, 2.7f, 3.4f, 7.35f }, C = { .02f, .03f, .05f, .02f, .06f, .10f, .27f, .47f, .60f, .63f, .62f };
        public static float Cy(float z) { if (z <= Z[0]) return C[0]; for (int i = 1; i < Z.Length; i++) if (z <= Z[i]) return C[i - 1] + (C[i] - C[i - 1]) * (z - Z[i - 1]) / (Z[i] - Z[i - 1]); return C[C.Length - 1]; }
        public static void Load(byte[] d) { int o = 4; Body = Read(d, ref o); Head = Read(d, ref o); Jaw = Read(d, ref o); }
        public static BodyMesh Read(byte[] d, ref int o)
        {
            {
                int nv = BitConverter.ToUInt16(d, o), nt = BitConverter.ToUInt16(d, o + 2); o += 4; var f = new float[nv * 15]; Buffer.BlockCopy(d, o, f, 0, nv * 60); o += nv * 60; var m = new BodyMesh { uv = new Vector2[nv], ao = new float[nv], w = new float[nv, 3], b = new byte[nv, 3], reg = new byte[nv], lips = new float[nv], blush = new float[nv], sock = new float[nv], t = new ushort[nt * 3] }; m.p = m.p2 = new Vector3[nv]; m.n = m.n2 = new Vector3[nv];
                for (int i = 0; i < nv; i++) { int k = i * 15; m.p[i] = new Vector3(f[k], f[k + 1], f[k + 2]); m.n[i] = new Vector3(f[k + 3], f[k + 4], f[k + 5]); m.uv[i] = new Vector2(f[k + 6], f[k + 7]); m.ao[i] = f[k + 8]; m.lips[i] = f[k + 9]; m.blush[i] = f[k + 10]; m.sock[i] = f[k + 11]; for (int j = 0; j < 3; j++) m.w[i, j] = f[k + 12 + j]; m.reg[i] = 5; }
                Buffer.BlockCopy(d, o, m.b, 0, nv * 3); o += nv * 3; Buffer.BlockCopy(d, o, m.t, 0, nt * 6); o += nt * 6; return m;
            }
        }
    }

    /// 馬：依解剖比例雕刻的連續外皮（身體座標，骨架原點離地 1.27）
    public static class HorseMesh
    {
        public static BodyMesh Body; public static Vector3[] H; static float[,] side;
        public static readonly string[] Bones = { "body", "neck", "head", "upFL", "loFL", "ftFL", "upFR", "loFR", "ftFR", "upBL", "loBL", "ftBL", "upBR", "loBR", "ftBR" };
        public static readonly Vector3 HP = new Vector3(0, .872f, 1.085f); static readonly float C = Mathf.Cos(37 * Mathf.Deg2Rad), S = Mathf.Sin(37 * Mathf.Deg2Rad);
        public static void Load(byte[] d)
        {
            int o = 4; Body = DragonMesh.Read(d, ref o); int n = Body.p.Length; H = new Vector3[n]; for (int i = 0; i < n; i++) { var p = Body.p[i] - HP; var q = new Vector3(p.x, p.y * C + p.z * S, -p.y * S + p.z * C); if (q.z > .12f) q.z = .12f + (q.z - .12f) / .9f; H[i] = q; }
            side = new float[60, 60]; for (int i = 0; i < n; i++) { var p = Body.p[i]; int a = (int)((p.y + .2f) / .025f), b = (int)((p.z - .1f) / .025f); for (int u = -1; u <= 1; u++) for (int v = -1; v <= 1; v++) if (a + u >= 0 && a + u < 60 && b + v >= 0 && b + v < 60) side[a + u, b + v] = Mathf.Max(side[a + u, b + v], Mathf.Abs(p.x)); }
        }
        /// 頸部在 (y,z) 處的半寬
        public static float Side(float y, float z) { int a = Mathf.Clamp((int)((y + .2f) / .025f), 0, 59), b = Mathf.Clamp((int)((z - .1f) / .025f), 0, 59); return side[a, b]; }
        public static Vector3 N(int i) { var p = Body.n[i]; return new Vector3(p.x, p.y * C + p.z * S, -p.y * S + p.z * C); }
        /// 點到折線的距離（側面投影）
        public static float Line(float y, float z, params float[] q) { float m = 9; for (int i = 0; i + 3 < q.Length; i += 2) { float ay = q[i], az = q[i + 1], dy = q[i + 2] - ay, dz = q[i + 3] - az, t = Mathf.Clamp01(((y - ay) * dy + (z - az) * dz) / (dy * dy + dz * dz)); dy = y - ay - dy * t; dz = z - az - dz * t; m = Mathf.Min(m, Mathf.Sqrt(dy * dy + dz * dz)); } return m; }
    }
}
