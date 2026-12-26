using UnityEngine;

namespace Medieval
{
    /// 日夜、天氣、霧與所有光線顏色
    public class SkyCycle : MonoBehaviour
    {
        public float hour = 8.2f;
        public float minutesPerDay = 24;
        public float night, golden, rain, overcast;
        public Vector3 sunDir, lightDir;
        public Light sun;
        public bool skip;              // 按住 T 快轉
        public float forceRain = -1;   // 測試用
        Material sky;
        float weatherT, rainTarget, cloudTarget;
        float regionFog = 1; public float wet;

        public void Init()
        {
            sky = new Material(Shader.Find("Medieval/PixelSky"));
            RenderSettings.skybox = sky; RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            var go = new GameObject("太陽"); go.transform.SetParent(transform);
            sun = go.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1; sun.shadowBias = 0.06f; sun.shadowNormalBias = 0.5f; sun.intensity = 1;
            RenderSettings.sun = sun; var vl = go.AddComponent<VolumeLight>(); vl.rig = G.cam; G.cam.vol = vl;
            weatherT = 150;
            Apply(0);
        }

        static float S(float a, float b, float x) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x)); }
        static Color C(float r, float g, float b) { return new Color(r, g, b, 1); }

        // Wind displacement is integrated so weather changes never teleport the clouds.
        double windTime;
        internal Vector3 BankDrift { get; private set; }
        void Update()
        {
            float dt = Time.deltaTime;
            hour += dt * 24f / (minutesPerDay * 60f) * (skip ? 60 : 1);
            if (hour >= 24) hour -= 24;
            weatherT -= dt * (skip ? 20 : 1);
            if (weatherT < 0)
            {
                float r = Random.value;
                rainTarget = r < 0.22f ? Random.Range(0.5f, 1f) : 0;
                cloudTarget = rainTarget > 0 ? 1 : r < 0.5f ? Random.Range(0.25f, 0.6f) : 0;
                weatherT = Random.Range(120, 300);
            }
            if (forceRain >= 0) { rainTarget = forceRain; cloudTarget = forceRain; }
            overcast = Mathf.MoveTowards(overcast, cloudTarget, dt * 0.05f);
            rain = Mathf.MoveTowards(rain, overcast > 0.7f ? rainTarget : 0, dt * 0.06f);
            wet = Mathf.MoveTowards(wet, rain > 0.15f ? 1 : 0, dt * (rain > 0.15f ? 0.06f : 0.012f) * (skip ? 10 : 1)); if (forceRain > 0.5f) wet = 1;
            windTime+=dt*(1+.35*overcast+.16*rain);
            float time=(float)windTime;
            var wind=new Vector4(10.4f*time+16*Mathf.Sin(time*.135f),4.9f*time+13*Mathf.Sin(time*.084f),time,0);
            Shader.SetGlobalVector("_CloudWind",wind);
            // The island lifts moving air. Its condensation zone meanders with the wind.
            BankDrift=new Vector3(119*Mathf.Sin(time*.049f)+31*Mathf.Sin(time*.113f),
                8*Mathf.Sin(time*.085f),72*Mathf.Sin(time*.063f)+27*Mathf.Sin(time*.037f));
            Apply(dt);
        }

        public void Apply(float dt)
        {
            float a = (hour - 6f) / 12.4f * Mathf.PI;
            sunDir = new Vector3(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.86f, -0.42f).normalized;
            float e = sunDir.y;
            float day = S(-0.10f, 0.26f, e);
            night = 1 - S(-0.14f, 0.10f, e);
            golden = S(-0.14f, 0.05f, e) * (1 - S(0.12f, 0.48f, e));
            bool moon = e < -0.02f;
            lightDir = moon ? -sunDir : sunDir;
            float oc = overcast;
            var sc = Color.Lerp(C(1.72f, 0.80f, 0.32f), C(1.20f, 1.05f, 0.80f), S(0.05f, 0.46f, e)) * (S(-0.02f, 0.13f, e) * 1.0f);
            var mc = C(0.26f, 0.35f, 0.54f) * S(0.02f, 0.22f, -e);
            var lc = (moon ? mc : sc) * (1 - oc * 0.66f);
            var amb = Color.Lerp(C(0.135f, 0.17f, 0.31f), C(0.34f, 0.42f, 0.56f), day) + C(0.12f, 0.03f, -0.02f) * golden;
            var ground = Color.Lerp(C(0.055f, 0.07f, 0.13f), C(0.22f, 0.22f, 0.21f), day) + C(0.05f, 0.015f, 0f) * golden;
            amb = Color.Lerp(amb, C(0.46f, 0.49f, 0.54f) * (0.25f + 0.75f * day), oc * 0.7f);
            var fog = Color.Lerp(C(0.075f, 0.11f, 0.21f), C(0.70f, 0.82f, 0.92f), day);
            fog = Color.Lerp(fog, C(0.93f, 0.66f, 0.50f), golden * 0.72f);
            fog = Color.Lerp(fog, C(0.60f, 0.65f, 0.70f) * (0.14f + 0.86f * day), oc * 0.8f);
            var fogSun = Color.Lerp(Color.Lerp(fog, C(1.0f, 0.95f, 0.80f), day), C(1.0f, 0.70f, 0.36f), golden) * (1 - oc * 0.35f);
            if (moon) fogSun = fog * 1.35f;
            var top = Color.Lerp(Color.Lerp(C(0.020f, 0.032f, 0.095f), C(0.17f, 0.40f, 0.78f), day), C(0.26f, 0.32f, 0.60f), golden * 0.45f);
            var mid = Color.Lerp(Color.Lerp(C(0.045f, 0.075f, 0.18f), C(0.42f, 0.66f, 0.92f), day), C(0.80f, 0.52f, 0.56f), golden * 0.6f);
            var grey = C(0.50f, 0.55f, 0.61f) * (0.10f + 0.9f * day);
            top = Color.Lerp(top, grey * 0.8f, oc * 0.85f); mid = Color.Lerp(mid, grey, oc * 0.85f);
            var cl = Color.Lerp(Color.Lerp(C(0.13f, 0.16f, 0.27f), C(1f, 1f, 1f), day), C(1f, 0.80f, 0.62f), golden * 0.8f) * (1 - oc * 0.28f);
            var cd = Color.Lerp(Color.Lerp(C(0.055f, 0.07f, 0.15f), C(0.66f, 0.76f, 0.88f), day), C(0.72f, 0.42f, 0.46f), golden * 0.75f) * (1 - oc * 0.30f);

            // 清晨與黃昏的薄霧；沼澤與雪山更濃
            float target = 1;
            if (G.cam && WorldMap.H != null && G.Ready)
            {
                var p = G.cam.focus; float up = Mathf.Clamp01((p.y - 20) / 160);
                target = 1 + WorldMap.SwampMask(p.x, p.z) * 5.5f * (1 - up);
                if (p.z > 1300) target += 0.5f;
            }
            regionFog = Mathf.Lerp(regionFog, target, dt <= 0 ? 1 : 1 - Mathf.Exp(-0.4f * dt));
            float morning = Mathf.Exp(-Mathf.Pow((hour - 6.6f) / 1.3f, 2));
            if (G.cam) G.cam.mist = (0.05f + night * 0.30f + morning * 0.85f + golden * 0.12f + rain * 0.35f) * (0.7f + 0.3f * regionFog);
            float dens = 0.000255f * (1 + golden * 0.25f + morning * 0.9f + rain * 1.7f + night * 0.25f) * regionFog;

            Shader.SetGlobalVector("_SunDirW", lightDir); Shader.SetGlobalVector("_SunColor", lc);
            Shader.SetGlobalVector("_AmbSky", amb); Shader.SetGlobalVector("_AmbGround", ground);
            Shader.SetGlobalVector("_PixFogCol", fog); Shader.SetGlobalVector("_PixFogSun", fogSun);
            Shader.SetGlobalVector("_PixFog", new Vector4(dens, 0.0042f, 0.97f, 0));
            Shader.SetGlobalFloat("_PixNight", night); Shader.SetGlobalFloat("_PixTime", Time.time); Shader.SetGlobalFloat("_Overcast", overcast); Shader.SetGlobalFloat("_WetGround", wet);
            Shader.SetGlobalFloat("_Showers",rain);
            Vector3 eye=G.player?G.player.transform.position+Vector3.up*1.35f:Vector3.zero;
            Shader.SetGlobalVector("_Shelter",new Vector4(eye.x,eye.y,eye.z,G.sfx?G.sfx.Indoor:0));
            sky.SetVector("_SkyTop", top); sky.SetVector("_SkyMid", mid); sky.SetVector("_CloudCol", cl); sky.SetVector("_CloudDark", cd); sky.SetVector("_SunPosDir", sunDir);
            sun.transform.rotation = Quaternion.LookRotation(-lightDir);
            RenderSettings.ambientLight = amb;
            if (G.cam) { G.cam.rayColor = Color.Lerp(C(1f, 0.92f, 0.70f), C(1f, 0.62f, 0.30f), golden) * (moon ? 0 : (0.22f + 0.42f * golden) * (1 - oc) * S(-0.04f, 0.06f, e)); G.cam.sunDir = sunDir; G.cam.lightDir = lightDir; float vs = (moon ? 0.5f : 1f) * (1 - oc * 0.75f) * (1 + golden * 1.1f + morning * 1.0f); G.cam.volColor = new Vector4(lc.r * vs * 0.42f, lc.g * vs * 0.42f, lc.b * vs * 0.42f, 0.30f); }
        }

        public string Clock() { int h = (int)hour; int m = (int)((hour - h) * 60) / 10 * 10; return h.ToString("00") + ":" + m.ToString("00"); }
    }
}
