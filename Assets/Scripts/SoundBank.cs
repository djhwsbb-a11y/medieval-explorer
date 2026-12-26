using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 一組同類的錄音：每次輪流播放不同的一段，避免聽起來重複
    public class Snd
    {
        public string id; public AudioClip[] c; public float gain = 1, jit = .05f; int last = -1;
        public AudioClip Next() { if (c == null || c.Length == 0) return null; int i = c.Length == 1 ? 0 : UnityEngine.Random.Range(0, c.Length); if (i == last) i = (i + 1) % c.Length; last = i; return c[i]; }
    }
    public enum Surf { Grass, Dirt, Stone, Wood, Snow, Sand, Leaves, Water }

    /// 真實錄音庫（CC0），以 IMA ADPCM 壓縮存放
    public static class SoundBank
    {
        static readonly int[] St = { 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767 };
        static readonly int[] Ix = { -1, -1, -1, -1, 2, 4, 6, 8 }; public static int Rate; static readonly List<KeyValuePair<string, float[]>> raw = new List<KeyValuePair<string, float[]>>(); static readonly Dictionary<string, Snd> all = new Dictionary<string, Snd>();
        /// 可在背景執行緒解碼
        public static void Decode(byte[] d)
        {
            raw.Clear(); Rate = BitConverter.ToInt32(d, 4); int n = BitConverter.ToUInt16(d, 8), o = 10; for (int q = 0; q < n; q++)
            {
                int nl = d[o], len = BitConverter.ToInt32(d, o + 1); o += 5; var nm = System.Text.Encoding.ASCII.GetString(d, o, nl); o += nl; var f = new float[len]; int p = 0, ix = 0;
                for (int k = 0; k < len; k++) { int b = d[o + (k >> 1)], c = (k & 1) == 1 ? b >> 4 : b & 15, s = St[ix], v = s >> 3; if ((c & 4) != 0) v += s; if ((c & 2) != 0) v += s >> 1; if ((c & 1) != 0) v += s >> 2; p += (c & 8) != 0 ? -v : v; p = p > 32767 ? 32767 : p < -32768 ? -32768 : p; ix += Ix[c & 7]; ix = ix < 0 ? 0 : ix > 88 ? 88 : ix; f[k] = p / 32768f; }
                o += len >> 1; raw.Add(new KeyValuePair<string, float[]>(nm, f));
            }
        }
        public static void Build()
        {
            all.Clear(); var g = new Dictionary<string, List<AudioClip>>(); foreach (var k in raw) { var c = AudioClip.Create(k.Key, k.Value.Length, 1, Rate, false); c.SetData(k.Value, 0); if (!g.TryGetValue(k.Key, out var l)) g[k.Key] = l = new List<AudioClip>(); l.Add(c); } foreach (var k in g) all[k.Key] = new Snd { id = k.Key, c = k.Value.ToArray() }; raw.Clear();
        }
        public static Snd Get(string id, float gain = 1, float jit = .05f) { if (!all.TryGetValue(id, out var s)) { Debug.LogWarning("缺少音效 " + id); return new Snd { id = id }; } s.gain = gain; s.jit = jit; return s; }
    }
}
