using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 全域共用參考
    public static class G
    {
        public static Material mat, matView, matGrass, matTerrain, matWater, matParticle, matGrassFar;
        public static Transform world;
        public static CameraRig cam;
        public static Player player;
        public static SkyCycle sky;
        public static Vegetation veg;
        public static Hud hud;
        public static Sfx sfx;
        public static Life life;
        public static Effects fx;
        public static Lamps lamps;
        public static bool Playing;   // 可操作角色
        public static bool Ready;
        public const int LayerGrass = 1, LayerActor = 2, LayerWater = 4; // 內建圖層

        public static readonly List<Interact> interacts = new List<Interact>();
        public static readonly List<Mount> mounts = new List<Mount>();

        public static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }
        public static float Damp(float k) { return 1 - Mathf.Exp(-k * Time.deltaTime); }
    }

    public class Interact
    {
        public System.Func<Vector3> pos;
        public float radius = 2.6f;
        public float priority;             // 越大越優先（坐騎優先於交談）
        public System.Func<string> label;   // 回傳 null 表示目前不可互動
        public System.Action act;
    }
}
