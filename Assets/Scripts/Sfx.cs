using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 音效使用真實錄音，音樂與介面音由程式合成
    public class Sfx : MonoBehaviour
    {
        const int SR = 22050;
        public Snd step, hoof, land, splash, flap, roar, whistle, chest, blip, neigh, discover, mail, swing, hit, clang, bow, thud, growl, hurt, rattle;
        /// 揮砍破空聲：峰值固定在錄音的 WhPeak 秒，提早播放就會剛好對到刀刃最快的一刻
        public static float WhLead(string id)
        {
            // Typical peak in each group of four recordings, before pitch adjustment.
            return id == "whGiant" ? .229f : id == "whGreat" ? .19f : id == "whCurve" || id == "whThin" ? .165f : .16f;
        }
         readonly Dictionary<string, Snd> whs = new Dictionary<string, Snd>(); public Snd Wh(string id) { if (!whs.TryGetValue(id, out var s)) whs[id] = s = SoundBank.Get(id, 1, .06f); return s; }
        public Snd leather, cloth, draw, sheath, bladeSlide, bladeRing, swingHeavy, hitArmor, hitLeather, hitMail, hitPlate, hitBone, hitHide, hitGore, blockWood, blockSteel, blockPerfect, punch, dummy, bowDraw, arrowHit, coin, howl, bark, dog, zombie, troll, dragonGrowl, dragonStep, dragonLand, snort, sheep, chicken, pig, rooster, cow, owl, crow, gull, frog, talk, hammer, churchBell, page, stone, twig, thunder, splashBig, swim, drip, gate, wetStep, chestOpen, wingSnap;
        readonly Snd[] steps = new Snd[8], hoofs = new Snd[8]; public static readonly List<Vector3> Fires = new List<Vector3>();
        AudioClip songA, songB; AudioSource[] pool, pool3; AudioLowPassFilter[] lp3; int pi, p3; AudioSource sA, sB; readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>(); readonly Dictionary<string, AudioLowPassFilter> loopLp = new Dictionary<string, AudioLowPassFilter>(); AudioReverbFilter verb;
        public float fireVol, volume = 0.8f, music = 0.6f;
        readonly System.Collections.Generic.Dictionary<string, float[]> raw = new System.Collections.Generic.Dictionary<string, float[]>();

        static float Sin(double x) { return (float)Math.Sin(x); }
        static float Hz(int midi) { return 440f * (float)Math.Pow(2, (midi - 69) / 12.0); }
        static float[] NoiseBuf(float len, int seed, float lp, float hp, Func<float, float> env)
        {
            int n = (int)(len * SR); var o = new float[n]; var r = new Rng(seed); float a = 0, b = 0;
            for (int i = 0; i < n; i++) { float x = r.Next() * 2 - 1; a += (x - a) * lp; b += (a - b) * hp; o[i] = (a - b) * env(i / (float)SR); }
            return o;
        }
        static void Norm(float[] o, float peak) { float m = 0; foreach (var x in o) m = Math.Max(m, Math.Abs(x)); if (m > 0) for (int i = 0; i < o.Length; i++) o[i] *= peak / m; }
        static void LoopFade(float[] o, int f) { int n = o.Length; for (int i = 0; i < f; i++) { float k = i / (float)f; o[i] = o[i] * k + o[n - f + i] * (1 - k); } for (int i = 0; i < f; i++) o[n - f + i] *= 1 - i / (float)f * 0.0f; }
        static void Pluck(float[] o, float t, float f, float len, float vol, float bright, int seed)
        {
            int N = (int)(SR / f), st = (int)(t * SR), n = (int)(len * SR); var b = new float[N]; var r = new Rng(seed); float lp = 0; for (int i = 0; i < N; i++) { lp += ((r.Next() * 2 - 1) - lp) * bright; b[i] = lp; }
            int p = 0; for (int i = 0; i < n; i++) { float y = b[p]; int q = p + 1 == N ? 0 : p + 1; b[p] = (b[p] * 0.5f + b[q] * 0.5f) * 0.9965f; p = q; int k = (st + i) % o.Length; o[k] += y * vol * Math.Min(1, (n - i) / 800f); }
        }
        static void Flute(float[] o, float t, float f, float len, float vol)
        {
            int st = (int)(t * SR), n = (int)(len * SR); double ph = 0; var r = new Rng(st); float nz = 0;
            for (int i = 0; i < n; i++) { float s = i / (float)SR; float e = Math.Min(1, s / 0.07f) * Math.Min(1, (len - s) / 0.12f); ph += 2 * Math.PI * f * (1 + 0.004 * Math.Sin(s * 32) * Math.Min(1, s * 3)) / SR; nz += ((r.Next() * 2 - 1) - nz) * 0.4f; o[(st + i) % o.Length] += (Sin(ph) * 0.8f + Sin(ph * 2) * 0.16f + Sin(ph * 3) * 0.07f + nz * 0.035f) * e * vol; }
        }
        static void Pad(float[] o, float t, float f, float len, float vol)
        {
            int st = (int)(t * SR), n = (int)(len * SR); for (int i = 0; i < n; i++) { float s = i / (float)SR; float e = Math.Min(1, s / 0.9f) * Math.Min(1, (len - s) / 0.9f); double w = 2 * Math.PI * f * s; o[(st + i) % o.Length] += (Sin(w) + Sin(w * 1.004 + 1) + Sin(w * 2.002) * 0.28f + Sin(w * 0.997 + 2) * 0.8f) * 0.33f * e * vol; }
        }
        static void Drum(float[] o, float t, float vol, float f0) { int st = (int)(t * SR), n = (int)(0.32f * SR); double ph = 0; for (int i = 0; i < n; i++) { float s = i / (float)SR; ph += 2 * Math.PI * (f0 + 60 * Math.Exp(-s * 32)) / SR; o[(st + i) % o.Length] += Sin(ph) * (float)Math.Exp(-s * 13) * vol; } }
        static void Reverb(float[] o)
        {
            int[] d = { 1557, 1617, 1491, 1422 }; var wet = new float[o.Length]; foreach (var k in d) { var b = new float[k]; int p = 0; float lp = 0; for (int pass = 0; pass < 2; pass++) for (int i = 0; i < o.Length; i++) { float y = b[p]; lp += (y - lp) * 0.55f; b[p] = o[i] + lp * 0.80f; p = (p + 1) % k; if (pass == 1) wet[i] += y * 0.25f; } } for (int i = 0; i < o.Length; i++) o[i] = o[i] * 0.8f + wet[i] * 0.34f;
        }

        /// 在背景執行緒產生波形
        public void Synthesize()
        {
            { var o = new float[(int)(0.95f * SR)]; double ph = 0; for (int i = 0; i < o.Length; i++) { float t = i / (float)SR; float f = t < 0.35f ? 1500 + 900 * t / 0.35f : t < 0.45f ? 0 : 2350 - 650 * Mathf.Sin((t - 0.45f) / 0.5f * 3.14f); float e = t < 0.35f ? Mathf.Sin(t / 0.35f * 3.14f) : t < 0.45f ? 0 : Mathf.Sin((t - 0.45f) / 0.5f * 3.14f); ph += 2 * Math.PI * f / SR; o[i] = Sin(ph) * e * 0.6f; } Reverb(o); raw["whistle"] = o; }
            { var o = new float[(int)(2.2f * SR)]; int[] m = { 74, 78, 81, 86, 90 }; for (int i = 0; i < 5; i++) Pluck(o, i * 0.09f, Hz(m[i]), 1.4f, 0.8f, 0.9f, i); Reverb(o); raw["chest"] = o; }
            { var o = new float[(int)(3.4f * SR)]; int[] m = { 62, 69, 74, 77, 81 }; for (int i = 0; i < 5; i++) { Pluck(o, i * 0.16f, Hz(m[i]), 2, 0.7f, 0.7f, i + 9); } Flute(o, 0.5f, Hz(74), 0.5f, 0.3f); Flute(o, 1.0f, Hz(81), 1.7f, 0.34f); Reverb(o); raw["discover"] = o; }
            { var o = new float[(int)(0.12f * SR)]; for (int i = 0; i < o.Length; i++) { float t = i / (float)SR; o[i] = Math.Sign(Sin(2 * Math.PI * (520 + 1400 * t) * t)) * Mathf.Exp(-t * 26) * 0.4f; } raw["blip"] = o; }
            // 旅途之歌：D 多利安調式，魯特琴與長笛
            {
                float bt = 0.42f; int bars = 24; var o = new float[(int)(bars * 6 * bt / 2 * SR * 2 / 2)]; float bar = 3 * bt; o = new float[(int)(bars * bar * SR)];
                int[][] ch = { new[] { 50, 57, 62, 65 }, new[] { 48, 55, 60, 64 }, new[] { 50, 57, 62, 65 }, new[] { 45, 57, 60, 64 }, new[] { 53, 57, 60, 65 }, new[] { 48, 55, 60, 64 }, new[] { 55, 59, 62, 67 }, new[] { 50, 57, 62, 66 } };
                int[] mel = { 74, 0, 77, 76, 0, 72, 74, 0, 69, 69, 72, 71, 69, 0, 72, 76, 74, 72, 71, 0, 67, 69, 0, 0, 74, 77, 81, 79, 0, 76, 77, 76, 74, 72, 0, 69, 77, 0, 76, 74, 72, 76, 74, 71, 67, 74, 0, 0 };
                for (int b = 0; b < bars; b++) { var c = ch[b % 8]; float t = b * bar; Pluck(o, t, Hz(c[0]), 2.4f, 0.62f, 0.4f, b); int[] pt = { 1, 2, 3, 2, 1 }; for (int k = 0; k < 5; k++) Pluck(o, t + (k + 1) * bt / 2, Hz(c[pt[k]]), 1.6f, 0.34f, 0.5f, b * 9 + k); if (b >= 8) for (int k = 0; k < 3; k++) { int m = mel[((b - 8) % 16) * 3 + k]; if (m == 0) continue; int hold = 1; while (k + hold < 3 && mel[((b - 8) % 16) * 3 + k + hold] == 0) hold++; if (b < 16) Pluck(o, t + k * bt, Hz(m), 2, 0.55f, 0.75f, b * 31 + k); else Flute(o, t + k * bt, Hz(m), hold * bt * 0.96f, 0.17f); } Pad(o, t, Hz(c[1] - (b % 2 == 0 ? 0 : 0)), bar + 0.7f, 0.05f); }
                Reverb(o); Norm(o, 0.85f); raw["songA"] = o;
            }
            // 飛翔之歌：節奏更強
            {
                float bt = 0.30f, bar = 6 * bt / 1; int bars = 16; var o = new float[(int)(bars * bar * SR)]; int[][] ch = { new[] { 38, 50, 57, 65 }, new[] { 41, 53, 60, 69 }, new[] { 36, 48, 60, 67 }, new[] { 43, 55, 62, 71 }, new[] { 38, 50, 57, 65 }, new[] { 34, 53, 58, 65 }, new[] { 36, 55, 60, 64 }, new[] { 45, 52, 57, 64 } };
                int[] mel = { 74, 0, 77, 81, 0, 0, 81, 0, 79, 77, 0, 72, 76, 0, 79, 84, 0, 0, 83, 0, 79, 74, 0, 0, 77, 0, 81, 86, 0, 0, 82, 0, 81, 77, 0, 74, 79, 0, 76, 72, 0, 76, 76, 0, 73, 69, 0, 0 };
                for (int b = 0; b < bars; b++) { var c = ch[b % 8]; float t = b * bar; for (int k = 0; k < 4; k++) Pad(o, t, Hz(c[k] + (k == 0 ? 12 : 0)), bar + 0.8f, 0.10f); foreach (var k in new[] { 0f, 2f, 3f, 5f }) Drum(o, t + k * bt, k == 0 ? 0.75f : 0.36f, k == 0 ? 50 : 82); for (int k = 0; k < 6; k++) Pluck(o, t + k * bt, Hz(c[1 + (k * 2) % 3] + 12), 0.9f, 0.24f, 0.8f, b * 7 + k); if (b >= 0) for (int k = 0; k < 6; k++) { int m = mel[(b % 8) * 6 + k]; if (m == 0) continue; int hold = 1; while (k + hold < 6 && mel[(b % 8) * 6 + k + hold] == 0) hold++; Flute(o, t + k * bt, Hz(m), hold * bt * 0.97f, b < 8 ? 0.15f : 0.2f); if (b >= 8) Flute(o, t + k * bt, Hz(m - 12), hold * bt * 0.97f, 0.12f); } }
                Reverb(o); Norm(o, 0.85f); raw["songB"] = o;
            }
            foreach (var k in new[] { "whistle", "chest", "discover" }) Norm(raw[k], 0.85f);
        }

        AudioClip Clip(string k) { var d = raw[k]; var c = AudioClip.Create(k, d.Length, 1, SR, false); c.SetData(d, 0); return c; }
        Snd One(string k) { return new Snd { id = k, c = new[] { Clip(k) }, jit = 0 }; }
        AudioSource Src(Transform p, float blend) { var g = new GameObject("音源"); g.transform.SetParent(p, false); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = blend; s.dopplerLevel = 0; return s; }
        void Loop(string id) { var s = Src(transform, 0); s.clip = SoundBank.Get(id).Next(); s.loop = true; s.volume = 0; if (s.clip) { s.time = UnityEngine.Random.value * s.clip.length * .9f; s.Play(); } loops[id] = s; var f = s.gameObject.AddComponent<AudioLowPassFilter>(); f.cutoffFrequency = 22000; loopLp[id] = f; }
        public void Init()
        {
            SoundBank.Build(); Snd B(string id, float g = 1, float j = .05f) { return SoundBank.Get(id, g, j); }
            whistle = One("whistle"); chest = One("chest"); blip = One("blip"); discover = One("discover"); songA = Clip("songA"); songB = Clip("songB"); raw.Clear();
            string[] sn = { "stepGrass", "stepDirt", "stepStone", "stepWood", "stepSnow", "stepSand", "stepLeaves", "stepWater" }, hn = { "hoofGrass", "hoofDirt", "hoofStone", "hoofWood", "stepSnow", "stepSand", "hoofGrass", "stepWater" }; for (int i = 0; i < 8; i++) { steps[i] = B(sn[i], 1, .07f); hoofs[i] = B(hn[i], 1, .07f); }
            step = steps[1]; hoof = hoofs[0]; land = B("thud"); splash = steps[7]; flap = B("dragonFlap", 1, .08f); roar = B("dragonRoar", 1, .06f); neigh = B("neigh"); mail = B("armor", .8f, .12f); swing = B("swing", 1, .06f); hit = B("hitFlesh"); clang = B("blockSteel"); bow = B("bowShot"); thud = land; growl = B("growl"); hurt = B("hurt"); rattle = B("bones", 1, .12f);
            leather = B("leather", 1, .1f); cloth = B("cloth", 1, .1f); draw = B("draw"); sheath = B("sheath"); bladeSlide = B("bladeSlide", 1, 0); bladeRing = B("bladeRing", 1, .02f); swingHeavy = B("swingHeavy"); hitArmor = B("hitPlate"); hitLeather = B("hitLeather"); hitMail = B("hitMail"); hitPlate = B("hitPlate"); hitBone = B("hitBone"); hitHide = B("hitHide"); hitGore = B("hitGore"); blockWood = B("blockWood"); blockSteel = B("blockSteel"); blockPerfect = B("blockPerfect", 1, .02f); punch = B("punch"); dummy = B("dummy"); bowDraw = B("bowDraw"); arrowHit = B("arrowHit"); coin = B("coin"); howl = B("howl", 1, .04f); bark = B("bark", 1, .08f); dog = B("dog", 1, .08f); zombie = B("zombie", 1, .08f); troll = B("troll", 1, .06f);
            dragonGrowl = B("dragonGrowl"); dragonStep = B("dragonStep", 1, .06f); dragonLand = B("dragonLand"); snort = B("snort", 1, .08f); sheep = B("sheep", 1, .08f); chicken = B("chicken"); pig = B("pig"); rooster = B("rooster"); cow = B("cow"); owl = B("owl"); crow = B("crow", 1, .1f); gull = B("gull"); frog = B("frog", 1, .1f); talk = B("talk", 1, .05f); hammer = B("hammer", 1, .04f); churchBell = B("churchBell", 1, 0); page = B("page"); stone = B("stone"); twig = B("twig"); thunder = B("thunder"); splashBig = B("splashBig"); swim = B("swim", 1, .1f); drip = B("drip", 1, .1f); gate = B("gate"); wetStep = B("wetStep", 1, .1f); chestOpen = B("chestOpen", 1, .02f); wingSnap = B("wingSnap", 1, .06f);
            pool = new AudioSource[18]; for (int i = 0; i < pool.Length; i++) pool[i] = Src(transform, 0);
            var cv = new AnimationCurve(); for (int i = 0; i <= 10; i++) { float x = i / 10f; cv.AddKey(x, Mathf.Pow(1 - x, 2.4f)); } pool3 = new AudioSource[22]; lp3 = new AudioLowPassFilter[22]; for (int i = 0; i < pool3.Length; i++) { var s = pool3[i] = Src(transform, 1); s.rolloffMode = AudioRolloffMode.Custom; s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, cv); s.spread = 40; lp3[i] = s.gameObject.AddComponent<AudioLowPassFilter>(); }
            foreach (var id in new[] { "L_wind", "L_gale", "L_rain", "L_rainRoof", "L_rainWater", "L_stream", "L_shore", "L_forest", "L_birds", "L_crickets", "L_night", "L_crowd", "L_breath", "L_whistle", "L_helmWind", "L_armorWind", "L_capeWind", "L_wingWind" }) Loop(id);
            Loop("L_fire"); { var s = loops["L_fire"]; s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Custom; s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, cv); s.maxDistance = 16; }
            sA = Src(transform, 0); sB = Src(transform, 0); foreach (var s in new[] { sA, sB }) { s.loop = true; s.volume = 0; s.bypassListenerEffects = true; } sA.clip = songA; sB.clip = songB; sA.Play(); sB.Play();
            var ls = FindFirstObjectByType<AudioListener>(); if (ls) { verb = ls.gameObject.AddComponent<AudioReverbFilter>(); verb.reverbPreset = AudioReverbPreset.User; verb.dryLevel = 0; verb.room = -10000; }
        }
        /// 自己發出的聲音（不分方向）
        public void Play(Snd c, float v = 1, float pitch = 1) { var k = c?.Next(); if (!k || pool == null) return; AudioSource s = null; for (int i = 0; i < pool.Length; i++) { var q = pool[pi++ % pool.Length]; if (!q.isPlaying) { s = q; break; } } if (!s) { s = pool[pi++ % pool.Length]; s.Stop(); } s.clip = k; s.bypassListenerEffects = c == blip || c == discover || c == chest; s.pitch = pitch * (1 + UnityEngine.Random.Range(-c.jit, c.jit)); s.volume = Mathf.Min(1, v * c.gain * volume); s.Play(); }
        /// 世界裡某個位置的聲音：有方向、會隨距離變小變悶
        public AudioSource At(Snd c, Vector3 p, float v = 1, float pitch = 1, float range = 40)
        {
            if (pool3 == null || !G.cam) return null; float d = (p - G.cam.cam.transform.position).magnitude; if (d > range) return null; var k = c?.Next(); if (!k) return null; int id = -1; for (int i = 0; i < pool3.Length; i++) { int q = p3++ % pool3.Length; if (!pool3[q].isPlaying) { id = q; break; } } if (id < 0) { id = p3++ % pool3.Length; pool3[id].Stop(); }
            var s = pool3[id]; s.transform.position = p; s.clip = k; s.minDistance = 1; s.maxDistance = range; s.pitch = pitch * (1 + UnityEngine.Random.Range(-c.jit, c.jit)); s.volume = Mathf.Min(1, v * c.gain * volume); lp3[id].cutoffFrequency = Mathf.Lerp(20000, 1100, Mathf.Pow(d / Mathf.Max(range, 30), .75f)) * (indoor > .5f && d > 14 ? .35f : 1); s.Play(); return s;
        }

        // ───── 地面材質 ─────
        public static Surf SurfaceAt(Vector3 p, bool terrain)
        {
            float h = WorldMap.Height(p.x, p.z); if (terrain && h < .05f && p.y < .12f) return Surf.Water;
            if (!terrain || p.y > h + .35f) { if (Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var hit, 1.4f, 1)) { string n = hit.collider.name; foreach (var w in Woods) if (n.StartsWith(w)) return Surf.Wood; } return Surf.Stone; }
            Color32 a = WorldMap.W0At(p.x, p.z), b = WorldMap.W1At(p.x, p.z); if (b.a > 90) return Surf.Stone; if (a.a > 95) return Surf.Snow; if (a.b > 110) return Surf.Stone; if (a.r > 95) return Surf.Sand; if (a.g > 90 || WorldMap.RoadAt(p.x, p.z) > .4f) return Surf.Dirt; if (b.r > 95) return Surf.Leaves; return Surf.Grass;
        }
        public static bool IsWood(string n) { foreach (var w in Woods) if (n.StartsWith(w)) return true; return n.StartsWith("dummy") || n.StartsWith("fence") || n.StartsWith("寶箱") || n.StartsWith("tent"); }
        static readonly string[] Woods = { "pier", "bridge", "ship", "witch", "mill", "greattree", "cart", "logs", "stakes", "stall", "tavern", "stable", "c_tav", "c_sta" };
        static readonly float[] StepV = { .62f, .60f, .62f, .52f, .70f, .62f, .55f, .55f };
        float Wet { get { return indoor > .5f ? 0 : wet; } }
        /// 腳步：me 為自己（不分方向），其他人依位置播放
        public void Step(Vector3 p, bool terrain, float v, float pitch = 1, bool me = false, float range = 18)
        {
            if (!me && G.cam && (p - G.cam.cam.transform.position).sqrMagnitude > range * range) return; int s = (int)SurfaceAt(p, terrain); v *= StepV[s]; if (me) Play(steps[s], v, pitch); else At(steps[s], p, v, pitch, range); if (Wet > .25f && s != 7 && s != 4) { if (me) Play(wetStep, v * .55f * Wet, pitch); else At(wetStep, p, v * .5f * Wet, pitch, range); }
        }
        static readonly float[] HoofV = { .85f, .80f, .62f, .75f, .75f, .70f, .85f, .60f }, HoofP = { 1, 1, 1, 1, .72f, .75f, 1, .85f };
        public void Hoof(Vector3 p, bool terrain, float v, bool me, float range = 34)
        {
            if (!me && G.cam && (p - G.cam.cam.transform.position).sqrMagnitude > range * range) return; int s = (int)SurfaceAt(p, terrain); if (me) Play(hoofs[s], v * HoofV[s], HoofP[s]); else At(hoofs[s], p, v * HoofV[s], HoofP[s], range); if (s == 6) { if (me) Play(steps[6], v * .5f, .9f); } if (Wet > .25f && s != 7 && s != 4) { if (me) Play(wetStep, v * .5f * Wet, .8f); else At(wetStep, p, v * .4f * Wet, .8f, range); }
        }

        // ───── 環境 ─────
        public float Indoor { get { return indoor; } } float indoor, size = .3f, wall, wet, rayT, evT = 6, thT = 12, fireT; int ray, lastHour = -1; readonly float[] ds = new float[8]; bool roof;
        void Lv(string id, float v, float k, float pitch = 1) { var s = loops[id]; s.volume = Mathf.Lerp(s.volume, Mathf.Clamp01(v * volume), 1 - Mathf.Exp(-k * Time.unscaledDeltaTime)); s.pitch = pitch; }
        static void To(AudioSource s, float v, float k) { s.volume = Mathf.Lerp(s.volume, v, 1 - Mathf.Exp(-k * Time.unscaledDeltaTime)); }
        void Space(Vector3 e)
        {
            // 用射線量出四周有多空曠，決定殘響與室內外
            rayT -= Time.deltaTime; if (rayT > 0) return; rayT = .04f; if (ray == 8) roof = Physics.Raycast(e, Vector3.up, 16, 1); else { float a = ray * 45 * Mathf.Deg2Rad; ds[ray] = Physics.Raycast(e, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), out var h, 34, 1) ? h.distance : 34; } ray = (ray + 1) % 9;
        }
        void Update()
        {
            if (pool == null || !G.Ready || !G.player) return; float dt = Time.deltaTime; var p = G.cam.focus; var e = G.cam.firstPerson ? G.cam.cam.transform.position : p + Vector3.up * 1.5f; float gh = WorldMap.Height(p.x, p.z), alt = Mathf.Max(0, p.y - Mathf.Max(0, gh)); var m = G.player.mount; float sp = m ? m.body.vel.magnitude : 0; bool fly = m is Dragon d && d.flying; Space(e); wet = Mathf.Lerp(wet, Shader.GetGlobalFloat("_WetGround"), .05f);
            float av = 0; int nr = 0; foreach (var x in ds) { av += x; if (x < 14) nr++; } av /= 8; float ind = roof && nr >= 5 ? 1 : roof && nr >= 3 ? .5f : 0; indoor = Mathf.MoveTowards(indoor, ind, Time.unscaledDeltaTime * 1.6f); wall = Mathf.Lerp(wall, Mathf.Clamp01((nr - 1) / 5f), .04f); size = Mathf.Lerp(size, Mathf.Clamp01(av / 22), .04f);
            if (verb) { float wv = Mathf.Max(indoor, wall * .42f); verb.room = Mathf.Lerp(-5200, Mathf.Lerp(-1500, -900, size), Mathf.Pow(wv, .5f)); if (wv < .03f) verb.room = -10000; verb.decayTime = Mathf.Lerp(.7f, 3.4f, size * (indoor > .3f ? 1 : .35f)); verb.roomHF = Mathf.Lerp(-1800, -700, indoor); verb.reflectionsLevel = Mathf.Lerp(-3000, -900, wv); verb.reflectionsDelay = .01f + .05f * size; verb.reverbLevel = Mathf.Lerp(-1200, 100, indoor); verb.reverbDelay = .02f + .03f * size; verb.diffusion = 100; verb.density = 100; }
            // 外面的聲音進到室內會變小、變悶
            float outK = 1 - .72f * indoor, cut = Mathf.Lerp(22000, 850, indoor); foreach (var k in loopLp) if (k.Key != "L_breath" && k.Key != "L_fire" && k.Key != "L_rainRoof") k.Value.cutoffFrequency = cut;
            float near = 99, big = 0; for (int i = 0; i < 8; i++) for (int k = 1; k < 4; k++) { float a = i * 0.785f, x = p.x + Mathf.Cos(a) * k * 9, z = p.z + Mathf.Sin(a) * k * 9; if (WorldMap.Height(x, z) < 0) { near = Mathf.Min(near, k * 9); if (WorldMap.Height(p.x + Mathf.Cos(a) * 150, p.z + Mathf.Sin(a) * 150) < -1) big += .3f; } } if (gh < 0) near = 0;
            float low = Mathf.Clamp01(1 - alt / 60), nt = G.sky.night, rain = G.sky.rain, dry = 1 - rain; bool snow = p.z > 1400 || p.y > 200; float nw = Mathf.Clamp01(1 - near / 34) * low * outK, sea = Mathf.Clamp01(big), fo = WorldMap.ForestAt(p.x, p.z); float cd = new Vector2(p.x - WorldMap.Get(PoiType.City).x, p.z - WorldMap.Get(PoiType.City).z).magnitude, city = Mathf.Clamp01((270 - cd) / 70);
            float ws = fly ? sp / 60 : sp / 120; Lv("L_wind", (.10f + (snow ? .16f : 0) + Mathf.Max(0, p.y - 120) / 520 + fo * .06f + rain * .12f + ws * .5f) * outK, 1.5f, .92f + ws * .1f); Lv("L_gale", (fly ? Mathf.Clamp01(sp / 55) * .85f + .1f : m ? Mathf.Clamp01((sp - 9) / 16) * .30f : 0) * outK, 2, .85f + sp * .008f); Lv("L_whistle", (snow || p.y > 170 ? .22f : 0) * outK, .8f);
            Gear3(m, fly, sp, outK, cut);
            float rr = snow ? 0 : rain; Lv("L_rain", rr * .60f * (1 - indoor), 1); Lv("L_rainRoof", rr * .65f * indoor, 1); Lv("L_rainWater", rr * .55f * nw, 1); Lv("L_stream", .42f * nw * (1 - sea * .85f), 1.5f); Lv("L_shore", .55f * nw * sea, 1);
            float day = (1 - nt) * low * dry * (snow ? .1f : 1) * outK; Lv("L_forest", day * (.10f + .34f * fo) * (1 - city * .7f), 1); Lv("L_birds", day * .16f * (1 - fo) * (1 - city * .5f), 1); Lv("L_crickets", nt * low * dry * (snow ? 0 : .22f) * outK * (1 - city * .6f), 1); Lv("L_night", nt * low * dry * (snow ? 0 : .20f) * fo * outK, 1); Lv("L_crowd", city * (1 - nt * .88f) * low * (1 - rain * .6f) * (.09f + .20f * Mathf.Clamp01(1 - Mathf.Abs(cd - 200) / 70)) * outK, 1);
            fireVol = m is Dragon ? fireVol : Mathf.MoveTowards(fireVol, 0, Time.unscaledDeltaTime * 4); Lv("L_breath", .95f * fireVol, 12, .9f);
            fireT -= dt; if (fireT < 0) { fireT = .6f; float bd = 20 * 20; var bp = Vector3.zero; foreach (var f in Fires) { float q = (f - p).sqrMagnitude; if (q < bd) { bd = q; bp = f; } } if (bd < 400) loops["L_fire"].transform.position = bp; fireNear = bd < 400; } Lv("L_fire", fireNear ? .9f : 0, 3);
            Events(p, dt, nt, dry, fo, snow, near, sea, city, low, alt);
            float mu = music * 0.5f * (G.hud.state == Hud.State.Pause ? 0.4f : 1); bool ft = Enemies.Fight && !fly; To(sA, fly || ft ? 0 : mu * .8f, 0.9f); To(sB, fly ? mu : ft ? mu * 0.9f : 0, 0.9f); sB.pitch = Mathf.MoveTowards(sB.pitch, ft ? 1.12f : 1, Time.unscaledDeltaTime * 0.3f);
        }
        bool fireNear;
        // 各套裝有多少金屬、有沒有戴盔：旅人 王國騎士 聖殿騎士 黑騎士 遊俠 北境 國王 衛兵 詩人 流浪騎士 聖騎士 黑暗騎士
        static readonly float[] Steel = { .12f, 1, .8f, 1, .10f, .55f, .45f, .85f, .06f, .85f, 1, 1 }, Helm = { 0, 1, 1, 1, .1f, .8f, .2f, .9f, 0, 1, 1, 1 };
        /// 高速騎乘時的貼身聲音：風灌進頭盔與甲縫的低鳴、甲片輕碰、披風拍打、翼膜繃緊。隨空速、陣風、轉彎、俯衝與拍翅變化
        void Gear3(Mount m, bool fly, float sp, float outK, float cut)
        {
            var s = G.hud.save; int o = Mathf.Clamp(s.outfit, 0, Steel.Length - 1), hatP = Wardrobe.At(s.parts, 0); float steel = Steel[o], helm = s.noHat || hatP == 5 ? 0 : hatP > 0 ? 1 : Helm[o]; if (Wardrobe.At(s.parts, 1) > 0) steel = Mathf.Max(steel, .9f); bool cape = !s.noCape;
            bool fp = G.cam.firstPerson; float near = fp ? 1 : .68f, t = Time.time; float gust = .62f + .76f * Mathf.PerlinNoise(t * .55f, 3.1f) + .22f * (Mathf.PerlinNoise(t * 2.7f, 9.4f) - .5f);
            var d = m as Dragon; float dive = fly ? d.DiveK : 0, beat = fly ? d.Beat : 0, load = fly ? d.Load : 0, turn = fly ? Mathf.Clamp01(Mathf.Abs(d.Bank) / 48) : 0;
            float a = m ? IK.S(fly ? 5 : 9, fly ? 72 : 26, sp) * (fly ? 1 : .30f) : 0, slip = Mathf.Clamp01(a * gust + .18f * turn * a + .10f * load);
            Lv("L_helmWind", helm * (.25f + .75f * steel) * (fly ? .05f : 0) + helm * Mathf.Pow(slip, 1.25f) * .80f * near * outK, 5, .80f + .34f * a + .12f * dive + .05f * (gust - 1));
            Lv("L_armorWind", steel * (slip * .55f + Mathf.Max(0, beat) * (fly ? .16f : 0) + load * .22f) * near * outK, 9, .93f + .13f * a);
            Lv("L_capeWind", (cape ? 1 : .25f) * (fly ? .07f : 0) + (cape ? 1 : .25f) * Mathf.Pow(slip, .8f) * .62f * (fp ? .85f : .75f) * outK, 6, .78f + .46f * a + .10f * dive);
            Lv("L_wingWind", fly ? (.08f + .26f * a + .34f * dive + .30f * Mathf.Max(0, beat) + .45f * load) * outK : 0, 7, .84f + .24f * a + .16f * dive);
            // 戴著頭盔的第一人稱，外面的風聲會變悶，盔內的鳴響變清楚
            if (fly) { loopLp["L_gale"].cutoffFrequency = Mathf.Min(cut, fp ? Mathf.Lerp(16000, 3400, helm) : 16000); var g = loops["L_gale"]; g.pitch *= 1 + .10f * dive; g.volume *= 1 - .012f * helm; }
        }
        static Vector3 Round(Vector3 p, float a, float b) { var o = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(a, b); var q = p + new Vector3(o.x, 0, o.y); q.y = Mathf.Max(0, WorldMap.Height(q.x, q.z)) + 3; return q; }
        /// 世界裡偶爾傳來的聲音：雞啼、狗吠、狼嚎、鐘聲、雷聲
        void Events(Vector3 p, float dt, float nt, float dry, float fo, bool snow, float near, float sea, float city, float low, float alt)
        {
            if (Time.timeScale <= 0) return; float hr = G.sky.hour; int h = (int)hr; if (h != lastHour) { if (lastHour >= 0 && h >= 6 && h <= 21) { int n = h == 6 || h == 12 || h == 18 ? 4 : 2; foreach (var t in new[] { PoiType.City, PoiType.Abbey }) { var q = WorldMap.Get(t); var at = q.Pos + (t == PoiType.City ? new Vector3(0, 40, 60) : Vector3.up * 24); if ((at - p).magnitude < (t == PoiType.City ? 520 : 300)) StartCoroutine(Bells(at, n, t == PoiType.City ? 520 : 300)); } } lastHour = h; }
            if (G.sky.rain > .55f && !snow) { thT -= dt; if (thT < 0) { thT = UnityEngine.Random.Range(14f, 42f); float far = UnityEngine.Random.value; Play(thunder, Mathf.Lerp(.95f, .35f, far) * (1 - .4f * indoor), Mathf.Lerp(1, .8f, far)); if (far < .4f) G.cam.shake = Mathf.Max(G.cam.shake, .12f); } }
            evT -= dt; if (evT > 0) return; evT = UnityEngine.Random.Range(4f, 13f); if (alt > 60) return; float r = UnityEngine.Random.value; bool dawn = hr > 5 && hr < 8, farm = false; foreach (var q in WorldMap.Pois) if (q.type == PoiType.Village || q.type == PoiType.Hamlet || q.type == PoiType.Plains || q.type == PoiType.Willow || q.type == PoiType.Inn) { if ((new Vector2(q.x, q.z) - new Vector2(p.x, p.z)).magnitude < q.r * 1.3f + 40) farm = true; }
            var reg = WorldMap.Get(PoiType.Swamp); bool swamp = WorldMap.SwampMask(p.x, p.z) > .4f;
            if (farm && dawn && r < .6f) At(rooster, Round(p, 18, 60), .8f, 1, 110); else if (farm && nt < .5f && r < .55f) At(r < .2f ? chicken : r < .32f ? pig : r < .45f ? dog : sheep, Round(p, 10, 34), .55f, 1, 60); else if (nt > .5f && !snow && fo > .1f && r < .45f) At(owl, Round(p, 16, 46), .6f, 1, 90); else if (nt > .55f && city < .1f && r > .80f) At(howl, Round(p, 60, 150), .9f, 1, 260);
            else if (swamp && r < .7f) At(r < .25f ? crow : frog, Round(p, 6, 24), .5f, 1, 50); else if (near < 30 && sea > .3f && nt < .5f && r < .6f) At(gull, Round(p, 14, 40) + Vector3.up * 8, .55f, 1, 90); else if (near < 30 && nt > .4f && r < .5f && !snow) At(frog, Round(p, 5, 20), .4f, 1, 36); else if (fo > .35f && r < .30f) At(twig, Round(p, 6, 18), .45f, 1, 30); else if (city > .3f && nt < .5f && r < .22f) At(dog, Round(p, 16, 44), .5f, 1, 70);
        }
        System.Collections.IEnumerator Bells(Vector3 at, int n, float range) { for (int i = 0; i < n; i++) { At(churchBell, at, 1, 1, range); yield return new WaitForSeconds(2.6f); } }
    }
}
