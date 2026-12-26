using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 粒子效果：塵土、水花、龍火、天氣、落葉、螢火蟲
    public class Effects : MonoBehaviour
    {
        ParticleSystem dust, splash, rain, snow, leaves, glow, mist, ring, crown, spark, flash, blood, gush, flake;
        /// shape 見 PixelParticle：1 煙塵 2 雪花 3 水滴 4 絲線 5 漣漪 6 水冠 7 落葉 8 星芒 9 衝擊環；add 為加亮混合
        static Material Mt(int shape, float px, bool lit, bool add) { var m = new Material(G.matParticle) { name = "粒子" + shape }; m.SetFloat("_Shape", shape); m.SetFloat("_Px", px); m.SetFloat("_Lit", lit ? 1 : 0); m.SetFloat("_Src", 5); m.SetFloat("_Dst", add ? 1 : 10); return m; }
        ParticleSystem Make(string n, int max, float grav, Transform parent = null, Material mt = null)
        {
            var go = new GameObject(n); go.transform.SetParent(parent ? parent : transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.gravityModifier = grav; m.playOnAwake = false; m.loop = true;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mt ? mt : G.matParticle; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; go.layer = G.LayerGrass; r.maxParticleSize = 2;
            return ps;
        }
        static void Fade(ParticleSystem ps, float a0, float a1) { var c = ps.colorOverLifetime; c.enabled = true; c.color = Grad(Color.white, Color.white, a0, a1); }
        static void Grow(ParticleSystem ps, float a, float b) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, a, 0, (b - a) * 2), new Keyframe(1, b, 0, 0))); }
        static void Streak(ParticleSystem ps, float v, float l) { var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = v; r.lengthScale = l; }
        static Gradient Grad(Color a, Color b, float a0, float a1)
        {
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(a0, 0), new GradientAlphaKey(a1, 1) }); return g;
        }
        static void Box(ParticleSystem ps, Vector3 size, float rate)
        {
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size; var em = ps.emission; em.enabled = true; em.rateOverTime = rate; ps.Play();
        }
        public void Init()
        {
            dust = Make("塵土", 500, -0.05f, null, Mt(1, 16, true, false)); var c = dust.colorOverLifetime; c.enabled = true; c.color = Grad(Color.white, Color.white, 0.8f, 0); Grow(dust, .55f, 1.7f);
            mist = Make("水霧", 260, 0.12f, null, Mt(1, 16, true, false)); Fade(mist, .55f, 0); Grow(mist, .5f, 2.2f);
            ring = Make("漣漪", 260, 0, null, Mt(5, 40, true, false)); ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard; Fade(ring, .75f, 0); Grow(ring, .12f, 1);
            crown = Make("水冠", 500, 0, null, Mt(6, 20, true, false)); { var cr = crown.GetComponent<ParticleSystemRenderer>(); cr.renderMode = ParticleSystemRenderMode.VerticalBillboard; cr.pivot = new Vector3(0, .5f, 0); } Fade(crown, .85f, 0); Grow(crown, .35f, 1);
            spark = Make("火花", 420, 1.5f, null, Mt(4, 64, false, true)); Streak(spark, .030f, 1.2f); { var sc = spark.colorOverLifetime; sc.enabled = true; sc.color = Grad(new Color(1, .95f, .75f), new Color(1, .32f, .06f), 1, 0); var li = spark.limitVelocityOverLifetime; li.enabled = true; li.dampen = .10f; li.limit = 3; var co = spark.collision; co.enabled = true; co.type = ParticleSystemCollisionType.World; co.mode = ParticleSystemCollisionMode.Collision3D; co.collidesWith = 1; co.bounce = .4f; co.dampen = .35f; co.quality = ParticleSystemCollisionQuality.Medium; }
            flash = Make("星芒", 24, 0, null, Mt(8, 48, false, true)); Fade(flash, 1, 0); Grow(flash, .5f, 1.15f);
            blood = Make("血滴", 900, 1.3f, null, Mt(11, 12, true, false)); Streak(blood, .020f, 1.25f); gush = Make("血柱", 160, 1.1f, null, Mt(12, 28, true, false)); Streak(gush, .055f, 1.6f); Grow(gush, .6f, 1.5f); Fade(gush, 1, 0);
            splash = Make("水花", 700, 1.25f, null, Mt(3, 10, true, false)); Streak(splash, .018f, 1); flake = Make("碎片", 300, 1.3f, null, Mt(13, 12, true, false)); { var fr = flake.rotationOverLifetime; fr.enabled = true; fr.z = new ParticleSystem.MinMaxCurve(-9, 9); }
            rain = Make("雨", 3000, 0, null, Mt(4, 96, true, false)); var m = rain.main; m.startLifetime = 0.75f; m.startSpeed = 0; m.startSize = 0.05f; m.startColor = new Color(0.80f, 0.88f, 1f, 0.42f);
            var v = rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = -2; v.y = -26; v.z = 1; var rr = rain.GetComponent<ParticleSystemRenderer>(); rr.renderMode = ParticleSystemRenderMode.Stretch; rr.velocityScale = 0.045f; rr.lengthScale = 1; Box(rain, new Vector3(44, 1, 44), 0);
            snow = Make("雪", 2400, 0, null, Mt(2, 24, true, false)); m = snow.main; m.startLifetime = 7; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.17f); m.startColor = new Color(1, 1, 1, 0.95f); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6); { var sr = snow.rotationOverLifetime; sr.enabled = true; sr.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f); var no = snow.noise; no.enabled = true; no.strength = .55f; no.frequency = .28f; } v = snow.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-1.6f, 0.4f); v.y = new ParticleSystem.MinMaxCurve(-2.6f, -1.6f); v.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.8f); Box(snow, new Vector3(46, 2, 46), 0);
            leaves = Make("落葉", 300, 0, null, Mt(7, 14, true, false)); m = leaves.main; m.startLifetime = 9; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.30f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.86f, 0.42f, 0.16f), new Color(0.94f, 0.68f, 0.26f)); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6); v = leaves.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(0.3f, 1.8f); v.y = new ParticleSystem.MinMaxCurve(-1.5f, -0.8f); v.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.9f); var ro = leaves.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-2, 2); Box(leaves, new Vector3(44, 4, 44), 0);
            glow = Make("螢火", 220, 0, null, Mt(8, 14, false, true)); m = glow.main; m.startLifetime = 5; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f); m.startColor = new Color(0.85f, 1f, 0.45f, 1); v = glow.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f); v.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.4f); v.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f); c = glow.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(0.2f, 0.55f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) }); c.color = g; Box(glow, new Vector3(36, 3, 36), 0);
        }
        public ParticleSystem MakeFire(Transform mouth)
        {
            var ps = Make("龍火", 700, -0.12f, mouth, Mt(1, 18, false, false)); var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f); m.startSpeed = new ParticleSystem.MinMaxCurve(24, 32); m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6);
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 7; sh.radius = 0.12f; var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.7f, 3.6f), new Keyframe(1, 2.2f)));
            var c = ps.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1, 0.96f, 0.66f), 0), new GradientColorKey(new Color(1, 0.66f, 0.16f), 0.3f), new GradientColorKey(new Color(0.88f, 0.26f, 0.10f), 0.7f), new GradientColorKey(new Color(0.24f, 0.18f, 0.18f), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0, 1) }); c.color = g;
            var iv = ps.inheritVelocity; iv.enabled = true; iv.mode = ParticleSystemInheritVelocityMode.Initial; iv.curve = 1; var em = ps.emission; em.rateOverTime = 170; em.enabled = false; ps.Play(); return ps;
        }
        void Emit(ParticleSystem ps, Vector3 p, Vector3 v, float size, float life, Color c)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation = Random.value * 360 }; ps.Emit(e, 1);
        }
        public void Dust(Vector3 p, int n)
        {
            if ((p - G.cam.focus).sqrMagnitude > 90 * 90) return;
            Color32 w = WorldMap.W0At(p.x, p.z); var c = w.a > 90 ? new Color(0.94f, 0.96f, 1f) : w.g > 90 ? new Color(0.88f, 0.79f, 0.58f) : new Color(0.68f, 0.58f, 0.42f); c *= Mathf.Lerp(1, 0.28f, G.sky.night); c.a = 0.85f;
            float s = n > 12 ? 2.6f : 1; if (G.cam.firstPerson && (p - G.cam.cam.transform.position).sqrMagnitude < 6) { s *= 0.45f; c.a *= 0.5f; } for (int i = 0; i < n; i++) { var o = Random.insideUnitSphere; o.y = Mathf.Abs(o.y) * 0.4f; Emit(dust, p + o * 0.4f * s + Vector3.up * 0.12f, o * 2.2f * s + Vector3.up * 0.7f, Random.Range(0.12f, 0.3f) * s, Random.Range(0.4f, 0.9f), c); }
        }
        static Color WaterC(float a) { return new Color(0.84f, 0.93f, 1f, a); }
        /// 水花：水冠、飛濺的水滴、水霧，以及水面真正的波紋
        public void FountainSpray(Vector3 point,float scale)
        {
            float k=Mathf.Clamp(scale/7,.45f,1.35f);
            Emit(ring,point,Vector3.zero,.54f*k,.58f,WaterC(.38f));
            for(int i=0;i<4;i++){
                var j=Random.insideUnitCircle;
                var velocity=new Vector3(j.x*.52f,Random.Range(.65f,1.48f),j.y*.52f)*k;
                Emit(splash,point,velocity,.033f*k,velocity.y*.16f,WaterC(.85f));
            }
        }
        public void Splash(Vector3 p, int n)
        {
            if ((p - G.cam.focus).sqrMagnitude > 110 * 110) return; float k = Mathf.Clamp(n / 6f, .4f, 2.6f); if (WorldMap.Height(p.x, p.z) < 0.02f) { Ripples.Add(p, .55f + .35f * k); Emit(ring, new Vector3(p.x, .035f, p.z), Vector3.zero, 1.5f * k, .8f + .2f * k, WaterC(.55f)); }
            Emit(crown, new Vector3(p.x, p.y, p.z), Vector3.zero, .42f * k, .26f + .05f * k, new Color(.86f, .94f, 1, .9f));
            for (int i = 0; i < n * 2; i++) { var o = Random.insideUnitCircle; float sp = Random.Range(.7f, 1.7f) * Mathf.Sqrt(k); Emit(splash, p + new Vector3(o.x, .05f, o.y) * .14f * k, new Vector3(o.x * 1.7f, Random.Range(1.6f, 3.6f), o.y * 1.7f) * sp, Random.Range(0.025f, 0.075f) * (.8f + .3f * k), Random.Range(0.35f, 0.75f), WaterC(.95f)); }
            for (int i = 0; i < n / 3; i++) { var o = Random.insideUnitSphere; Emit(mist, p + new Vector3(o.x, .15f, o.z) * .3f * k, new Vector3(o.x * .7f, .7f + .5f * k, o.z * .7f), .32f * k, .7f, WaterC(.40f)); }
        }
        public void Ember(Vector3 p) { Emit(spark, p, Vector3.up * Random.Range(1.6f, 3.6f) + Random.insideUnitSphere * 1.1f, Random.Range(0.025f, 0.05f), Random.Range(0.4f, 1.0f), new Color(1.6f, 1.0f, 0.5f, 1)); }
        public void Chips(Vector3 p, Color c, int n) { for (int i = 0; i < n; i++) { var o = Random.insideUnitSphere; Emit(flake, p + o * 0.12f, o * 2.6f + Vector3.up * 1.8f, Random.Range(0.020f, 0.062f) * Mathf.Sqrt(Near(p)), Random.Range(0.4f, 0.8f), c * Random.Range(0.75f, 1.1f)); } }
        public void Sparkle(Vector3 p, Color c, int n) { for (int i = 0; i < n; i++) { var o = Random.insideUnitSphere; Emit(flash, p + o * .4f, o * .6f + Vector3.up * .8f, Random.Range(0.12f, 0.30f), Random.Range(0.4f, 0.9f), c); } }

        // ───── 打擊與格擋 ─────
        static float stopT; Lamps.Lamp pulse; float pulseT;
        /// 命中瞬間整個世界停頓極短的時間，讓力道有重量
        public static void Stop(float sec) { if (G.Playing) stopT = Mathf.Max(stopT, sec); }
        void Update()
        {
            if (stopT > 0) { stopT -= Time.unscaledDeltaTime; if (G.Playing) Time.timeScale = stopT > 0 ? .035f : 1; }
            if (pulse != null && pulseT > 0) { pulseT -= Time.unscaledDeltaTime; pulse.power = Mathf.Max(0, pulseT / .16f); }
            Bleeding(Time.deltaTime); Ripples.Tick(Time.deltaTime);
        }
        void Light(Vector3 p, Color c, float range) { if (pulse == null) pulse = G.lamps.Add(p, range, c, true); pulse.p = p; pulse.range = range; pulse.col = c; pulse.power = 1; pulseT = .16f; }
        void Sparks(Vector3 p, Vector3 dir, int n, float sp, float spread) { for (int i = 0; i < n; i++) { var v = (dir + Random.insideUnitSphere * spread).normalized * sp * Random.Range(.35f, 1.15f) + Vector3.up * Random.Range(0, 1.8f); Emit(spark, p, v, Random.Range(.018f, .048f) * Mathf.Sqrt(Near(p)), Random.Range(.18f, .62f), new Color(1.7f, 1.35f, .85f, 1)); } }
        /// mat：0 肉 1 骨 2 金屬 3 木 4 石；dir 為揮砍方向；gore 出血量；on 為受傷的身體（傷口會繼續噴一下）
        public void Hit(Vector3 p, Vector3 dir, int mat, float power, float gore = 0, Transform on = null, bool kill = false)
        {
            var to = (G.cam.cam.transform.position - p).normalized;
            if (mat == 2 || mat == 4) { Emit(flash, p + to * .1f, Vector3.zero, .30f * power * Near(p), .05f, new Color(1.6f, 1.3f, .85f, 1)); Sparks(p, (dir + to * .5f).normalized, (int)(24 * power), 6.5f, .6f); Light(p, new Color(1.8f, 1.2f, .6f), 4.5f); if (mat == 4) Chips(p, new Color(.55f, .53f, .50f), 10); }
            else if (mat != 0) Chips(p, mat == 1 ? new Color(.88f, .84f, .72f) : new Color(.55f, .38f, .22f), (int)(18 * power));
            if (mat != 0 && mat != 2) for (int i = 0; i < 4; i++) Emit(dust, p + Random.insideUnitSphere * .12f, dir * .9f + Random.insideUnitSphere * .5f, .20f, .45f, mat == 1 ? new Color(.80f, .76f, .66f, .5f) : new Color(.62f, .55f, .46f, .45f));
            if (gore > 0) Bleed(p, dir, gore * power, on, kill);
        }

        // ───── 血 ─────
        class Wound { public Transform t; public Vector3 off, dir; public float age, life, pow, acc; }
        readonly List<Wound> wounds = new List<Wound>(); Stains stains; float bloodT;
        static Color Red(float k = 1) { return new Color(.30f, .012f, .010f, 1) * k + new Color(0, 0, 0, 1 - k); }
        /// 離眼睛很近的血滴與火花縮小，不會在畫面上變成一大顆
        static float Near(Vector3 p) { float d = (p - G.cam.cam.transform.position).magnitude; return Mathf.Clamp(d / 2.1f, .18f, 1); }
        void Drop(Vector3 p, Vector3 v, float size, float life) { Emit(blood, p, v, size * Near(p + v * .1f), life, Red(Random.Range(.65f, 1.2f))); }
        /// 切開的瞬間沿刀路甩出一片血，之後傷口隨心跳再噴幾下，落地的地方留下血跡
        public void Bleed(Vector3 p, Vector3 dir, float k, Transform on, bool kill)
        {
            if ((p - G.cam.focus).sqrMagnitude > 60 * 60) return; dir.Normalize(); var side = Vector3.Cross(dir, Vector3.up).normalized; var up = Vector3.Cross(side, dir);
            for (int i = 0; i < 12 * k; i++) { float a = Random.Range(-.34f, .34f); var v = (dir + side * a * .5f + up * a + Vector3.up * .22f) * Random.Range(2.6f, 6.2f); Emit(gush, p + dir * Random.Range(0, .12f), v, Random.Range(.05f, .11f) * Mathf.Sqrt(k) * Mathf.Sqrt(Near(p)), Random.Range(.22f, .42f), Red(Random.Range(.7f, 1.05f))); }
            for (int i = 0; i < 52 * k; i++) { float a = Random.Range(-.42f, .42f), f = Mathf.Pow(Random.value, 1.6f); var v = (dir + side * Random.Range(-.22f, .22f) + up * a + Vector3.up * .25f) * Mathf.Lerp(1.4f, 7.4f, f) + Random.insideUnitSphere * .5f; Drop(p + Random.insideUnitSphere * .06f, v, Mathf.Lerp(.052f, .014f, f) * Random.Range(.7f, 1.3f), Random.Range(.45f, .95f)); }
            for (int i = 0; i < 3 * k + 1; i++) Emit(mist, p + Random.insideUnitSphere * .05f, dir * Random.Range(.8f, 2.2f) + Random.insideUnitSphere * .3f, Random.Range(.12f, .24f), Random.Range(.18f, .34f), new Color(.34f, .02f, .018f, .75f));
            for (int i = 0; i < 9 * k; i++) Land(p, (dir + side * Random.Range(-.35f, .35f)) * Random.Range(.8f, 5.6f) + Vector3.up * Random.Range(.2f, 1.8f), Random.Range(.07f, .24f) * Mathf.Sqrt(k), false);
            if (on) { if (wounds.Count > 11) wounds.RemoveAt(0); wounds.Add(new Wound { t = on, off = on.InverseTransformPoint(p), dir = on.InverseTransformDirection((dir * .55f + (p - on.position - Vector3.up * (p.y - on.position.y)).normalized * .6f + Vector3.up * .35f).normalized), life = kill ? 2.4f : .95f, pow = Mathf.Clamp(k, .35f, 1.5f) * (kill ? 1.25f : 1) }); if (kill) Land(on.position + Vector3.up * .6f, Vector3.zero, 1.0f, true); }
        }
        void Land(Vector3 p, Vector3 v, float size, bool pool)
        {
            float g = 9.81f * 1.3f, h = Mathf.Max(.1f, p.y - WorldMap.Height(p.x, p.z)); if (h > 4) h = 1.4f; float t = (v.y + Mathf.Sqrt(Mathf.Max(0, v.y * v.y + 2 * g * h))) / g; var q = p + new Vector3(v.x, 0, v.z) * t * .8f; float y = WorldMap.Height(q.x, q.z); var n = WorldMap.Normal(q.x, q.z);
            if (Physics.Raycast(new Vector3(q.x, p.y + .4f, q.z), Vector3.down, out var hit, 6, 1) && hit.point.y > y - .05f) { if (hit.normal.y < .55f) return; y = hit.point.y; n = hit.normal; } if (y < 0) { Ripples.Add(q, .2f); return; }
            if (!stains) stains = Stains.Make(transform, Mt(10, 40, true, false)); stains.Add(new Vector3(q.x, y, q.z), n, size, pool ? .7f : t, pool);
        }
        void Bleeding(float dt)
        {
            for (int i = wounds.Count - 1; i >= 0; i--)
            {
                var w = wounds[i]; w.age += dt; if (!w.t || w.age > w.life) { wounds.RemoveAt(i); continue; } float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(w.age * 8.5f + .6f)), 1.5f), pr = w.pow * (1 - w.age / w.life) * (.18f + .82f * beat); w.acc += dt * 210 * pr; var p = w.t.TransformPoint(w.off); var d = w.t.TransformDirection(w.dir);
                while (w.acc > 1) { w.acc -= 1; var v = d * (1.0f + 3.0f * pr) * Random.Range(.8f, 1.12f) + Random.insideUnitSphere * .28f; Drop(p + d * .03f, v, Random.Range(.018f, .040f), Random.Range(.45f, .8f)); if (Random.value < .32f) Emit(gush, p + d * .05f, v, Random.Range(.035f, .070f) * Near(p), .28f, Red(.9f)); if (Random.value < .10f) Land(p, v, Random.Range(.05f, .13f), false); }
            }
        }
        /// 格擋：鋼鐵相碰的火花與瞬間亮光；完美格擋火花更多更亮
        public void Block(Vector3 p, Vector3 toward, bool perfect)
        {
            var cam = G.cam.cam.transform; float k = perfect ? 1.8f : 1; Emit(flash, p, Vector3.zero, .36f * k * Mathf.Sqrt(Near(p)), perfect ? .09f : .06f, new Color(1.7f, 1.35f, .85f, 1));
            Sparks(p, (toward + Vector3.up * .4f).normalized, (int)(40 * k), 7.5f * Mathf.Sqrt(k), .95f); Sparks(p, cam.right, (int)(9 * k), 5.5f, .5f); Sparks(p, -cam.right, (int)(9 * k), 5.5f, .5f); Light(p, new Color(2.2f, 1.5f, .8f), 7 * k); for (int i = 0; i < 3; i++) Emit(dust, p + Random.insideUnitSphere * .15f, toward * .6f + Random.insideUnitSphere * .5f, .16f, .5f, new Color(.6f, .57f, .54f, .30f));
        }

        // ───── 雨滴落地 ─────
        float dropAcc; void Drops(float k, bool north, float dt)
        {
            if (k < .05f || north) return; dropAcc += dt * 170 * k; var f = G.cam.cam.transform; int cnt = 0; while (dropAcc > 1 && cnt++ < 8)
            {
                dropAcc -= 1; var o = Random.insideUnitCircle * 13; var q = f.position + Vector3.ProjectOnPlane(f.forward, Vector3.up).normalized * 7 + new Vector3(o.x, 0, o.y); float g = WorldMap.Height(q.x, q.z), y = Mathf.Max(g, 0); if (Physics.Raycast(new Vector3(q.x, f.position.y + 16, q.z), Vector3.down, out var h, 40, 1) && h.point.y > y) { y = h.point.y; if (h.normal.y < .5f) continue; g = 9; }
                var p = new Vector3(q.x, y + .01f, q.z); if (g < 0) { Emit(crown, p, Vector3.zero, .10f, .16f, WaterC(.7f)); if (Random.value < .5f) Emit(splash, p, new Vector3(o.x * .03f, 1.5f, o.y * .03f), .022f, .28f, WaterC(.9f)); continue; }
                Emit(crown, p, Vector3.zero, Random.Range(.07f, .13f), .15f, WaterC(.62f)); for (int i = 0; i < 2; i++) { var u = Random.insideUnitCircle; Emit(splash, p, new Vector3(u.x * .8f, Random.Range(.8f, 1.6f), u.y * .8f), Random.Range(.010f, .020f), .24f, WaterC(.8f)); } if (Random.value < .25f) Emit(ring, p + Vector3.up * .015f, Vector3.zero, .30f, .35f, WaterC(.30f));
            }
        }
        /// 高速掠過水面的水霧（龍、游泳、騎馬）
        public void Spray(Vector3 p, Vector3 v, float k) { Emit(mist, p, v * .12f + Vector3.up * Random.Range(.6f, 1.8f) * k + Random.insideUnitSphere * .6f, Random.Range(.5f, 1.1f) * k, Random.Range(.5f, 1f), WaterC(.42f)); for (int i = 0; i < 2; i++) Emit(splash, p + Random.insideUnitSphere * .3f * k, v * .15f + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(1.5f, 4) * k, Random.Range(-1.5f, 1.5f)), Random.Range(.04f, .10f), Random.Range(.4f, .8f), WaterC(.9f)); }

        static void Rate(ParticleSystem ps, float r) { var e = ps.emission; e.rateOverTime = r; }
        void LateUpdate()
        {
            if (!G.Ready || !G.cam) return; var cp = G.cam.cam.transform.position; var f = cp + Vector3.ProjectOnPlane(G.cam.cam.transform.forward, Vector3.up) * 10;
            float alt = cp.y - WorldMap.Height(cp.x, cp.z); bool north = WorldMap.W0At(cp.x, cp.z).a > 80 || cp.z > 1450; float low = Mathf.Clamp01(1 - alt / 70);
            rain.transform.position = f + Vector3.up * 13; snow.transform.position = f + Vector3.up * 9; float gy = WorldMap.Height(f.x, f.z); leaves.transform.position = new Vector3(f.x, gy + 8, f.z); glow.transform.position = new Vector3(f.x, gy + 1.8f, f.z);
            Rate(rain, north ? 0 : G.sky.rain * 1700); Drops(G.sky.rain, north, Time.deltaTime); Shader.SetGlobalFloat("_RainK", north ? 0 : G.sky.rain); Rate(snow, north ? 40 + G.sky.rain * 160 : 0);
            Rate(leaves, WorldMap.AutumnMask(f.x, f.z) > 0.5f ? 22 * low : 0);
            bool sw = WorldMap.SwampMask(f.x, f.z) > 0.4f; Rate(glow, gy > 0 && !north ? (sw ? 34 : 14 * Mathf.Clamp01(WorldMap.ForestAt(f.x, f.z) * 4 + 0.25f)) * Mathf.Clamp01(G.sky.night * 1.5f - 0.3f) * low * (1 - G.sky.rain) : 0);
        }
    }

    public class Life : MonoBehaviour
    {
        class Agent
        {
            public Rig rig; public Transform t; public Vector3 home, goal; public float range, speed, heading, wait, phase, cur; public bool human, shy, active; public float elapsed; public string[] n; public HumanAnim ha; public QuadAnim qa; public int kind; public float graze; public float talk; public bool sit; public float legScale = 1; public bool guard; public string idle = "Idle";
        }
        readonly List<Agent> all = new List<Agent>(); readonly string[] legs = { "FL", "FR", "BL", "BR" }; int tick;
        class Flock { public Rig[] b; public Vector3 c, v; public float a, r, h; } readonly List<Flock> flocks = new List<Flock>();

        static readonly string[] Common = {
            "天氣真好，適合騎馬出去走走。", "森林裡有狼群，晚上特別兇，別一個人走太深。", "樹林邊有盜匪紮營，他們搶來的東西都鎖在箱子裡。", "沉月湖的神殿裡有個戴王冠的骷髏，去過的人都沒回來。", "巨魔出手很慢，看牠舉起棍子再翻滾就好。", "聽說北方雪山的山頂住著一條冰藍色的龍。", "吹一聲長哨，龍就會飛過來，按 2 試試看。", "把馬弄丟也沒關係，按 1 吹口哨牠就會來。",
            "天上那些浮島，只有騎龍才上得去。", "晚上走森林記得留意螢火蟲，很漂亮。", "東邊的平原種滿了小麥，風車轉個不停。", "有人在野外藏了四十多個寶箱，你找到幾個了？",
            "南邊港口的船就要出海了。", "東南方的霧沼有綠色的燈火，看了讓人心裡發毛。", "巨石陣的石頭會在夜裡發光，我親眼看過。", "西邊森林裡那棵古樹，比王城的塔還老。" };
        static readonly string[] CityT = { "歡迎來到艾登堡！順著大道走就是王座廳。", "城牆有階梯可以上去，上面風景最好。", "廣場的噴泉是石匠花了十年雕的。", "鐘聲響了，該回家吃飯了。" };
        static readonly string[] PortT = { "今天的魚特別新鮮！", "看到西邊的燈塔了嗎？夜裡全靠它。", "這片海往外游，什麼都沒有，只有海。" };
        static readonly string[] SnowT = { "把斗篷拉緊，山上的風會咬人。", "再往上走，就是龍的地盤了。", "爐火還旺著，進來暖暖手吧。" };

        public void Populate()
        {
            all.Clear(); flocks.Clear(); var r = new Rng(77); int[] tops = { 0xa85a48, 0x5a7aa8, 0x6a8a52, 0xb89048, 0x86649a, 0x4a7a7a, 0xc0b090 }, hair = { 0x5a3a24, 0x2e2420, 0xb06a30, 0xd8b060, 0x8a8a8a }, skin = { 0xf0c8a0, 0xe0b088, 0xb8845c, 0x8a5c40 };
            var defs = new RigDef[14]; for (int i = 0; i < 14; i++) defs[i] = Models.Human(new Look { dress = i % 3 == 0, apron = i % 6 == 0, top = tops[i % 7], pants = i % 2 == 0 ? 0x5a4a3c : 0x4a5058, hair = hair[i % 5], skin = skin[(i * 7) % 4], hat = i % 3 == 0 ? (i % 2 == 0 ? 0 : 3) : i % 4 == 1 ? 1 : i % 5 == 2 ? 3 : i % 7 == 4 ? 7 : 0, trim = 0xd8c8a0, beard = i % 3 == 0 ? 0 : i % 4 == 0 ? 2 : i % 2, hairStyle = i % 5 == 3 ? 1 : 0, bag = i % 4 == 2, armor = i % 7 == 5 ? 1 : 0, bulk = i % 3 == 0 ? 0.92f : 0.98f + i % 4 * 0.04f, cape = i % 6 == 5 ? 0x6a5a48 : -1 });
            var guard = Models.Human(Gear.Outfit(7)); var snowGuard = Models.Human(new Look { armor = 2, hat = 2, tabard = 0x3a5a90, trim = 0xd8e4f0, fur = 0xd8d4cc, weapon = Weapon.Halberd, cape = 0x3a5a90, emblem = 1, beard = 1 });
            foreach (var p in WorldMap.Pois)
            {
                int n = p.type == PoiType.City ? 0 : p.type == PoiType.Village || p.type == PoiType.Plains || p.type == PoiType.Port ? 10 : p.type == PoiType.Hamlet || p.type == PoiType.Mine ? 6 : p.type == PoiType.Abbey || p.type == PoiType.Fort ? 4 : p.type >= PoiType.Willow && p.type <= PoiType.Mirror ? 9 : p.type == PoiType.Inn ? 6 : p.type == PoiType.Swamp || p.type == PoiType.Lighthouse || p.type == PoiType.Observatory || p.type == PoiType.Graves ? 1 : 0;
                for (int i = 0; i < n; i++)
                {
                    float a = r.Next() * 6.28f, q = r.Range(6, p.type == PoiType.City ? 110 : p.r * 0.6f); var pos = new Vector3(p.x + Mathf.Cos(a) * q, 0, p.z + Mathf.Sin(a) * q); if (p.type == PoiType.City && r.Chance(0.6f)) pos = new Vector3(p.x + r.Range(-7, 7), 0, p.z + r.Range(-135, 30));
                    pos.y = WorldMap.Height(pos.x, pos.z); if (Blocked(pos)) { i -= r.Chance(0.9f) ? 1 : 0; continue; }
                    var lines = p.type == PoiType.City ? CityT : p.type == PoiType.Port || p.type == PoiType.Lighthouse ? PortT : p.type == PoiType.Fort || p.type == PoiType.Mine ? SnowT : null; Human(defs[r.Int(14)], pos, p.type == PoiType.City ? 30 : 22, lines, r, false);
                }
                if (p.type == PoiType.Fort) foreach (var g in new[] { new Vector3(-6, 0, -47), new Vector3(6, 0, -47), new Vector3(47, 0, 6), new Vector3(47, 0, -6) }) Human(snowGuard, p.Pos + g, 0, SnowT, r, true, g.x > 40 ? 90 : 180);
            }
            var an = new RigDef[4]; for (int i = 0; i < 4; i++) an[i] = Models.Animal(i);
            foreach (var pen in WorldBuilder.Pens) for (int i = 0; i < 8; i++) Animal(an[i < 5 ? 0 : 1], i < 5 ? 0 : 1, pen + new Vector3(r.Range(-8, 8), 0, r.Range(-8, 8)), 8, false, 0.9f);
            for (int t = 0; t < 4000 && all.Count < 330; t++)
            {
                float x = r.Range(-2600, 2600), z = r.Range(-2500, 1900); float h = WorldMap.Height(x, z); if (h < 4 || h > 170 || WorldMap.Normal(x, z).y < 0.9f || WorldMap.RoadAt(x, z) > 0.1f) continue; float f = WorldMap.ForestAt(x, z); bool near = false; foreach (var p in WorldMap.Pois) if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < p.r * p.r * 1.7f) near = true; if (near) continue;
                int kind = f > 0.2f ? (r.Chance(0.75f) ? 2 : 3) : r.Chance(0.5f) ? 2 : r.Chance(0.5f) ? 0 : 1; int n = kind == 3 ? 1 : 3 + r.Int(4); for (int i = 0; i < n; i++) Animal(an[kind], kind, new Vector3(x + r.Range(-9, 9), 0, z + r.Range(-9, 9)), 26, kind >= 2, kind == 2 ? 11 : kind == 3 ? 8 : 1);
            }
            var bw = Models.Bird(0xf4f4f8); var bd = Models.Bird(0x3a3a46);
            for (int i = 0; i < 9; i++) { var f = new Flock { b = new Rig[9], r = 30 + i * 4, h = 24 + i % 3 * 12, a = i }; for (int k = 0; k < 9; k++) { f.b[k] = (i % 2 == 0 ? bw : bd).Spawn("鳥", G.mat, transform); f.b[k].root.localScale = Vector3.one * 1.3f; } flocks.Add(f); }
            foreach(var a in all) a.t.gameObject.SetActive(false);
        }
        static bool Blocked(Vector3 p) { return Physics.CheckSphere(p + Vector3.up * 1.1f, 0.55f, 1); }

        Agent Human(RigDef d, Vector3 pos, float range, string[] lines, Rng r, bool guard, float yaw = 0)
        {
            var a = new Agent { rig = d.Spawn("居民", G.mat, transform), home = pos, goal = pos, range = range, speed = 1.35f, human = true, heading = guard ? yaw : r.Next() * 360, wait = r.Range(0, 6), n = lines, guard = guard }; a.t = a.rig.root; a.t.position = pos; a.t.rotation = Quaternion.Euler(0, a.heading, 0); a.ha = new HumanAnim(a.rig) { guard = guard }; { float ir = r.Next(); a.ha.idle = ir < 0.22f ? "FoldArms" : ir < 0.34f && !guard ? "Talk" : "Idle"; a.idle = a.ha.idle; } foreach (var h in new[] { "stow", "shieldB" }) a.rig.Active(h, !guard); foreach (var h in new[] { "heldR", "shieldH" }) a.rig.Active(h, guard); float s = r.Range(0.94f, 1.05f); a.ha.scale = s; a.t.localScale = Vector3.one * s; G.SetLayer(a.t, G.LayerActor); all.Add(a);
            G.interacts.Add(new Interact { pos = () => a.active ? a.t.position : a.home, radius = 2.4f, label = () => a.active && a.talk <= 0 ? "交談" : null, act = () => { a.talk = 5; if (a.rig.face) { a.rig.face.talk = 4; if (Random.value < .5f) a.rig.face.Cheer(2.5f); } var l = a.n != null && Random.value < 0.6f ? a.n : Common; G.hud.Say(l[Random.Range(0, l.Length)]); G.sfx.Play(G.sfx.talk, 0.45f, Random.Range(0.92f, 1.2f)); } });
            return a;
        }
        void Animal(RigDef d, int kind, Vector3 pos, float range, bool shy, float run)
        {
            pos.y = WorldMap.Height(pos.x, pos.z); if (pos.y < 1) return; var a = new Agent { rig = d.Spawn("動物", G.mat, transform), home = pos, goal = pos, range = range, speed = run, shy = shy, heading = Random.value * 360, wait = Random.value * 8 }; a.t = a.rig.root; a.t.position = pos; a.kind = kind; float s = Random.Range(0.9f, 1.12f); a.t.localScale = Vector3.one * s; a.qa = new QuadAnim(a.rig, Models.FootH(kind)) { scale = s }; G.SetLayer(a.t, G.LayerActor); all.Add(a);
        }

        readonly List<Agent> nearby=new List<Agent>();
        Vector3 lastOrigin; float refresh;
        void Update()
        {
            if(!G.Ready || Time.deltaTime<=0)return;
            float dt=Mathf.Min(Time.deltaTime,.08f); var f=G.cam.focus; ++tick;
            refresh-=dt;
            if(refresh<=0 || (f-lastOrigin).sqrMagnitude>64)
            {
                refresh=.36f; lastOrigin=f; nearby.Clear();
                foreach(var a in all)
                {
                    float r=(a.human?80:108)+(a.active?13:0);
                    bool on=(a.home-f).sqrMagnitude<(r+a.range+55)*(r+a.range+55) && (a.t.position-f).sqrMagnitude<r*r;
                    if(on!=a.active){a.active=on; a.elapsed=0; a.t.gameObject.SetActive(on); if(!on)a.talk=0;}
                    if(on) nearby.Add(a);
                }
            }
            for(int i=0;i<nearby.Count;i++)
            {
                var a=nearby[i]; float d2=(a.t.position-f).sqrMagnitude;
                int step=d2<18*18 ? 1 : d2<40*40 ? 2 : d2<65*65 ? 3 : 5;
                a.elapsed+=dt;
                if(a.elapsed<.16f && (tick+i)%step!=0)continue;
                Tick(a,a.elapsed,f);a.elapsed=0;
            }
            Birds(dt,f);
        }

        void Tick(Agent a, float dt, Vector3 f)
        {
            var p = a.t.position; var toP = G.player.transform.position - p; toP.y = 0; float dp = toP.magnitude; if (a.talk > 0) a.talk -= dt;
            float want = 0; bool flee = false;
            if (a.human && (a.talk > 0 || a.guard)) { if (dp < 5 && dp > 0.2f) a.heading = Mathf.LerpAngle(a.heading, Mathf.Atan2(toP.x, toP.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-5 * dt)); }
            else
            {
                if (a.shy && dp < (G.player.mount ? 26 : 13)) { a.goal = p - toP.normalized * 22 + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f)); a.wait = 0; flee = true; }
                var d = a.goal - p; d.y = 0;
                if (d.magnitude < 0.7f) { a.wait -= dt; if (a.wait < 0) { a.wait = Random.Range(2f, 9f); var o = Random.insideUnitCircle * a.range; var q = a.home + new Vector3(o.x, 0, o.y); q.y = WorldMap.Height(q.x, q.z); if (q.y > 1 && !Blocked(q)) a.goal = q; } }
                else
                {
                    float h = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; a.heading = Mathf.MoveTowardsAngle(a.heading, h, (flee ? 420 : 200) * dt); bool run = a.shy && dp < 34 && G.player != null && (flee || a.cur > 3); want = run ? a.speed : a.human ? a.speed : 0.8f; want *= Mathf.Clamp01(Mathf.Cos(Mathf.DeltaAngle(a.heading, h) * Mathf.Deg2Rad) + 0.1f);
                    if ((tick + a.GetHashCode()) % 15 == 0 && Physics.Raycast(p + Vector3.up * 0.9f, a.t.forward, 1.3f, 1)) { a.goal = p; a.wait = 0.3f; }
                }
            }
            if (!a.human && a.kind < 2 && dp < 40 && Random.value < dt * .035f) G.sfx.At(a.kind == 0 ? G.sfx.sheep : G.sfx.cow, p + Vector3.up, .75f, 1, 42);
            a.cur = Mathf.MoveTowards(a.cur, want, (a.human ? 5 : 16) * dt); var fw = Quaternion.Euler(0, a.heading, 0) * Vector3.forward; var np = p + fw * a.cur * dt; float gy = WorldMap.Height(np.x, np.z); if (!a.guard) { if (gy < 0.6f) { a.goal = a.home; np = p; gy = p.y; } np.y = gy; a.t.position = np; }
            a.t.rotation = Quaternion.Euler(0, a.heading, 0); float t = Time.time + a.home.x; float w;
            if (a.human)
            {
                var h = a.ha; h.idle = a.talk > 0 ? "Talk" : a.idle; float lk = dp < 7 ? Mathf.Clamp(Mathf.DeltaAngle(a.heading, Mathf.Atan2(toP.x, toP.z) * Mathf.Rad2Deg), -65, 65) : 0; if (Mathf.Abs(lk) > 64) lk = 0; h.lookYaw = Mathf.Lerp(h.lookYaw, lk, 1 - Mathf.Exp(-4 * dt)); h.Tick(dt, fw * a.cur, a.heading, HumanAnim.Mode.Ground, !a.guard || a.home.y - WorldMap.Height(a.home.x, a.home.z) < 0.3f);
                
            }
            else
            {
                var q = a.qa; w = Mathf.Clamp01(a.cur / 0.7f); q.Tick(dt, a.cur, a.heading, true); bool eat = w < 0.1f && Mathf.Repeat(t * 0.09f, 1) < 0.6f && dp > 12; a.graze = Mathf.MoveTowards(a.graze, eat ? 1 : 0, dt * 0.9f); float ge = Mathf.SmoothStep(0, 1, a.graze); bool alert = a.shy && dp < 34 && w < 0.2f;
                float down = a.kind == 2 ? 104 : a.kind == 3 ? 62 : 74; float look = alert ? Mathf.Clamp(Mathf.DeltaAngle(a.heading, Mathf.Atan2(toP.x, toP.z) * Mathf.Rad2Deg), -80, 80) : Mathf.Sin(t * 0.45f) * Mathf.Sin(t * 0.27f) * 40 * (1 - w) * (1 - ge); float nx = q.neckS.To(ge * down + q.Sin(2, 0.5f) * 3 * w * (1 - q.galK) + q.Sin(1, 2.2f) * 8 * q.galK + (alert ? -8 : 0), 1.5f, 0.75f, dt), ny = q.neckY.To(look, 1.6f, 0.7f, dt);
                a.rig.RotK("neck", 30, nx, ny * 0.6f); a.rig.RotK("head", 24, -ge * down * 0.28f + Mathf.Sin(t * 5) * 2.5f * ge - (nx - ge * down) * 0.6f, ny * 0.5f); float tz = q.tailY.To(Mathf.Sin(t * (a.kind == 1 ? 2.2f : 4)) * (a.kind == 1 ? 24 : 9) * Mathf.Max(0, Mathf.Sin(t * 0.4f)) + q.Sin(1) * 8 * w, 2, 0.45f, dt), tx = q.tail1.To((a.kind == 3 ? 24 : 0) * w + (alert && a.kind == 2 ? 95 : 0), 2, 0.5f, dt); a.rig.RotK("tail", 30, tx, 0, tz); a.rig.RotK("tail2", 30, tx * 0.2f, 0, tz * 0.8f); a.rig.Flush(dt);
                var n = WorldMap.Normal(np.x, np.z); a.t.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, n), 0.55f) * a.t.rotation;
            }
        }

        void Birds(float dt, Vector3 f)
        {
            bool on = G.sky.night < 0.6f && G.sky.rain < 0.4f;
            for (int i = 0; i < flocks.Count; i++)
            {
                var k = flocks[i]; if ((k.c - f).sqrMagnitude > 420 * 420) { var o = Random.insideUnitCircle.normalized * Random.Range(120, 330); k.c = f + new Vector3(o.x, 0, o.y); k.v = new Vector3(-o.x, 0, -o.y).normalized * 3 + Random.insideUnitSphere * 2; k.v.y = 0; }
                k.c += k.v * dt; float g = Mathf.Max(0, WorldMap.Height(k.c.x, k.c.z)); k.a += dt * 8.5f / k.r;
                for (int b = 0; b < k.b.Length; b++) { var rg = k.b[b]; if (rg.root.gameObject.activeSelf != on) rg.root.gameObject.SetActive(on); if (!on) continue; float a = k.a - b * 0.075f - (b % 2) * 0.04f, rr = k.r + (b % 3) * 2.4f; var p = new Vector3(k.c.x + Mathf.Cos(a) * rr, g + k.h + Mathf.Sin(a * 2 + b) * 1.8f, k.c.z + Mathf.Sin(a) * rr); rg.root.position = p; rg.root.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 20); float fk = Mathf.Clamp01(0.5f + 0.8f * Mathf.Sin(Time.time * 0.7f + b)), fp = Time.time * 10 + b * 1.7f + i, fl = Mathf.Sin(fp) * fk * 44 + 6, f2 = Mathf.Sin(fp - 1.1f) * fk * 38 - 6; rg.Rot("wL", 0, 0, -fl); rg.Rot("wR", 0, 0, fl); rg.Rot("wL2", 0, 0, -f2); rg.Rot("wR2", 0, 0, f2); }
            }
        }
    }

    /// 地上的血跡：貼著地面的小片，濺上去後慢慢變暗，最後淡掉
    public class Stains : MonoBehaviour
    {
        const int N = 160; struct S { public Vector3 p, n; public float size, wait, age, seed, rot; public bool pool, on; } readonly S[] a = new S[N]; int next, live; Mesh m; readonly Vector3[] v = new Vector3[N * 4]; readonly Color[] c = new Color[N * 4]; Transform tr;
        public static Stains Make(Transform parent, Material mt)
        {
            var go = new GameObject("血跡") { layer = G.LayerGrass }; var s = go.AddComponent<Stains>(); s.m = new Mesh(); s.m.MarkDynamic(); var uv = new Vector2[N * 4]; var t = new int[N * 6]; for (int i = 0; i < N; i++) { int k = i * 4; uv[k] = new Vector2(0, 0); uv[k + 1] = new Vector2(1, 0); uv[k + 2] = new Vector2(1, 1); uv[k + 3] = new Vector2(0, 1); t[i * 6] = k; t[i * 6 + 1] = k + 2; t[i * 6 + 2] = k + 1; t[i * 6 + 3] = k; t[i * 6 + 4] = k + 3; t[i * 6 + 5] = k + 2; }
            s.m.vertices = s.v; s.m.uv = uv; s.m.colors = s.c; s.m.triangles = t; s.m.bounds = new Bounds(Vector3.zero, Vector3.one * 9999); mt.SetFloat("_Off", -2); mt.renderQueue = 2951; go.AddComponent<MeshFilter>().sharedMesh = s.m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mt; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); return s;
        }
        public void Add(Vector3 p, Vector3 n, float size, float wait, bool pool) { a[next] = new S { p = p, n = n, size = size, wait = wait, pool = pool, on = true, seed = Random.value, rot = Random.value * 360 }; next = (next + 1) % N; live = 2; }
        void Update()
        {
            if (live == 0) return; float dt = Time.deltaTime; bool any = false;
            for (int i = 0; i < N; i++)
            {
                int k = i * 4; if (!a[i].on) { v[k] = v[k + 1] = v[k + 2] = v[k + 3] = Vector3.zero; continue; } any = true; if (a[i].wait > 0) { a[i].wait -= dt; v[k] = v[k + 1] = v[k + 2] = v[k + 3] = Vector3.zero; continue; }
                a[i].age += dt; float g = a[i].age, life = a[i].pool ? 75 : 45; if (g > life) { a[i].on = false; continue; } float grow = a[i].pool ? 1 - Mathf.Exp(-g * .55f) : Mathf.Min(1, .55f + g * 9), al = Mathf.Clamp01((life - g) / 8), sz = a[i].size * grow; var q = Quaternion.FromToRotation(Vector3.up, a[i].n) * Quaternion.Euler(0, a[i].rot, 0); Vector3 x = q * Vector3.right * sz, z = q * Vector3.forward * sz, o = a[i].p + a[i].n * .022f;
                v[k] = o - x - z; v[k + 1] = o + x - z; v[k + 2] = o + x + z; v[k + 3] = o - x + z; c[k] = c[k + 1] = c[k + 2] = c[k + 3] = new Color(Mathf.Clamp01(g / 22), a[i].pool ? 1 : 0, a[i].seed, al);
            }
            m.vertices = v; m.colors = c; if (!any) live--;
        }
    }

    /// 水面波紋：落點送進水面著色器，讓倒影與光線真的跟著晃動
    public static class Ripples
    {
        const int N = 48; static readonly Vector4[] a = new Vector4[N]; static int next;
        public static void Add(Vector3 p, float k) { a[next] = new Vector4(p.x, p.z, 0.001f, k); next = (next + 1) % N; }
        static readonly Vector4[] o = new Vector4[N];
        public static void Tick(float dt)
        {
            int n = 0;
            for (int i = 0; i < N; i++)
            {
                if (a[i].w <= 0) continue;
                a[i].z += dt;
                if (a[i].z > 3.2f) { a[i].w = 0; continue; }
                o[n++] = a[i];
            }
            Shader.SetGlobalInteger("_RipN", n);
            if (n > 0) Shader.SetGlobalVectorArray("_Rip", o);
        }
    }
}
