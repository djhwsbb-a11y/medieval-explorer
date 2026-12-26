using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 模型的關節。smooth 開啟時，姿勢會平滑過渡。
    public class Rig
    {
        class J { public Transform tr; public Quaternion rot = Quaternion.identity; public Vector3 pos; public bool hasRot, hasPos; public float k = 18; }
        public Transform root; public bool smooth; bool first = true;
        public readonly Dictionary<string, Transform> t = new Dictionary<string, Transform>();
        public readonly Dictionary<string, Vector3> rest = new Dictionary<string, Vector3>();
        public readonly List<Renderer> renderers = new List<Renderer>();
        readonly Dictionary<string, J> js = new Dictionary<string, J>(); readonly List<J> list = new List<J>();
        J Get(string n) { if (js.TryGetValue(n, out var j)) return j; if (!t.TryGetValue(n, out var tr)) { js[n] = null; return null; } j = new J { tr = tr, pos = tr.localPosition, rot = tr.localRotation }; js[n] = j; list.Add(j); return j; }
        public bool Has(string n) { return t.ContainsKey(n); }
        public void Rot(string n, float x, float y = 0, float z = 0) { Rot(n, Quaternion.Euler(x, y, z), 18); }
        public void RotK(string n, float k, float x, float y = 0, float z = 0) { Rot(n, Quaternion.Euler(x, y, z), k); }
        public void Rot(string n, Quaternion q, float k) { var j = Get(n); if (j == null) return; if (!smooth) { j.tr.localRotation = q; return; } j.rot = q; j.k = k; j.hasRot = true; }
        public void Off(string n, float x, float y, float z) { var j = Get(n); if (j == null) return; var p = rest[n] + new Vector3(x, y, z); if (!smooth) { j.tr.localPosition = p; return; } j.pos = p; j.hasPos = true; }
        internal void TrimJoint(string n,float x,float y,float z)
        {
            var j=Get(n);
            if(j!=null && j.hasRot) j.rot*=Quaternion.Euler(x,y,z);
        }
        public void Flush(float dt)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var j = list[i]; float a = first ? 1 : 1 - Mathf.Exp(-j.k * dt);
                if (j.hasRot) j.tr.localRotation = Quaternion.Slerp(j.tr.localRotation, j.rot, a);
                if (j.hasPos) j.tr.localPosition = Vector3.Lerp(j.tr.localPosition, j.pos, first ? 1 : 1 - Mathf.Exp(-24 * dt));
            }
            first = false;
        }
        public void Active(string n, bool on) { if (t.TryGetValue(n, out var tr) && tr.gameObject.activeSelf != on) tr.gameObject.SetActive(on); }
        public void ViewModel(bool on) { foreach (var r in renderers) if (r && (r.sharedMaterial == G.mat || r.sharedMaterial == G.matView)) r.sharedMaterial = on ? G.matView : G.mat; }
        /// 第一人稱時隱藏頭與披風，但保留影子
        public SkinnedMeshRenderer bodyFull, bodyFp; public Face face;
        public void FirstPerson(bool on)
        {
            if (face) face.Shadow(on);
            if (!on)
            {
                if (t.TryGetValue("heldR", out var weapon)) weapon.localRotation = Quaternion.identity;
                if (t.TryGetValue("shieldH", out var buckler))
                {
                    buckler.localPosition = rest["shieldH"];
                    buckler.localRotation = Quaternion.identity;
                }
            }
            if (bodyFp) { bodyFp.enabled = on; bodyFull.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On; }
            foreach (var r in renderers)
                if (r && (r.name == "head" || r.name.StartsWith("cape") || r.name == "quiver" || r.name == "stow" && r.transform.parent.name == "torso"))
                    r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    /// 彈簧：讓披風、尾巴、頸部有慣性
    public struct Spring
    {
        public float x, v;
        public float To(float target, float freq, float damp, float dt)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.012f)); float h = dt / n; float w = freq * 6.2832f;
            for (int i = 0; i < n; i++) { v += ((target - x) * w * w - 2 * damp * w * v) * h; x += v * h; }
            return x;
        }
    }

    public static class IK
    {
        /// y, z 為相對髖部的目標；bend +1 膝蓋向前（人、前腳），-1 飛節向後（後腳）
        public static void Leg(float y, float z, float l1, float l2, float bend, out float a, out float b)
        {
            float d = Mathf.Clamp(Mathf.Sqrt(y * y + z * z), Mathf.Abs(l1 - l2) + 0.02f, (l1 + l2) * 0.9985f);
            float dir = Mathf.Atan2(-z, -y) * Mathf.Rad2Deg;
            float A = Mathf.Acos(Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1)) * Mathf.Rad2Deg;
            float K = 180 - Mathf.Acos(Mathf.Clamp((l1 * l1 + l2 * l2 - d * d) / (2 * l1 * l2), -1, 1)) * Mathf.Rad2Deg;
            a = dir - A * bend; b = K * bend;
        }
        public static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    }

    /// 人形角色的動作：混合專業動作片段，再加上地形、慣性、視線等即時修正
    public partial class HumanAnim
    {
        public enum Mode { Ground, Air, Swim, Ride }
        public Rig r; public float phase, speed, scale = 1; public System.Action<float> onStep; public float land;
        // 戰鬥
        public bool graceful; float groundSpeed,smoothedTurn;
        public bool souls; public bool armed, twoHand, fp, undead, guard; public float atk = -1, aim, block, flinch, dead, roll = -1; public int atkKind; public string atkClip; public Weapon weapon; public bool rideDragon; public float rideLean; public float lookYaw, lookPitch; public string idle = "Idle", walk = "Walk";
        readonly Pose p = new Pose(), a = new Pose(), b = new Pose(), last = new Pose(), from = new Pose(); float fade, fadeDur = 1; int state = -1; float idleT, lastYaw, legYaw, gL, gR, shiftJab; int lastStep, lastKind; string lastIdle; float lastAtk = -1; Vector2 dir = new Vector2(0, 1), lastLv, acc; Spring lean, side, dip, c1, c2, c3, cs;
        readonly float T1, T2; float hipFix; readonly Vector3 legL, legR; readonly bool shield, bow;
        public HumanAnim(Rig rig)
        {
            r = rig; r.smooth = true; if (rig.face) rig.face.Bind(this); idleT = Random.value * 10; phase = Random.value; T1 = -r.rest["shinL"].y; T2 = -r.rest["footL"].y; legL = r.rest["legL"]; legR = r.rest["legR"]; bool old = Mathf.Abs(T1 - 0.40f) > 0.01f; hipFix = old ? -0.008f - legL.y + (T1 + T2 - 0.829f) - 0.02f : 0; shield = r.Has("shieldH"); bow = r.Has("heldL");
        }
        /// 怪物模型：讓腳踝剛好在牠自己的高度
        public void Fit(Mod q) { hipFix = q.joint[Motion.FootL].y - .112f - legL.y; }
        static float P01(float x) { return x - Mathf.Floor(x); }
        static Quaternion E(float x, float y = 0, float z = 0) { return Quaternion.Euler(x, y, z); }
        void Snap(float d) { from.Copy(last); fade = fadeDur = d; }

        public void Tick(float dt, Vector3 vel, float heading, Mode mode, bool terrain)
        {
            idleT += dt; float t = idleT; var lv = Quaternion.Euler(0, -heading, 0) * new Vector3(vel.x, 0, vel.z) / scale; float sp = new Vector2(lv.x, lv.z).magnitude; groundSpeed=sp; speed = Mathf.Lerp(speed, sp, 1 - Mathf.Exp(-(souls?14:10) * dt));
            float turn = Mathf.Clamp(Mathf.DeltaAngle(lastYaw, heading) / Mathf.Max(dt, 0.001f), -300, 300); lastYaw = heading;
            smoothedTurn=Mathf.Lerp(smoothedTurn,turn,1-Mathf.Exp(-13*dt)); if(souls)turn=smoothedTurn;
            if (sp > 0.3f) dir = Vector2.Lerp(dir, new Vector2(lv.x, lv.z).normalized, 1 - Mathf.Exp(-10 * dt));
            land = Mathf.Max(0, land - dt * 2.2f); flinch = Mathf.Max(0, flinch - dt * (souls ? 1.75f : 3.2f));
            bool attack = atk >= 0 && mode != Mode.Ride; int st = dead > 0 ? 5 : roll >= 0 ? 4 : mode == Mode.Ride ? 3 : mode == Mode.Swim ? 2 : mode == Mode.Air ? 1 : attack ? 6 : 0; if (st != state) { if (state >= 0) Snap(st == 6 ? .115f : st == 4 ? .085f : st == 5 ? .14f : state == 6 ? .30f : .19f); state = st; }
            if (attack && atk < lastAtk)
            {
                // 下一刀從上一刀的收勢轉入起手，腳掌仍由 Plant 穩定。
                Snap(atkClip != null ? chainBlend : .155f);
                shiftJab = 1 - shiftJab;
            }
            lastAtk = attack ? atk : -1;
            float w = IK.S(0.10f, 0.9f, speed), run = IK.S(5.6f, 7.6f, speed), jog = IK.S(1.9f, 4.0f, speed); bool pose = st != 3;
            if (st == 3) { Ride(t, vel); r.Off("armL", 0, 0, 0); r.Off("armR", 0, 0, 0); foreach (var h in new[] { "handL", "handR", "toeL", "toeR" }) r.RotK(h, 20, 0); if (atk >= 0) { Clip(a); r.Rot("torso", a.q[Motion.Torso], 40); r.Rot("armR", a.q[Motion.ArmR], 50); r.Rot("foreR", a.q[Motion.ForeR], 50); r.Rot("handR", a.q[Motion.HandR], 50); } }
            else
            {
                float ex = 0; bool sl = souls && !undead && !fp; bool heavy = weapon == Weapon.Axe || weapon == Weapon.Halberd; if (st == 5) Motion.Get(sl ? "MDeath" : "Death").Sample(Mathf.Lerp(0.04f, 1, dead), p); else if (st == 4) { if (sl && Motion.All.ContainsKey("MRoll")) Motion.Get("MRoll").Sample(roll, p); else Motion.Get("Roll").Sample(Mathf.Lerp(0.03f, 0.88f, roll), p); } else if (st == 2) { Swim(dt); ex = 1.15f; } else { if (st == 1) Motion.Get("Air").Sample(t / 2.5f, p); else Ground(dt, t, w, run, jog); if (st == 6) { Clip(a); float lw = 1 - IK.S(1.2f, 4f, speed); p.Blend(a, 1, Motion.Belly, Motion.LegL); p.Blend(a, lw, 0, 1); p.Blend(a, lw, Motion.LegL, Motion.N); p.hips += (a.hips - p.hips) * lw; } if (flinch > 0.02f && atk < 0) { if (sl) { float hu = 1 - flinch, hk = IK.S(0, .10f, hu) * (1 - IK.S(.66f, 1, hu)); Motion.Get(block > .4f ? "MBlkHit" : heavy ? "GHit" : "MHit").Sample(hu, a); float still = 1 - w; p.Blend(a, hk, Motion.Belly, Motion.LegL); p.Blend(a, hk * still, 0, 1); p.Blend(a, hk * still, Motion.LegL, Motion.N); p.hips += (a.hips - p.hips) * (hk * still); } else { Motion.Get("HitChest").Sample(1 - flinch, a); p.Blend(a, Mathf.Sin(flinch * Mathf.PI) * 0.85f, Motion.Belly, Motion.LegL); } } }
                if (st <= 1) BlendDrawPose();
                if(souls && !fp && (st==0 || st==6)) Flow(st,w,run);
                if (st <= 1 || st == 6) Extra(dt, t, w, run, turn, terrain && st != 1, st);
                if (fade > 0) { fade -= dt; float k = Mathf.Clamp01(fade / fadeDur); k = MJ(0,1,k); p.Blend(from, k); }
                if (!fp) { Wrist(Motion.ForeL, Motion.HandL); Wrist(Motion.ForeR, Motion.HandR); } last.Copy(p); r.Off("hips", p.hips.x, p.hips.y - r.rest["hips"].y + hipFix + ex, p.hips.z); for (int i = 0; i < Motion.N; i++) { bool hd = i == Motion.HandL || i == Motion.HandR; r.Rot(Motion.Bones[i], hd && fp ? Quaternion.Slerp(Quaternion.identity, p.q[i], st == 6 ? 0.75f : 0.45f) : p.q[i], 60); } r.Off("armL", p.aL.x, p.aL.y, p.aL.z); r.Off("armR", p.aR.x, p.aR.y, p.aR.z);
                if (st == 0 && !drawing) Upper(t, w, run);
            }
            if (r.Has("cape2"))
            {
                float vy = Mathf.Clamp(vel.y, -14, 10); float s0 = mode == Mode.Ride ? vel.magnitude * 0.75f : speed; float wind = Mathf.Sin(t * 2.1f) * 2.5f + Mathf.Sin(t * 3.7f) * 1.5f, fl = Mathf.Sin(t * (6 + s0 * 0.3f)) * Mathf.Min(7, s0 * 0.7f); float bend = st == 3 ? 0 : Vector3.Angle(Vector3.up, p.q[0] * (p.q[1] * (p.q[2] * Vector3.up))); if (st != 3 && (p.q[0] * (p.q[1] * (p.q[2] * Vector3.up))).z < 0) bend = -bend;
                float target = 4 + Mathf.Min(48, s0 * 5.2f) - vy * 3.4f * (mode == Mode.Air ? 1 : 0) + wind + (st == 5 || st == 4 ? 0 : Mathf.Clamp(bend, -10, 60) * 0.85f); float a0 = c1.To(target, 1.7f, 0.42f, dt), b0 = c2.To(target * 0.24f + fl, 1.9f, 0.35f, dt), c = c3.To(target * 0.12f + fl * 1.1f, 2.1f, 0.32f, dt), sd = cs.To(Mathf.Clamp(-turn * 0.07f, -18, 18), 1.6f, 0.4f, dt);
                r.RotK("cape", 40, Mathf.Clamp(a0, -2, 82), 0, sd); r.RotK("cape2", 40, Mathf.Clamp(b0, -14, 44), 0, sd * 0.5f); r.RotK("cape3", 40, Mathf.Clamp(c, -18, 44), 0, sd * 0.5f);
            }
            r.Flush(dt); if(seatBlend>.001f){pvOn=false;stance=-1;locked[0]=locked[1]=false;Seated();}else Plant(dt, st, mode);
            if (!fp && firstPersonLastFrame) EndFirstPerson();
            if (!fp && !drawing && r.t.TryGetValue("heldR", out var readyWeapon)) readyWeapon.localRotation = Quaternion.identity;
            if (drawing && !fp && st != 3 && st != 4 && st != 5) DrawBody(); if (st == 3 && !fp && !armed) ReinArms(r.t["head"].position + Quaternion.Euler(0, heading, 0) * new Vector3(0, .02f, .06f) * scale, Quaternion.Euler(0, heading, 0), r.t["armR"], r.t["foreR"], r.t["handR"], r.t["armL"], r.t["foreL"], r.t["handL"], 1); Fingers(dt, st);
            BowTick(dt, st);
            if (!fp && twoHand && armed && (!drawing || drawU >= .8f) && st != 3 && st != 5 && st != 4 && r.Has("heldR")) LeftGrip();
            if (wantTrail && !fp) TrailTick(r.t.TryGetValue("heldR", out var hw) ? hw : null, Vector3.zero);
            if (shield && armed && !(drawing && drawU < .42f) && !fp && st != 4 && st != 5) { var f0 = Quaternion.Euler(0, heading, 0) * Vector3.forward; var r0 = Quaternion.Euler(0, heading, 0) * Vector3.right; var fr = r.t["foreL"]; float bk = st == 0 ? block : 0; var nm = Vector3.Slerp((f0 * 0.45f - r0).normalized, (f0 - r0 * 0.12f).normalized, bk); ShieldFace(nm, Vector3.Lerp(Vector3.up - f0 * 0.18f, Vector3.up, bk), fr.TransformPoint(new Vector3(0, -0.15f, 0)) + nm * 0.125f * scale, 0.94f); }
        }

        // ───── 腳釘在地上：攻擊時由支撐腳推算身體該往前多少，再把著地的腳鎖在原位 ─────
        Quaternion previousHeading; public System.Action<Vector3> onRoot; Vector3 pvL, pvR, rootAt, rootV; int stance = -1; bool pvOn; readonly Vector3[] lockAt = new Vector3[2], slip = new Vector3[2]; readonly bool[] locked = new bool[2]; readonly float[] lift = new float[2]; float toeH = -1;
        void Plant(float dt, int st, Mode mode)
        {
            if (dt <= 0 || !r.t.TryGetValue("toeL", out var tl) || !r.t.TryGetValue("toeR", out var tr)) { pvOn = false; stance = -1; return; } if (toeH < 0) toeH = (r.rest["hips"].y + r.rest["legL"].y + r.rest["shinL"].y + r.rest["footL"].y + r.rest["toeL"].y);
            bool stand = st == 0 && speed < .16f, act = st == 6 && mode == Mode.Ground; var root = r.root; if (!stand && !act) { pvOn = false; stance = -1; for (int i = 0; i < 2; i++) { locked[i] = false; slip[i] = Vector3.zero; lift[i] = 0; } return; }
            float gy = root.position.y, lim = (toeH + .045f) * scale; float hL = tl.position.y - gy, hR = tr.position.y - gy;
            if (act && onRoot != null && (!fp || atkClip != null))
            {
                if (pvOn)
                {
                    if (stance < 0) stance = hL < hR ? 0 : 1; else if (stance == 0 && hR < hL - .018f * scale) stance = 1; else if (stance == 1 && hL < hR - .018f * scale) stance = 0;
                    // 滑鼠轉向時把上幀的腳換到相同朝向，避免轉身造成平移。
                    var prev = (stance == 0 ? pvL : pvR) - rootAt;
                    if (fp) prev = (root.rotation * Quaternion.Inverse(previousHeading)) * prev;
                    var dr = (stance == 0 ? tl.position : tr.position) - root.position - prev;
                    dr.y = 0; var mv = -dr; float mh = Mathf.Min(hL, hR); if (mh > lim + .07f * scale) mv = rootV * dt; else { mv = Vector3.ClampMagnitude(mv, 7.5f * scale * dt); rootV = Vector3.Lerp(rootV, mv / dt, 1 - Mathf.Exp(-18 * dt)); }
                    if (mv.sqrMagnitude > 1e-10f) onRoot(mv);
                }
                else { rootV = Vector3.zero; stance = -1; }
            }
            // 著地的腳鎖住；離開太遠就抬起來重新站好
            for (int i = 0; i < 2; i++)
            {
                var toe = i == 0 ? tl : tr; float h = toe.position.y - root.position.y; bool low = h < lim; var w = toe.position; if (low && !locked[i] && slip[i].sqrMagnitude < 4e-4f * scale * scale) { locked[i] = true; lockAt[i] = w; }
                if (locked[i]) { var d = lockAt[i] - w; d.y = 0; if (!low || d.magnitude > (act ? .26f : .17f) * scale) { locked[i] = false; lift[i] = low ? 1 : 0; } else slip[i] = d; }
                if (!locked[i]) { slip[i] = Vector3.MoveTowards(slip[i], Vector3.zero, dt * 1.5f * scale); lift[i] = Mathf.MoveTowards(lift[i], 0, dt * 5); }
                var o = slip[i]; if (lift[i] > 0) o.y += Mathf.Sin(lift[i] * Mathf.PI) * .05f * scale; if (o.sqrMagnitude > 1e-7f) LegTo(i == 0 ? "L" : "R", o);
            }
            pvL = tl.position; pvR = tr.position; rootAt = root.position; previousHeading = root.rotation; pvOn = true;
        }
        /// 整條腿跟著腳踝移動 off，膝蓋方向與腳掌角度不變
        void LegTo(string q, Vector3 off)
        {
            var A = r.t["leg" + q]; var K = r.t["shin" + q]; var F = r.t["foot" + q]; var rot = F.rotation; var a = A.position; var tg = F.position + off; float l1 = (K.position - a).magnitude, l2 = (F.position - K.position).magnitude; var d = tg - a; float D = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .02f, (l1 + l2) * .9985f); d = d.normalized;
            var pole = K.position - a; pole -= d * Vector3.Dot(pole, d); if (pole.sqrMagnitude < 1e-5f) pole = r.root.forward; pole.Normalize(); float c = (l1 * l1 + D * D - l2 * l2) / (2 * l1 * D), sn = Mathf.Sqrt(Mathf.Max(0, 1 - c * c)); var k = a + (d * c + pole * sn) * l1;
            A.rotation = Quaternion.FromToRotation(K.position - a, k - a) * A.rotation; K.rotation = Quaternion.FromToRotation(F.position - K.position, a + d * D - K.position) * K.rotation; F.rotation = rot;
        }

        /// 依武器挑選攻擊片段
        public string clip = "";
        void Clip(Pose o)
        {
            if (atkClip != null) { clip = atkClip; Motion.Get(atkClip).Strike(atk, o); return; }
            string c; if (undead && weapon == Weapon.None) c = "Scratch"; else switch (weapon) { case Weapon.Sword: case Weapon.Dagger: if (souls && !fp && !undead) { c = atkKind == 1 ? "M2" : atkKind == 2 ? "M3" : "M1"; break; } c = atkKind == 1 ? "SwordB" : atkKind == 2 ? "SwordC" : "SwordA"; break; case Weapon.Axe: if (souls && !fp) { c = atkKind == 2 ? "G2" : "G1"; break; } c = atkKind == 2 ? "SwordAtk" : atkKind == 1 ? "SwordB" : "H1"; break; case Weapon.Halberd: if (souls && !fp) { c = atkKind == 0 ? "G2" : "G3"; break; } c = atkKind == 0 ? "H1" : "H2"; break; case Weapon.Club: c = atkKind == 2 ? "H2" : "H1"; break; case Weapon.Hammer: c = "SwordAtk"; break; default: c = shiftJab > 0.5f ? "Cross" : "Jab"; break; }
            clip = c; Motion.Get(c).Strike(atk, o);
        }

        void Ground(float dt, float t, float w, float run, float jog)
        {
            if (souls && !undead && !fp && !guard) { Souls(dt, t, w, run, jog); return; }
            string id = block > 0.4f && shield ? "ShieldIdle" : armed && !fp && !bow && !guard ? undead ? "ZombieIdle" : souls ? "KIdle" : "SwordIdle" : undead ? "ZombieIdle" : idle; if (id != lastIdle) { if (lastIdle != null) Snap(0.32f); lastIdle = id; } var im = Motion.Get(id); im.Sample(t / im.length, p);
            // 側移與後退：骨盆轉向移動方向，後退時倒著播放
            float ang = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg; bool back = Mathf.Abs(ang) > 100; if (back) ang -= 180 * Mathf.Sign(ang); legYaw = Mathf.Lerp(legYaw, Mathf.Clamp(ang, -75, 75) * w, 1 - Mathf.Exp(-9 * dt));
            bool sl = souls && !undead && !fp; var wk = Motion.Get(undead && jog < 0.3f ? "ZombieWalk" : sl ? "KWalk" : walk); float L = sl ? Mathf.Lerp(Mathf.Lerp(1.74f, 3.25f, jog), 5.9f, run) : Mathf.Lerp(Mathf.Lerp(1.33f, 5.1f, jog), 5.9f, run); float dp = speed * dt / L * (back ? -1 : 1); phase = P01(phase + dp);
            if (w > 0.001f) { wk.Sample(phase, a); if (jog > 0.001f) { Motion.Get(sl ? "KRun" : "Jog").Sample(phase, b); a.Blend(b, jog); } if (sl && !armed) { Motion.Get(walk).Sample(phase, b); a.Blend(b, 0.85f * (1 - jog), Motion.ArmL, Motion.LegL); if (jog > .001f) { Motion.Get("Jog").Sample(phase, b); a.Blend(b, 0.85f * jog, Motion.ArmL, Motion.LegL); } } if (run > 0.001f) { Motion.Get("Sprint").Sample(phase, b); a.Blend(b, run); }
                if (armed && !fp && !bow && !guard) { Motion.Get(sl ? "KIdle" : "SwordIdle").Sample(t / (sl ? 4.33f : 1.667f), b); a.Blend(b, sl ? 0.22f * (1 - jog) : 0.62f * (1 - jog) + 0.30f * jog * (1 - run), Motion.ArmL, Motion.LegL); if (shield) { Motion.Get("ShieldIdle").Sample(t / 2.5f, b); a.Blend(b, 0.55f * (1 - run), Motion.ArmL, Motion.ArmR); } }
                p.Blend(a, w); if (Mathf.Abs(legYaw) > 1) { p.q[0] = E(0, legYaw) * p.q[0]; p.q[1] = E(0, -legYaw * 0.5f) * p.q[1]; p.q[2] = E(0, -legYaw * 0.5f) * p.q[2]; } }
            if (block > 0.02f) { if (shield) Motion.Get("ShieldIdle").Sample(t / 2.5f, a); else Motion.Get("Block").Sample(0.34f, a); p.Blend(a, block, shield ? Motion.Torso : Motion.Belly, Motion.LegL); }
            int st = phase < 0.5f ? 0 : 1; if (st != lastStep) { lastStep = st; if (w > 0.4f) onStep?.Invoke(run); }
        }

        // ================= 魂系步伐：壓低重心、側移、倒退、舉盾 =================
        readonly Pose d4 = new Pose(); float wL, wR, wB; string mvId;
        // Preserve attack timing and planted feet. Wind the shoulders, then let the head settle last.
        void Flow(int st,float move,float run)
        {
            if(st==6)
            {
                if(bow || atk<0)return;
                float sign=(atkKind&1)==0?1f:-1f;
                float load=MJ(0,.20f,atk)*(1-MJ(.20f,.39f,atk));
                float finish=MJ(.48f,.68f,atk)*(1-MJ(.68f,.98f,atk));
                float arc=sign*(load-finish)*(graceful?6.8f:4f)*(twoHand?.7f:1);
                p.q[Motion.Belly]=E(-load*1.8f,-arc*.44f,-arc*.3f)*p.q[Motion.Belly];
                p.q[Motion.Torso]=E(0,arc,arc*.48f)*p.q[Motion.Torso];
                p.q[Motion.Head]=E(-finish,-arc*.58f,-arc*.22f)*p.q[Motion.Head];
                if(!shield && !twoHand && graceful)
                    p.q[Motion.ArmL]=E(-4*finish,5*load,7*finish)*p.q[Motion.ArmL];
                return;
            }
            float k=move*(1-block)*(1-aim);
            if(k<.001f)return;
            float wave=Mathf.Sin(phase*2*Mathf.PI), pass=Mathf.Cos(phase*2*Mathf.PI);
            float counter=k*(graceful?3.6f:2.1f)*(1-.32f*run)*wave;
            p.hips.x=p.hips.x*(1-.25f*k)+counter*.0011f;
            p.hips.y=Mathf.Lerp(p.hips.y,r.rest["hips"].y,k*(graceful?.19f:.11f));
            p.q[Motion.Belly]=E(-k*(graceful?2.1f:1.1f),counter*.42f,counter*.34f)*p.q[Motion.Belly];
            p.q[Motion.Torso]=E(0,-counter,-counter*.48f)*p.q[Motion.Torso];
            p.q[Motion.Head]=E(.65f*k, counter*.55f, .13f*counter)*p.q[Motion.Head];
            if(!armed && !drawing)
            {
                float relax=k*(graceful?5f:3f);
                p.q[Motion.ForeL]=E(-relax*(1+pass*.4f),0,0)*p.q[Motion.ForeL];
                p.q[Motion.ForeR]=E(-relax*(1-pass*.4f),0,0)*p.q[Motion.ForeR];
            }
        }
        void Souls(float dt, float t, float w, float run, float jog)
        {
            bool heavy = weapon == Weapon.Axe || weapon == Weapon.Halberd, hold = armed && !bow; string id = !hold ? idle : heavy ? "GIdle" : shield ? "MIdle" : "KIdle"; if (id != lastIdle) { if (lastIdle != null) Snap(0.32f); lastIdle = id; } var im = Motion.Get(id); im.Sample(t / im.length, p); legYaw = Mathf.Lerp(legYaw, 0, 1 - Mathf.Exp(-9 * dt));
            // 依移動方向混合前進、後退、左右側移
            float ek = 1 - Mathf.Exp(-9 * dt), dx = dir.x, dy = dir.y; float tb = Mathf.Clamp01(-dy * 1.25f), tl = Mathf.Clamp01(-dx * 1.15f - .12f), tr = Mathf.Clamp01(dx * 1.15f - .12f); float sum = Mathf.Max(1, tb + tl + tr); wB = Mathf.Lerp(wB, tb / sum, ek); wL = Mathf.Lerp(wL, tl / sum, ek); wR = Mathf.Lerp(wR, tr / sum, ek); float wF = Mathf.Max(0, 1 - wB - wL - wR);
            float Lw = 1.58f * wF + 1.37f * wB + 1.34f * (wL + wR), Lr = 2.85f * wF + 2.24f * wB + 2.24f * (wL + wR), L = Mathf.Lerp(Mathf.Lerp(Lw, Lr, jog), 5.9f, run * wF); // Advance by travelled distance, blending cadence rather than switching clips mid-stride.
            float cadence=Mathf.Lerp(groundSpeed,speed,.16f)/Mathf.Max(.8f,L);
            phase = P01(phase + dt*Mathf.Min(1.88f,cadence));
            if (w > 0.001f)
            {
                Dir4(heavy && hold ? "GWalk" : "MWalk", "MWalkB", "MStrL", "MStrR", a, wF); if (jog > .001f) { Dir4(heavy && hold ? "GRun" : "MRun", "MRunB", "MRunL", "MRunR", b, wF); a.Blend(b, jog); }
                if (!hold) { Motion.Get(walk).Sample(phase, b); a.Blend(b, .90f * (1 - jog), Motion.ArmL, Motion.LegL); if (jog > .001f) { Motion.Get("Jog").Sample(phase, b); a.Blend(b, .90f * jog, Motion.ArmL, Motion.LegL); } }
                if (run > .001f) { Motion.Get("Sprint").Sample(phase, b); a.Blend(b, run * wF); }
                p.Blend(a, w);
            }
            if (block > .02f) { Motion.Get(shield ? "MBlk" : heavy ? "GBlk" : "Block").Sample(shield || heavy ? t / 1.4f : .34f, a); p.Blend(a, block, Motion.Belly, Motion.LegL); float st0 = block * (1 - w); if (shield || heavy) { p.Blend(a, st0, 0, 1); p.Blend(a, st0, Motion.LegL, Motion.N); p.hips += (a.hips - p.hips) * st0; } }
            int st = phase < 0.5f ? 0 : 1; if (st != lastStep) { lastStep = st; if (w > 0.4f) onStep?.Invoke(run); }
        }
        void Dir4(string f, string bk, string l, string r2, Pose o, float wF)
        {
            Motion.Get(f).Sample(phase, o); float s = wF; void Add(string c, float k) { if (k < .01f) return; Motion.Get(c).Sample(phase, d4); s += k; o.Blend(d4, k / s); } Add(bk, wB); Add(l, wL); Add(r2, wR);
        }

        /// 人體工學：手腕本身幾乎不能扭轉，扭轉由前臂帶動；掌屈背屈、左右偏都限制在真人的活動範圍
        void Wrist(int fore, int hand)
        {
            var q = p.q[hand]; if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); float tw = 2 * Mathf.Atan2(q.y, q.w) * Mathf.Rad2Deg; if (tw > 180) tw -= 360; else if (tw < -180) tw += 360; float e = Mathf.Clamp(tw, -80, 80); var T = Quaternion.AngleAxis(e, Vector3.up);
            p.q[fore] = p.q[fore] * T; var s = Quaternion.Inverse(T) * q; if (s.w < 0) s = new Quaternion(-s.x, -s.y, -s.z, -s.w); float rt = Mathf.Clamp(2 * Mathf.Atan2(s.y, s.w) * Mathf.Rad2Deg, -10, 10); s = s * Quaternion.Inverse(Quaternion.AngleAxis(2 * Mathf.Atan2(s.y, s.w) * Mathf.Rad2Deg, Vector3.up)); if (s.w < 0) s = new Quaternion(-s.x, -s.y, -s.z, -s.w);
            float sn = Mathf.Sqrt(s.x * s.x + s.z * s.z), an = 2 * Mathf.Atan2(sn, s.w) * Mathf.Rad2Deg; float dv = sn > 1e-4f ? s.x / sn * an : 0, fl = sn > 1e-4f ? s.z / sn * an : 0; float el = Mathf.Sqrt(dv * dv / (22f * 22f) + fl * fl / (46f * 46f)); if (el > 1) { float k = (1 + .18f * (1 - 1 / el)) / el; dv *= k; fl *= k; } float m = Mathf.Sqrt(dv * dv + fl * fl);
            var sw = m > .01f ? Quaternion.AngleAxis(m, new Vector3(dv / m, 0, fl / m)) : Quaternion.identity; p.q[hand] = sw * Quaternion.AngleAxis(rt, Vector3.up);
        }

        /// 慣性前後傾、轉彎側傾、視線、踩在斜坡上的腳
        void Extra(float dt, float t, float w, float run, float turn, bool terrain, int st)
        {
            var now = dir * speed; var ac = (now - lastLv) / Mathf.Max(dt, 0.001f); lastLv = now; acc = Vector2.Lerp(acc, Vector2.ClampMagnitude(ac, 16), 1 - Mathf.Exp(-9 * dt)); float brake = Mathf.Clamp01(-acc.y / 11) * Mathf.Clamp01(speed / 2);
            float ln = lean.To(Mathf.Clamp(acc.y * 1.0f, -12, 9) * (fp ? 0.3f : 1), 1.4f, 0.62f, dt), tr = side.To(Mathf.Clamp(-turn * 0.018f * Mathf.Min(speed, 9) * 0.45f - acc.x * 0.4f, -13, 13), 1.5f, 0.62f, dt); if(souls && !fp){ln*=.67f;tr*=.72f;brake*=.60f;} if (st == 6) { ln *= 0.3f; tr *= 0.3f; }
            p.q[1] = E(ln * 0.5f + land * 16, 0, tr * 0.5f) * p.q[1]; p.q[2] = E(ln * 0.5f + land * 12 + lookPitch * 0.12f, lookYaw * 0.18f, tr * 0.5f) * p.q[2]; p.q[3] = E(-ln * 0.7f - land * 14 + lookPitch * 0.8f, lookYaw * 0.8f + Mathf.Clamp(turn * 0.05f, -16, 16) * (1 - aim), -tr * 0.5f) * p.q[3];
            float drop = 0; if (terrain) { var root = r.root; var pos = root.position; var rt = root.right * 0.12f * scale; float gl = Mathf.Clamp((WorldMap.Height(pos.x - rt.x, pos.z - rt.z) - pos.y) / scale, -0.32f, 0.32f), gr = Mathf.Clamp((WorldMap.Height(pos.x + rt.x, pos.z + rt.z) - pos.y) / scale, -0.32f, 0.32f); gL = Mathf.Lerp(gL, gl, 1 - Mathf.Exp(-14 * dt)); gR = Mathf.Lerp(gR, gr, 1 - Mathf.Exp(-14 * dt)); drop = Mathf.Min(0, Mathf.Min(gL, gR)) * 0.85f; } else { gL = Mathf.Lerp(gL, 0, 1 - Mathf.Exp(-14 * dt)); gR = Mathf.Lerp(gR, 0, 1 - Mathf.Exp(-14 * dt)); }
            float d = drop + dip.To(-land * 0.30f - brake * 0.06f, 2.8f, 0.62f, dt); if (st == 1) d = 0; p.hips.y += d; Foot(Motion.LegL, legL, (st == 1 ? 0 : gL) - d); Foot(Motion.LegR, legR, (st == 1 ? 0 : gR) - d);
        }
        /// 髖部或地面高度改變時，彎曲膝蓋讓腳掌留在原處
        void Foot(int l, Vector3 off, float dy)
        {
            if (Mathf.Abs(dy) < 0.002f) return; var leg = p.q[l]; var shin = p.q[l + 1]; var a0 = leg * new Vector3(0, -T1, 0); var b0 = (leg * shin) * new Vector3(0, -T2, 0); var d0 = a0 + b0; var inv = Quaternion.Inverse(p.q[0]); var d1 = d0 + inv * new Vector3(0, dy, 0); float len = Mathf.Clamp(d1.magnitude, 0.25f, (T1 + T2) * 0.998f); d1 = d1.normalized * len;
            float K(float x) { return 180 - Mathf.Acos(Mathf.Clamp((T1 * T1 + T2 * T2 - x * x) / (2 * T1 * T2), -1, 1)) * Mathf.Rad2Deg; } var foot = leg * shin * p.q[l + 2]; shin = Quaternion.AngleAxis(K(len) - K(Mathf.Min(d0.magnitude, (T1 + T2) * 0.998f)), Vector3.right) * shin; var dc = a0 + (leg * shin) * new Vector3(0, -T2, 0); leg = Quaternion.FromToRotation(dc, d1) * leg; p.q[l] = leg; p.q[l + 1] = shin; p.q[l + 2] = Quaternion.Inverse(leg * shin) * foot;
        }
        void Swim(float dt) { float w = IK.S(0.2f, 1.4f, speed); phase = P01(phase + dt * (0.45f + speed * 0.14f)); Motion.Get("SwimIdle").Sample(idleT / 3.33f, p); Motion.Get("Swim").Sample(phase, a); p.Blend(a, w); }

        static void Solve(Transform A, Transform F, Transform H, Vector3 target, Vector3 pole)
        {
            float l1 = (F.position - A.position).magnitude, l2 = (H.position - F.position).magnitude; var to = target - A.position; float d = Mathf.Clamp(to.magnitude, 0.08f, (l1 + l2) * 0.997f); var n = to.normalized; pole = (pole - n * Vector3.Dot(pole, n)).normalized; float c = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d); var el = A.position + n * (l1 * c) + pole * (l1 * Mathf.Sqrt(Mathf.Max(0, 1 - c * c)));
            A.rotation = Quaternion.FromToRotation(F.position - A.position, el - A.position) * A.rotation; F.rotation = Quaternion.FromToRotation(H.position - F.position, A.position + n * d - F.position) * F.rotation;
        }
        /// 騎乘握韁：兩手分在馬頸左右、同樣高度，拳心相對、拇指在上，手腕和前臂成一直線
        void ReinArms(Vector3 eye, Quaternion yaw, Transform A, Transform F, Transform H, Transform B, Transform C, Transform D, float k)
        {
            float bobY = Mathf.Sin(idleT * 1.5f) * .004f, w = rideDragon ? .205f : .165f, y = rideDragon ? -.42f : -.40f, z = rideDragon ? .45f : .43f;
            for (int i = 0; i < 2; i++) { float q = i == 0 ? 1 : -1; var g = eye + yaw * (new Vector3(w * q, y + bobY, z) * scale); var rot = Quaternion.LookRotation(yaw * new Vector3(-.20f * q, .93f, .30f), yaw * new Vector3(.10f * q, .26f, -.96f)); var pole = yaw * new Vector3(.34f * q, -1, -.45f); if (i == 0) Two(A, F, H, g, pole, rot, k, 9); else Two(B, C, D, g, pole, rot, k, 9); }
        }
        Vector3 swR, swL; float fpK, fpRun; Quaternion lastCam = Quaternion.identity; Vector2 sway;
        /// 第一人稱：雙手固定在視野下方，手掌握住刀柄；鏡頭定位後才呼叫
        void PoseFirstPerson(Transform cam, bool riding, float dt)
        {
            { var kt = Vector3.zero; if (atk >= 0 && fp && !riding && armed && !bow && atkClip != null) kt = fpKick; if (drawing && fp && !riding) { float lk = MJ(0, .27f, drawU) * (1 - MJ(.36f, .82f, drawU)), se = Mathf.Sin(Mathf.PI * MJ(.78f, 1, drawU)); kt += drawBack ? new Vector3(-3 * lk + se, 5 * lk, 2 * lk) : new Vector3(11 * lk - 1.1f * se, -10 * lk + .8f * se, -2.6f * lk); } kick = Vector3.Lerp(kick, kt, 1 - Mathf.Exp(-(drawing ? 9 : 22) * dt)); }
            bool cut = atk >= 0 && armed && !riding && !bow && atkClip != null;
            if (cut && atk < cutT)
            {
                cutFrom = poseNow;
                // 第一人稱由鏡頭空間另外解手臂，保留上一幀的動作和混合權重。
                fpBlendLeft = cutT <= 1 ? chainBlend : 0;
                if (fpBlendLeft > 0)
                {
                    fpFrom.Copy(fa);
                    fpFromWeight = fpWeight;
                }
            }
            cutT = cut ? atk : 9;
            bool jog = !armed && !riding && speed > 4.2f && state == 0 && atk < 0; InspectTick(dt, riding); bool insp = inspK > 0.001f && !riding && !cut, dr = drawing && armed && !bow && !riding && !cut; if (dr) insp = false;
            bool on = (cut || armed && atk < 0 || riding && atk < 0 || jog || insp && atk < 0 || dr) && dead <= 0 && roll < 0; fpK = Mathf.MoveTowards(fpK, on ? 1 : 0, dt * (on ? jog ? 3.5f : 6 : 14)); if (r.t.TryGetValue("heldR", out var held)) held.localRotation = Quaternion.identity; if (fpK <= 0.001f) { lastCam = cam.rotation; if (trailGo) trailGo.SetActive(false); return; } float k = fpK * fpK * (3 - 2 * fpK);
            var dq = Quaternion.Inverse(lastCam) * cam.rotation; lastCam = cam.rotation; var e = dq.eulerAngles; float yx = Mathf.DeltaAngle(0, e.y), px = Mathf.DeltaAngle(0, e.x); sway = Vector2.Lerp(sway, new Vector2(Mathf.Clamp(-yx * 0.006f, -0.035f, 0.035f), Mathf.Clamp(px * 0.006f, -0.03f, 0.03f)), 1 - Mathf.Exp(-9 * dt));
            float w = IK.S(0.2f, 1.2f, speed), run = fpRun = Mathf.Lerp(fpRun, IK.S(5.6f, 7.6f, speed), 1 - Mathf.Exp(-7 * dt)), ph = phase * 6.2832f; var bob = new Vector3(Mathf.Sin(ph) * (0.010f + 0.014f * run), -Mathf.Abs(Mathf.Cos(ph)) * (0.012f + 0.016f * run) + 0.006f, 0) * w + new Vector3(sway.x, sway.y + Mathf.Sin(idleT * 1.6f) * 0.003f, 0); bob += new Vector3(.023f, -.042f, -.065f) * (flinch * flinch) + new Vector3(0, -.028f, -.015f) * land;
            var A = r.t["armR"]; var F = r.t["foreR"]; var H = r.t["handR"]; var B = r.t["armL"]; var C = r.t["foreL"]; var D = r.t["handL"];
            A.position = Vector3.Lerp(A.position, cam.TransformPoint(new Vector3(0.19f, -0.27f, -0.10f) * scale), k); B.position = Vector3.Lerp(B.position, cam.TransformPoint(new Vector3(-0.19f, -0.27f, -0.10f) * scale), k);
            if (riding && !armed) { ReinArms(cam.position, r.root.rotation, A, F, H, B, C, D, k); return; }
            if (jog)
            {
                for (int i = 0; i < 2; i++) { float q = i == 0 ? 1 : -1, sn = Mathf.Sin(ph) * q, f = 0.5f + 0.5f * sn, cs = Mathf.Cos(ph) * q; var l = Vector3.Lerp(new Vector3(0.265f, -0.47f, 0.20f), new Vector3(0.205f, -0.285f, 0.42f), f) + new Vector3(0, 0.018f * cs, 0); l.x *= q; var rot = Quaternion.LookRotation(cam.TransformDirection(new Vector3(-0.32f * q, 0.86f, -0.38f)), -cam.TransformDirection(new Vector3(-0.22f * q, 0.38f, 0.90f))); var pole = cam.TransformDirection(new Vector3(0.35f * q, -1, -0.55f)); if (i == 0) Two(A, F, H, cam.TransformPoint(l), pole, rot, k, 0); else Two(B, C, D, cam.TransformPoint(l), pole, rot, k, 0); }
                return;
            }
            Vector3 P(Vector3 l) { return cam.TransformPoint(l + bob); } Vector3 V(float x, float y, float z) { return cam.TransformDirection(new Vector3(x, y, z)); } bool two = twoHand;
            if (insp && !armed) { InspectHands(cam, A, F, H, B, C, D, k, bob); return; }
            if (bow) { AimBow(cam, bob, k); return; }
            // 手順著前臂：手指朝前、拇指朝上，手腕只微微下壓；劍的前傾由握法來做
            var hr = Vector3.Lerp(new Vector3(0.215f, -0.235f, 0.44f), new Vector3(0.235f, -0.255f, 0.40f), run); var th = Vector3.Lerp(new Vector3(-0.17f, 0.98f, 0.0f), new Vector3(-0.38f, 0.90f, 0.16f), run); var fg = Vector3.Lerp(new Vector3(-0.06f, -0.02f, 1f), new Vector3(-0.16f, -0.10f, 0.98f), run); if (block > 0.01f && !shield) { hr = Vector3.Lerp(hr, new Vector3(0.20f, -0.10f, 0.42f), block); th = Vector3.Lerp(th, new Vector3(-0.96f, 0.26f, 0.05f), block); fg = Vector3.Lerp(fg, new Vector3(0.1f, 0.35f, 0.93f), block); }
            // 劍有重量：轉動視角時劍尖會慢半拍
            th += new Vector3(sway.x * 3.2f, 0, -sway.y * 3.0f); var rq = Hand(th, fg); var want = cam.rotation * rq; float ck = cut ? IK.S(0, .2f, atk) * (1 - IK.S(.76f, 1, atk)) : 0;
            Two(A, F, H, cam.TransformPoint(hr + bob * (1 - ck)), V(0.42f, -1, -0.25f), want, k); var axis = H.rotation * Vector3.forward; var bl = Vector3.RotateTowards(axis, want * Vector3.forward, 30 * Mathf.Deg2Rad, 0); var ed = want * Vector3.up; ed = (ed - bl * Vector3.Dot(ed, bl)).normalized;
            float l1 = (F.position - A.position).magnitude, l2 = (H.position - F.position).magnitude; { var u = (F.position - A.position).normalized; var f = (H.position - F.position).normalized; poseIdle = new Joint { U = cam.InverseTransformDirection(u), R = cam.InverseTransformDirection(f), T = Perp(cam.InverseTransformDirection(axis), cam.InverseTransformDirection(f)), ph = Vector3.Angle(bl, f) }; }
            poseNow = poseIdle;
            if (dr)
            {
                float tw = MJ(0, .30f, drawU) * (1 - MJ(.38f, .92f, drawU)); var fr = Quaternion.Euler(0, r.root.eulerAngles.y, 0); var p3 = H.TransformPoint(GripLocal(false)); reach = new Vector2(l1, l2) / scale; var h9 = H.rotation; A.position += fr * new Vector3(-.075f, -.035f, .13f) * (tw * scale); var hint = V(.42f, -1, -.25f);
                GuideDraw(cam, ref hint, ref p3);
                DrawArm(A, F, H, cam.TransformPoint(new Vector3(.27f, -.62f, .10f) * scale), p3, bl, hint, fr, 1, out var b9, out var e9); float sw = 1 - MJ(.90f, 1, drawU); var q9 = Quaternion.Slerp(Quaternion.LookRotation(bl, ed), Quaternion.LookRotation(b9, e9), sw); bl = q9 * Vector3.forward; ed = q9 * Vector3.up;
                var u9 = (F.position - A.position).normalized; var f9 = (H.position - F.position).normalized; poseNow = new Joint { U = cam.InverseTransformDirection(u9), R = cam.InverseTransformDirection(f9), T = Perp(cam.InverseTransformDirection(bl), cam.InverseTransformDirection(f9)), ph = Vector3.Angle(bl, f9) };
            }
            bool salute=insp && held && armed && !bow && !cut && !dr &&
                (PalmSword || ToolPose || (twoHand && leftOff<0));
            if (insp && !salute)
            {
                // 上臂帶前臂、前臂帶手腕、手腕最後甩劍：直接擺關節，角度不會超出真人範圍
                poseNow = Mix(poseIdle, Inspect(inspT), inspK, inspK); reach = new Vector2(l1, l2) / scale; Quaternion a0 = A.rotation, f0 = F.rotation, h0 = H.rotation; A.position = cam.TransformPoint(Shoulder * scale); Bones(poseNow, out _, out var b, out var ee, out var hg, out var ht);
                A.rotation = Quaternion.FromToRotation(F.position - A.position, cam.TransformDirection(poseNow.U)) * A.rotation; var rd = cam.TransformDirection(poseNow.R); F.rotation = Quaternion.FromToRotation(H.position - F.position, rd) * F.rotation; var hq = Quaternion.LookRotation(cam.TransformDirection(ht), -cam.TransformDirection(hg));
                var z0 = Perp(F.forward, rd); var z1 = Perp(hq * Vector3.forward, rd); F.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(z0, z1, rd) * 0.85f, rd) * F.rotation; Quaternion a1 = A.rotation, f1 = F.rotation; A.rotation = Quaternion.Slerp(a0, a1, k); F.rotation = Quaternion.Slerp(f0, f1, k); H.rotation = Quaternion.Slerp(h0, hq, k); bl = cam.TransformDirection(b); ed = -cam.TransformDirection(ee);
            }
            if (cut) FpMocap(cam, A, F, H, B, C, D, k, dt, out bl, out ed);
            if (held) held.rotation = Quaternion.Slerp(held.rotation, Quaternion.LookRotation(bl, ed), k);
            if(salute)
                Salute(cam,A,F,H,held,k);
            // 刀光在近身避障與左手定位完成後取樣。
            if (shield && shOn)
            {
                // 平時盾牌垂在身側；舉盾時看到內側：前臂穿過皮帶、手握把手，盾面朝外
                float bk = block * block * (3 - 2 * block); var ct = Vector3.Lerp(new Vector3(-0.40f, -0.80f, 0.12f), new Vector3(-0.235f, -0.275f, 0.49f - flinch * 0.15f), bk) + new Vector3(-0.10f, 0.02f, 0) * Mathf.Sin(bk * Mathf.PI); var nm = Vector3.Slerp(V(-1, 0.05f, 0.12f), V(-0.06f, 0.05f, 1), bk).normalized; if (dr) { float sd = 1 - MJ(.42f, .94f, drawU); ct += new Vector3(-.06f, -.55f, -.16f) * sd; } var up = Vector3.Slerp(V(0.02f, 0.95f, 0.30f), V(-0.03f, 1, -0.04f), bk).normalized; var rt = Vector3.Cross(up, nm).normalized; up = Vector3.Cross(nm, rt); var c0 = P(ct);
                Two(B, C, D, c0 + (rt * 0.115f - nm * 0.078f) * scale, Vector3.Slerp(V(-0.4f, -0.2f, -1), V(-1, -0.45f, -0.2f), bk), Quaternion.LookRotation(up, -(rt * 0.93f + nm * 0.36f)), k); ShieldFace(nm, up, c0, k);
            }
            else if (cut) { }
            else if (!two && insp) InspectLeft(cam, B, C, D, held ? held.TransformDirection(new Vector3(0, -0.07f, 1)).normalized : bl, held, k, bob);
            else if (!two && !(riding)) Two(B, C, D, P(new Vector3(-0.25f, -0.32f, 0.38f)), V(-0.8f, -1, -0.2f), Quaternion.LookRotation(V(0.36f, 0.90f, 0.05f), V(-0.30f, 0.02f, -0.95f)), k); 
        }
        // ───── 拔刀、收刀：u 從 0（空手）到 1（架式） ─────
        public bool drawing, drawBack; public float drawU;
        /// 最小急動度曲線：人手伸向目標時的自然速度變化
        public static float MJ(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * x * (10 - 15 * x + 6 * x * x); }
        static Vector3 Two3(Vector3 a, Vector3 b, Vector3 c, float u, float v) { return Vector3.Slerp(Vector3.Slerp(a, b, u), Vector3.Slerp(b, c, v), v).normalized; }
        /// 右手：伸向劍柄、沿劍鞘抽出、繞過左前方、擺好架式。整段只有一條連續的路徑，手肘與前臂由它推算
        void DrawArm(Transform A, Transform F, Transform H, Vector3 p0, Vector3 p3, Vector3 b3, Vector3 pole3, Quaternion fr, float k, out Vector3 bl, out Vector3 ed)
        {
            float u = drawU; Vector3 W(float x, float y, float z) { return fr * new Vector3(x, y, z); } Vector3 g, b, ax, pole; Transform st = null; if (!drawBack) r.t.TryGetValue("stow", out st); bool pole2 = twoHand && leftOff >= 0; Quaternion a0 = A.rotation, f0 = F.rotation, h0 = H.rotation; bool hip = st;
            if (hip)
            {
                ax = st.TransformDirection(new Vector3(.105f, -.878f, -.467f)).normalized; var h = st.position - ax * .055f * scale; var lift = W(.03f, .05f, .07f) * Mathf.Sin(Mathf.PI * MJ(0, .30f, u)) * scale;
                g = p0 + (h - p0) * MJ(0, .30f, u) + lift - ax * (.60f * scale * MJ(.29f, .72f, u)) + W(0, 0, .226f) * (scale * MJ(.38f, .74f, u)); g = Vector3.Lerp(g, p3, MJ(.50f, .97f, u)); pole = Two3(W(.74f, -.242f, -.627f), W(.508f, -.576f, .641f), pole3.normalized, MJ(.116f, .511f, u), MJ(.515f, .881f, u)); b = ax;
            }
            else
            {
                var to = r.t["torso"]; ax = to.TransformDirection(pole2 ? new Vector3(-.276f, .961f, 0) : new Vector3(-.530f, -.848f, 0)).normalized; var h = to.TransformPoint(pole2 ? new Vector3(.075f, -.17f, -.205f) : new Vector3(.150f, .297f, -.205f)); var lift = W(.10f, pole2 ? .02f : .10f, -.04f) * Mathf.Sin(Mathf.PI * MJ(0, .32f, u)) * scale;
                g = p0 + (h - p0) * MJ(0, .32f, u) + lift + (pole2 ? W(.26f, .06f, .10f) : -ax * .26f + W(.02f, .06f, .10f)) * (scale * MJ(.30f, .62f, u)); g = Vector3.Lerp(g, p3, MJ(.46f, .97f, u)); pole = Two3(pole2 ? W(.9f, -.3f, -.5f) : W(.72f, .62f, .30f), pole2 ? W(.9f, -.4f, -.2f) : W(.95f, .20f, .22f), pole3.normalized, MJ(.30f, .60f, u), MJ(.52f, .92f, u));
                b = Two3(ax, pole2 ? W(.12f, .97f, .20f) : W(.30f, .42f, -.86f), b3, MJ(.34f, .64f, u), MJ(.56f, .97f, u));
            }
            Vector3 R = F.forward, hg = R, T = Vector3.up; float ph = 0; for (int it = 0; it < 4; it++)
            {
                Solve(A, F, H, g - hg * .085f * scale, pole); R = (H.position - F.position).normalized;
                if (hip)
                {
                    // 刀身以「繞前臂的角度」與「和前臂的夾角」描述，翻腕時不會突然翻轉
                    var rf = Perp(fr * Vector3.up, R); var sd = Vector3.Cross(R, rf); void An(Vector3 q, out float th, out float p) { var t = Perp(q, R); th = Mathf.Atan2(Vector3.Dot(t, sd), Vector3.Dot(t, rf)); p = Mathf.Acos(Mathf.Clamp(Vector3.Dot(q, R), -1, 1)); } An(ax, out float th0, out float p1); An(b3, out float th1, out float p2); if (th0 < 0) th0 += 2 * Mathf.PI; if (th1 > Mathf.PI * .9f) th1 -= 2 * Mathf.PI;
                    float w1 = MJ(.50f, .93f, u), w2 = MJ(.45f, .74f, u), w3 = MJ(.66f, .97f, u), th = Mathf.Lerp(th0, th1, w1); ph = Mathf.Lerp(Mathf.Lerp(p1, .84f, w2), p2, w3); T = rf * Mathf.Cos(th) + sd * Mathf.Sin(th); b = R * Mathf.Cos(ph) + T * Mathf.Sin(ph);
                }
                else { T = Perp(b, R); ph = Mathf.Acos(Mathf.Clamp(Vector3.Dot(b, R), -1, 1)); }
                float dv = Mathf.Clamp((90 - ph * Mathf.Rad2Deg) * .36f, -18, 18) * Mathf.Deg2Rad; hg = R * Mathf.Cos(dv) - T * Mathf.Sin(dv);
            }
            { float dv = Mathf.Clamp((90 - ph * Mathf.Rad2Deg) * .36f, -18, 18) * Mathf.Deg2Rad; var ht = T * Mathf.Cos(dv) + R * Mathf.Sin(dv); var hq = Quaternion.LookRotation(ht, -hg); var z0 = Perp(F.forward, R); var z1 = Perp(ht, R); F.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(z0, z1, R) * .85f, R) * F.rotation; H.rotation = Quaternion.Slerp(Quaternion.LookRotation(Perp(H.forward, R), -R), hq, MJ(0, .24f, u)); }
            bl = b; var e = R * Mathf.Sin(ph) - T * Mathf.Cos(ph); ed = -e; float w = k * MJ(0, .13f, u) * (1 - MJ(.90f, 1, u)); if (w < .999f) { Quaternion a1 = A.rotation, f1 = F.rotation, h1 = H.rotation; A.rotation = Quaternion.Slerp(a0, a1, w); F.rotation = Quaternion.Slerp(f0, f1, w); H.rotation = Quaternion.Slerp(h0, h1, w); }
        }
        /// 第三人稱：肩膀與視線先轉向劍鞘，手跟上；左手扶鞘口，或把背後的盾牌繞到身前
        void DrawBody()
        {
            float u = drawU; if (!r.t.TryGetValue("heldR", out var held)) return; var A = r.t["armR"]; var F = r.t["foreR"]; var H = r.t["handR"]; var ro = r.root; var fr = ro.rotation; float tw = MJ(0, .30f, u) * (1 - MJ(.38f, .92f, u)), lk = MJ(0, .22f, u) * (1 - MJ(.34f, .74f, u));
            var gn = H.TransformPoint(GripLocal(false)); var bn = H.forward;
            tw *= 1 - .65f * drawWeight; var tq = Quaternion.AngleAxis((drawBack ? 16 : -24) * tw, ro.up) * Quaternion.AngleAxis((drawBack ? -3 : 7) * tw, ro.right); r.t["torso"].rotation = tq * r.t["torso"].rotation; r.t["head"].rotation = Quaternion.AngleAxis(drawBack ? 10 * lk : -6 * lk, ro.up) * Quaternion.AngleAxis(drawBack ? 0 : 15 * lk, ro.right) * Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(tq), .75f) * r.t["head"].rotation;
            float correction = drawBack ? 1 : 1 - drawWeight * MJ(.38f, .72f, u) * .88f;
            DrawArm(A, F, H, gn, gn, bn, ro.right * .42f - ro.up - ro.forward * .25f, fr, correction, out var bl, out var ed);
            float sw = correction * (1 - MJ(.90f, 1, u)); held.localRotation = Quaternion.identity; if (u > .28f) held.rotation = Quaternion.Slerp(H.rotation, Quaternion.LookRotation(bl, ed), sw);
            var B = r.t["armL"]; var C = r.t["foreL"]; var D = r.t["handL"]; Quaternion b0 = B.rotation, c0 = C.rotation, d0 = D.rotation;
            if (shield) { float w = MJ(.04f, .38f, u) * (1 - MJ(.46f, .94f, u)); var tg = r.t["hips"].position + fr * new Vector3(-.31f, .16f, -.20f) * scale; Solve(B, C, D, Vector3.Lerp(D.position, tg, w), fr * new Vector3(-.9f, .1f, -.5f)); B.rotation = Quaternion.Slerp(b0, B.rotation, w); C.rotation = Quaternion.Slerp(c0, C.rotation, w); }
            else if (!drawBack && r.t.TryGetValue("stow", out var st)) { float w = MJ(0, .26f, u) * (1 - MJ(.62f, .97f, u)); var ax = st.TransformDirection(new Vector3(.105f, -.878f, -.467f)).normalized; var gl = st.position + (ax * .10f - ro.right * .035f - ro.forward * (.05f * MJ(.30f, .60f, u))) * scale; var hl = Quaternion.LookRotation(-ax, -(ro.right * .7f + ro.forward * .5f).normalized); Solve(B, C, D, gl - hl * BodyMesh.GripL * scale, -ro.right - ro.forward * .8f); D.rotation = hl; B.rotation = Quaternion.Slerp(b0, B.rotation, w); C.rotation = Quaternion.Slerp(c0, C.rotation, w); D.rotation = Quaternion.Slerp(d0, D.rotation, w); }
        }

        // ───── 檢視武器：舉到眼前、翻轉看兩面、橫過來用左手撫過劍身 ─────
        public float inspT = -1, inspK; public bool Inspecting { get { return inspT >= 0; } }
        const float Slow = 1.9f; bool shOn = true; Joint inspCur; 
        // 依裝備模型而非傷害類別分派。錘與劍共用戰鬥類別，但手不能滑過帶刺的錘頭。
        public string inspectModel;
        public bool bluntHead => inspectModel=="w_mace" || inspectModel=="w_flail" || inspectModel=="w_hammer";
        bool ToolPose => bluntHead || weapon==Weapon.Axe || (twoHand && leftOff>=0);

        // 所有偏移皆在鏡頭局部空間，握點用公尺，轉刃角用度。讓相鄰的動作提早交接。
        void Signature(float t, ref Vector3 grip, ref Vector3 axis, ref float roll)
        {
            float Arc(float a,float b,float c,float d) => MJ(a,b,t)-MJ(c,d,t);
            float study=Arc(1.48f,3.62f,3.78f,6.36f);
            float show=Arc(4.12f,6.32f,6.33f,7.98f);
            float lift=Arc(10.48f,12.45f,12.53f,14.58f);
            float rock=Arc(6.52f,8.32f,8.42f,10.92f);
            float follow=Arc(8.54f,10.33f,10.34f,12.62f);
            if(ToolPose)
            {
                // 雙手長柄的左握點始終由 LeftGrip 依實際柄長求解。
                grip=new Vector3(.154f,-.18f,.365f);
                axis=new Vector3(-.58f,.61f,.36f);
                roll=22;
            }
            switch(inspectModel)
            {
                case "w_longsword": // 直劍：劍禮後讓光掠過劍脊
                    roll+=16*lift;
                    break;
                case "w_paladin": // 正對十字護手，往胸口沉一下再提起
                    grip+=new Vector3(0,-.055f,-.036f)*Arc(4.24f,5.16f,5.22f,6.36f);
                    roll-=38*show+17*lift;
                    axis.x-=.18f*lift;
                    break;
                case "w_katana": // 刃線向外翻，低位橫看弧度
                    grip+=new Vector3(.089f,-.05f,.027f)*show;
                    axis+=new Vector3(-.42f,-.24f,.14f)*show;
                    roll+=52*show-32*lift;
                    break;
                case "w_scimitar": // 先看獸首護手，沿彎刃畫弧
                    grip+=new Vector3(.11f,.061f,-.033f)*show;
                    axis+=new Vector3(-.08f,.42f,.065f)*show;
                    roll-=46*show;
                    axis.x+=.24f*lift;
                    break;
                case "w_saber": // 軍刀側敬禮，翻到另一面
                    grip+=new Vector3(.104f,.018f,-.041f)*Arc(4.21f,5.48f,5.55f,7.39f);
                    axis+=new Vector3(.42f,.12f,0)*show;
                    roll+=65*show+25*lift;
                    break;
                case "w_estoc": // 向前送出，沿細刃校直
                    grip+=new Vector3(-.045f,-.03f,.061f)*show;
                    axis+=new Vector3(.30f,-.19f,.88f)*show;
                    roll+=24*show;
                    axis.z+=.34f*lift;
                    break;
                case "w_cleaver": // 先墜腕再抬起厚刃
                    grip.y-=.074f*Arc(4.65f,5.81f,5.88f,7.05f);
                    axis.y-=.36f*show;
                    roll-=29*study+36*lift;
                    break;
                case "w_dagger": // 貼近看刃尖，短程翻腕
                    grip+=new Vector3(.04f,.051f,-.065f)*(study+show);
                    axis.x+=.55f*show;
                    roll+=46*study-31*show;
                    grip.z-=.055f*lift;
                    break;
                case "w_claymore": // 兩手托起大劍，沉肩壓到斜架再復位
                    grip+=new Vector3(.054f,-.048f,.013f)*rock;
                    axis+=new Vector3(-.34f,-.21f,.085f)*rock;
                    roll+=27*rock-19*follow;
                    break;
                case "w_vikingaxe": // 傾斧頭看刃口，再翻看斧背
                    axis+=new Vector3(-.24f,-.43f,-.06f)*study+new Vector3(.31f,.24f,0)*rock;
                    grip.y+=.056f*study-.058f*follow;
                    roll+=60*study-56*rock;
                    break;
                case "w_halberd": // 壓低戟尖、橫過鉤刃、正架
                    axis+=new Vector3(-.37f,-.53f,.08f)*show+new Vector3(.32f,.28f,0)*follow;
                    grip.x+=.062f*show;
                    roll-=52*rock;
                    break;
                case "w_doubleaxe": // 兩段翻面，逐側看兩片斧刃
                    axis.y-=.42f*(study+rock);
                    grip.x+=.044f*study-.076f*rock;
                    roll+=73*study-75*rock;
                    break;
                case "w_hammer": // 墜柄承重，雙手短提錘面
                    grip.y+=-.063f*study+.079f*rock-.038f*follow;
                    axis+=new Vector3(-.35f,-.49f,.18f)*rock;
                    roll-=48*show;
                    break;
                case "w_mace": // 滾看肋片，再試一次沉腕
                    grip+=new Vector3(-.085f,.061f,-.043f)*study;
                    axis.y-=.40f*study+.26f*follow;
                    roll+=43*study-60*show+38*rock;
                    break;
                case "w_flail": // 小幅擺柄後反向收力，不以空手碰錘頭
                    float sway=Arc(2,4,4,6)-Arc(4,6,6,8)+.48f*rock-.21f*follow;
                    grip.x+=.065f*sway;
                    axis.x+=.28f*sway;
                    axis.y-=.35f*show;
                    roll+=24*sway;
                    break;
                case "w_spear": // 放平矛桿，向前探尖再收回
                    grip+=new Vector3(-.062f,.038f,.043f)*rock;
                    axis+=new Vector3(.33f,-.56f,.78f)*rock;
                    roll-=24*study;
                    break;
            }
        }

        public bool PalmSword => !bluntHead && !twoHand && (weapon == Weapon.Sword || weapon == Weapon.Dagger);
        // 共用檢視時間，讓兩手、劍面和手指在低幀率下也跟著同一次撫劍。
        static float Stroke(float t) => IK.S(7.81f, 10.74f, t);
        static float Support(float t) => MJ(6.48f, 7.98f, t) * (1 - MJ(10.17f, 11.59f, t));
        float InspDur { get { return !armed ? 3.4f * Slow : bow ? 3.2f * Slow : PalmSword ? 14.6f : 12.8f; } }
        public float Focus { get; private set; } // 鏡頭靠近的程度
        // 一輪各一次。另用亂數來源，不改戰鬥、天氣和掉落的亂數序列。
        enum SwordStyle { None, Flourish, Turn, Oath }
        static readonly System.Random styleRandom = new System.Random();
        SwordStyle style, lastStyle;
        int unusedStyles;
        public bool Flourishing => style == SwordStyle.Flourish && Inspecting;
        SwordStyle NextStyle()
        {
            if (unusedStyles == 0) unusedStyles = 7;
            int options = unusedStyles;
            if (lastStyle != SwordStyle.None) options &= ~(1 << ((int)lastStyle - 1));
            int count = (options & 1) + ((options >> 1) & 1) + ((options >> 2) & 1);
            int choice = styleRandom.Next(count);
            while (choice-- > 0) options &= options - 1;
            int bit = options & -options;
            unusedStyles &= ~bit;
            lastStyle = bit == 1 ? SwordStyle.Flourish : bit == 2 ? SwordStyle.Turn : SwordStyle.Oath;
            return lastStyle;
        }
        public void StartInspect()
        {
            if (inspT >= 0 || inspK >= .05f) return;
            style = weapon == Weapon.Sword && PalmSword ? NextStyle() : SwordStyle.None;
            inspT = 0;
            inspCur = poseIdle;
        }

        // 各武器的握位與重心仍由 Signature 決定。三種變化在托刃期間完全退開。
        void SwordGesture(float t, ref Vector3 grip, ref Vector3 axis, ref float roll, ref Vector3 elbow)
        {
            float Arc(float a, float b, float c, float d) => MJ(a,b,t) - MJ(c,d,t);
            switch (style)
            {
                case SwordStyle.Flourish:
                    // 肘先向外送，手腕落後半拍，劍尖在身前繞一個小圈再回到架勢。
                    float lead = Arc(11.13f,12.14f,12.21f,13.75f);
                    float u = IK.S(11.38f,13.65f,t);
                    float angle = 2*Mathf.PI*u;
                    float outwards = .5f*(1-Mathf.Cos(angle));
                    float round = Mathf.Sin(angle);
                    elbow += new Vector3(.19f,.21f,.10f)*lead;
                    grip += new Vector3(.081f*lead+.028f*round, .039f*round-.041f*outwards, .026f*lead);
                    axis += new Vector3(.51f*round,-.28f*outwards,.58f*outwards);
                    roll += 30*round-10*outwards;
                    break;
                case SwordStyle.Turn:
                    // 肘向右打開，刃面翻向光源。退掌後走斜線收回，避免手腕急折。
                    float open = Arc(4.46f,5.69f,5.72f,7.23f);
                    float unveil = Arc(4.86f,5.99f,6.06f,7.31f);
                    float cross = Arc(11.09f,12.07f,12.14f,13.89f);
                    grip += new Vector3(.088f,-.048f,.022f)*open + new Vector3(.116f,.036f,.011f)*cross;
                    axis += new Vector3(.36f,.13f,.21f)*open + new Vector3(-.72f,-.16f,.19f)*cross;
                    roll -= 54*unveil+37*cross;
                    elbow.x += .27f*(open+cross);
                    break;
                case SwordStyle.Oath:
                    // 看過劍尖後將護手收向胸口，最後垂肘、正劍致意。
                    float bow = Arc(4.55f,5.55f,5.61f,7.04f);
                    float salute = Arc(11.22f,12.38f,12.99f,14.24f);
                    grip += new Vector3(0,-.056f,-.052f)*bow;
                    grip = Vector3.Lerp(grip,new Vector3(0,-.061f,.357f),salute);
                    axis = Vector3.Slerp(axis.normalized,new Vector3(0,1,.05f).normalized,salute);
                    roll = Mathf.Lerp(roll,-8,salute);
                    elbow += new Vector3(-.21f,-.25f,0)*(bow+salute);
                    break;
            }
        }
        // 收到胸前，停穩後翻腕，讓劍脊在轉面時留在同一條視線上。
        void Salute(Transform cam,Transform arm,Transform fore,Transform hand,Transform held,float blend)
        {
            // One grip trajectory for the entire inspection. Solve elbow and forearm together.
            float t=inspT;
            float lower = style == SwordStyle.Flourish ? 13.14f : style == SwordStyle.Oath ? 13.02f : 12.69f;
            float settle=PalmSword ? MJ(lower,14.57f,t) : MJ(11.62f,12.78f,t);
            float w=MJ(.04f,1.72f,t)*(1-settle)*inspK*blend;
            if(w<=0)return;
            float lift=MJ(2.52f,4.62f,t);
            float turn=MJ(4.8f,7.9f,t)*(1-(PalmSword ? MJ(10.51f,12.29f,t) : MJ(10.78f,12.14f,t)));
            float along=MJ(8.33f,10.55f,t)*turn;
            float twist=-16f+36f*MJ(2.42f,4.53f,t)-21f*MJ(4.65f,6.68f,t);
            float cradle=0, finish=0;
            if(PalmSword)
            {
                along=Stroke(t)*turn;
                cradle=MJ(7.78f,9.32f,t)-MJ(9.55f,10.83f,t);
                finish=MJ(10.42f,12.19f,t);
                twist+=-43f*turn-6f*cradle+4f*MJ(9.76f,10.63f,t)*turn
                    +13f*(MJ(11.09f,12.42f,t)-MJ(12.44f,13.95f,t));
            }
            float breath=.0016f*Mathf.Sin(idleT*1.4f);
            var upright=new Vector3(0,(twoHand?-.089f:-.101f)+.019f*lift+breath,.380f+.015f*lift);
            var side=twoHand?new Vector3(.080f,-.173f,.381f):new Vector3(.156f+.030f*along,-.136f+.016f*along,.415f);
            // 感受重量時稍沉腕，左手離開後循弧線帶回胸口，停穩再放下。
            if(PalmSword)
            {
                side+=new Vector3(0,-.014f*cradle,.013f*cradle);
                upright+=new Vector3(0,-.034f,-.024f)*finish;
                upright.y+=.018f*Mathf.Sin(Mathf.PI*finish);
                upright.x+=.032f*MJ(12.02f,13.43f,t);
            }
            var localGrip=Vector3.Lerp(upright,side,turn);
            var localAxis=Vector3.Slerp(new Vector3(0,1,.072f+.065f*lift).normalized,
                (twoHand?new Vector3(-.61f,.76f,.21f):new Vector3(-.97f,.16f+.065f*along,.045f)).normalized,turn);
            if(PalmSword)localAxis.x+=.16f*(MJ(11.67f,12.55f,t)-MJ(12.56f,13.89f,t));
            Signature(t,ref localGrip,ref localAxis,ref twist);
            var elbow = new Vector3(.74f,-.57f,-.21f);
            if (style != SwordStyle.None) SwordGesture(t,ref localGrip,ref localAxis,ref twist,ref elbow);
            var point=cam.TransformPoint(localGrip*scale);
            var axis=cam.TransformDirection(localAxis.normalized);
            var edge=Quaternion.AngleAxis(twist+(twoHand && !ToolPose?78f:0),axis)*Vector3.Cross(axis,cam.forward).normalized;
            var target=Quaternion.LookRotation(axis,edge)*Quaternion.FromToRotation(BladeAxis,Vector3.forward);
            var bladeQ=Quaternion.Slerp(held.rotation,target,w);
            var grip=Vector3.Lerp(held.position,point,Mathf.Sqrt(w));
            var idlePole=fore.position-(arm.position+hand.position)*.5f;
            var pole=Vector3.Slerp(idlePole.normalized,cam.TransformDirection(elbow),w);
            var natural=Quaternion.LookRotation(axis,-cam.TransformDirection(new Vector3(-.49f,.05f,.87f)));
            var wrist=Quaternion.Slerp(hand.rotation,natural,Mathf.Sqrt(w));
            arm.position=Vector3.Lerp(arm.position,cam.TransformPoint(Shoulder*scale),w);
            // 手腕隨重量改變屈角，拇指跟隨翻刃。Two 仍以掌內握點反算手腕位置。
            float flex = 8;
            if (PalmSword)
            {
                float give = MJ(4.66f,6.12f,t)-MJ(6.31f,7.94f,t);
                float recover = MJ(10.26f,11.87f,t)-MJ(12.06f,13.62f,t);
                flex = 6.5f + 5.1f*give + 2.4f*cradle + 6.2f*recover;
                var shaft = wrist*Vector3.forward;
                wrist = Quaternion.AngleAxis(Mathf.Clamp(twist*.18f,-10,10)*w,shaft)*wrist;
            }
            Two(arm,fore,hand,grip,pole,wrist,w,flex);
            held.rotation=bladeQ;
        }
        // Apply after contact and IK so lifting the view does not carry the sword with it.
        public float ReadBlade(Transform camera,float fov)
        {
            if(ToolPose || inspT<2.35f || inspT>5.43f || !armed || bow || inspK<=0 ||
               !(weapon==Weapon.Sword || weapon==Weapon.Dagger || (twoHand && leftOff<0)) ||
               !r.t.TryGetValue("heldR",out var held))return 0;
            var tip=camera.InverseTransformPoint(held.position+held.TransformDirection(BladeAxis)*(BladeLen*held.lossyScale.y));
            float tilt=Mathf.Clamp(Mathf.Atan2(tip.y,Mathf.Max(.1f,tip.z))*Mathf.Rad2Deg-fov*.275f,0,54);
            return tilt*MJ(2.35f,3.68f,inspT)*(1-MJ(4.13f,5.43f,inspT))*inspK;
        }
        float InspectRate(float t)
        {
            if(!armed || bow)return 1;
            float read=IK.S(1.05f,1.55f,t)*(1-IK.S(4.35f,5.52f,t));
            float stroke=IK.S(5.32f,7.25f,t)*(1-IK.S(10.35f,11.2f,t));
            if(PalmSword)
            {
                float ease=IK.S(6.42f,7.92f,t)*(1-IK.S(10.56f,11.63f,t));
                float exit=IK.S(10.51f,11.3f,t);
                float finishRate = style == SwordStyle.Oath ? 1.13f : style == SwordStyle.Flourish ? 1.68f : 1.42f;
                return Mathf.Lerp(1.75f-.91f*read-.65f*stroke,finishRate,exit)-.24f*ease
                    -.34f*IK.S(10.44f,11.12f,t)*(1-IK.S(11.35f,12.25f,t));
            }
            return (twoHand?1.59f:1.75f)-read*(twoHand?.70f:.91f)-stroke*(twoHand?.15f:.65f);
        }
        void InspectTick(float dt, bool riding)
        {
            bool stop = drawing || atk >= 0 || block > 0.02f || aim > 0.01f || roll >= 0 || riding || dead > 0 || speed > 5.2f || !fp;
            if (inspT >= 0 && !stop) { inspT += dt*InspectRate(inspT); inspK = Mathf.MoveTowards(inspK, 1, dt * 4); if (inspT >= InspDur) { inspT = -1; inspK = 0; } else inspK=Mathf.Min(inspK,1-IK.S(InspDur-.53f,InspDur,inspT)); }
            else { inspK = Mathf.MoveTowards(inspK, 0, dt * 4); if (inspK <= 0 || atk >= 0) { inspT = -1; inspK = 0; } }
            bool on = inspT >= 0; float end = InspDur; Focus = Mathf.Lerp(Focus, on ? IK.S(0, end * .14f, inspT) * (1 - IK.S(end * .88f, end, inspT)) : 0, 1 - Mathf.Exp(-3 * dt));
            // 檢視時先把盾牌背到背後，空出左手
            if (shield) { bool want = !(on && armed && inspT > .3f && inspT < end - .5f); if (want != shOn) { shOn = want; r.Active("shieldH", want && armed); r.Active("shieldB", !want || !armed); } }
        }
        // 舉劍→ 看劍脊→ 目光移到劍尖→ 翻面→ 橫劍→ 行禮
        static readonly float[] InspAt = { 1.5f, 2.7f, 4.6f, 6.1f, 7.1f, 8.4f, 10.3f, 11.3f, 11.9f };
        static readonly Joint[] InspKey = {
            J(.33f, .30f, .89f, -.85f, .02f, .52f, .24f, .90f, .36f, 90), J(.36f, .40f, .84f, -.86f, .06f, .50f, .30f, .84f, .44f, 90), J(.24f, .22f, .94f, -.84f, .06f, .53f, .44f, .62f, .64f, 90),
            J(-.30f, -.18f, .93f, .55f, .25f, .80f, -.50f, .86f, .07f, 90), J(-.24f, -.10f, .96f, .50f, .28f, .82f, -.62f, .74f, .16f, 90),
            J(.24f, -.26f, .93f, .10f, .50f, .86f, -.97f, .06f, .08f, 90), J(.16f, -.20f, .96f, .10f, .48f, .87f, -.95f, .20f, .02f, 90),
            J(.10f, .02f, .99f, -.52f, .44f, .73f, .06f, .97f, -.16f, 90), J(.10f, .08f, .99f, -.50f, .46f, .73f, .05f, .96f, -.20f, 90) };
        Joint InspTarget(float t)
        {
            if (t < 0) return poseIdle; if (twoHand) { t *= 3.45f/12.8f; var q0 = J(.36f, -.10f, .90f, -.62f, .20f, .76f, .25f, .90f, 0, 84); var q1 = J(.10f, -.20f, .95f, .30f, .30f, .90f, -.45f, .88f, -.10f, 84); return t < .8f ? Mix(poseIdle, q0, IK.S(0, .8f, t), IK.S(0, .8f, t)) : t < 2.4f ? Mix(q0, q1, IK.S(1.2f, 1.9f, t), IK.S(1.2f, 1.9f, t)) : Mix(q1, poseIdle, IK.S(2.4f, 3.3f, t), IK.S(2.4f, 3.3f, t)); }
            int n = InspAt.Length; if (t <= InspAt[0]) return Mix(poseIdle, InspKey[0], IK.S(0, InspAt[0], t), IK.S(.10f, InspAt[0], t)); if (t >= InspAt[n - 1]) return Mix(InspKey[n - 1], poseIdle, IK.S(InspAt[n - 1], 12.7f, t), IK.S(InspAt[n - 1], 12.7f, t));
            int i = 0; while (t > InspAt[i + 1]) i++; float u = IK.S(InspAt[i], InspAt[i + 1], t); return Mix(InspKey[i], InspKey[i + 1], u, u);
        }
        /// 劍有重量：上臂先動，前臂跟上，手腕最後才到；加上呼吸的微微起伏
        Joint Inspect(float t)
        {
            float dt = Time.deltaTime; var g = InspTarget(t);
            float Beat(float at,float width){float v=(t-at)/width;return Mathf.Exp(-v*v);}
            float load=-.105f*Beat(.33f,.23f)+.057f*Beat(twoHand?2.88f:1.45f,.31f)-.031f*Beat(twoHand?3.26f:1.85f,.25f);
            g.U=(g.U+Vector3.up*load).normalized;
            g.T=(g.T+Vector3.right*(.038f*Beat(6.03f,.25f)-.018f*Beat(6.36f,.26f))).normalized;
            float br = Mathf.Sin(idleT * 1.35f), tr = Mathf.Sin(idleT * 5.3f) * .0022f; g.U = (g.U + new Vector3(0, .012f * br + tr, 0)).normalized; g.T = (g.T + new Vector3(.010f * Mathf.Sin(idleT * .8f), 0, .010f * br)).normalized;
            inspCur = new Joint { U = Arc3(inspCur.U, g.U, 1 - Mathf.Exp(-12.0f * dt)), R = Arc3(inspCur.R, g.R, 1 - Mathf.Exp(-9.5f * dt)), T = Arc3(inspCur.T, g.T, 1 - Mathf.Exp(-8.3f * dt)), ph = Mathf.Lerp(inspCur.ph, g.ph, 1 - Mathf.Exp(-9.5f * dt)) }; return inspCur;
        }
        public float reachLen = 1; public float leftOff = .42f; float BladeLen { get { return reachLen; } }
        float TouchDistance(float t)
        {
            // 實際刀身長度決定護手與劍尖的安全留白，短匕首也不會兩掌相撞。
            float start = Mathf.Clamp(.16f / Mathf.Max(.15f, BladeLen), .16f, .53f);
            float end = Mathf.Min(.74f, .61f / Mathf.Max(.15f, BladeLen));
            return Mathf.Lerp(start, end, IK.S(8.3f, 10.4f, t));
        }
        /// 左手掌心向上托住劍身，從護手緩緩撫向劍尖
        void InspectLeft(Transform cam, Transform B, Transform C, Transform D, Vector3 bl, Transform held, float k, Vector3 bob)
        {
            Vector3 V(float x, float y, float z) { return cam.TransformDirection(new Vector3(x, y, z)); } float t = inspT < 0 ? 0 : inspT, q = MJ(6.83f, 8.35f, t) * (1 - MJ(10.29f, 11.59f, t)) * inspK, s = TouchDistance(t) * BladeLen;
            var rest=cam.TransformPoint(new Vector3(-.27f,-.50f,.30f)+bob);
            if((PalmSword || ToolPose) && held)
            {
                // 接觸姿勢在劍身避障後一次求解。先讓手肘放鬆，掌心在畫面下緣翻開。
                float ready=ToolPose ? 0 : MJ(5.62f,7.39f,t)*(1-MJ(11.25f,12.78f,t))*inspK;
                var idle=shield ? new Vector3(-.40f,-.80f,.12f) : new Vector3(-.25f,-.32f,.38f);
                float stow=MJ(0,1.25f,t)*(1-MJ(InspDur-2.42f,InspDur-.52f,t))*inspK;
                var relaxed=Vector3.Lerp(idle,new Vector3(-.27f,-.50f,.30f),stow);
                relaxed.x-=.13f*(MJ(10.01f,11.42f,t)-MJ(11.48f,12.89f,t));
                var low=cam.TransformPoint(Vector3.Lerp(relaxed,
                    new Vector3(-.288f-.129f*MJ(10.02f,11.22f,t),-.352f,.398f),ready)*scale+bob);
                var thumbDir=V(.36f-.93f*ready,.9f-.55f*ready,.05f);
                Two(B,C,D,low,V(-.55f,-1,-.12f),Quaternion.LookRotation(thumbDir,-V(.2f,.22f,.95f)),k,8);
                return;
            }
            var on=held ? held.position+bl*s*held.lossyScale.y-cam.up*.035f*held.lossyScale.y-cam.forward*.025f:rest;
            Vector3 thumb=V(-.88f,.30f,-.22f),fingers=V(.30f,.34f,.89f);
            var g=Vector3.Lerp(rest,on,q)-cam.up*(Mathf.Sin(q*Mathf.PI)*.037f);
            var th=Vector3.Slerp(V(.36f,.9f,.05f),thumb,q);
            var fg=Vector3.Slerp(-V(-.30f,.02f,-.95f),fingers,q);
            Two(B, C, D, g, V(-0.7f, -1, -0.2f), Quaternion.LookRotation(th, -fg), k, Mathf.Lerp(5, 12, q));
        }
        /// 流光：一道柔和的光帶貼著刀面，從護手一路滑到刀尖
        MaterialPropertyBlock gb; MeshRenderer glintR; static readonly int GlO = Shader.PropertyToID("_GlO"), GlD = Shader.PropertyToID("_GlD"), GlS = Shader.PropertyToID("_GlS");
        void Glint(Transform cam, Transform held, bool on)
        {
            if(bluntHead)on=false;
            if (glintR == null || glintR.transform != held) glintR = held ? held.GetComponent<MeshRenderer>() : null; if (!glintR) return; float t = inspT; float P(float a, float b) { return Mathf.Clamp01((t - a) / (b - a)); } float u = -1, i = 0;
            if (on) { if(PalmSword && t>11.84f && t<13.31f){u=P(11.84f,13.31f);i=.65f;} else if (t > 2.3f && t < 4.2f) { u = P(2.3f, 4.2f); i = 1; } else if (t > 8.3f && t < 10.7f) { u = P(8.3f, 10.7f); i = .80f; } }
            if (u < 0) { if (gb != null) { gb = null; glintR.SetPropertyBlock(null); } return; } if (gb == null) gb = new MaterialPropertyBlock();
            u = u * u * (3 - 2 * u); var d = held.TransformDirection(new Vector3(0, -0.07f, 1)).normalized; float L = BladeLen * held.lossyScale.y, s0 = .06f; i *= IK.S(0, .10f, u) * (1 - IK.S(.93f, 1, u)); gb.SetVector(GlO, held.position); gb.SetVector(GlD, new Vector4(d.x, d.y, d.z, 1 / L)); float spark = Mathf.Lerp(s0, 1.10f, u);
            if (PalmSword && t > 8.3f && t < 10.7f)
            {
                var contact = r.t["handL"].TransformPoint(GripLocal(true));
                spark = Mathf.Clamp(Vector3.Dot(contact - held.position, d) / L, .09f, .87f) + .055f;
            }
            gb.SetVector(GlS, new Vector4(spark, .055f, .26f, i)); glintR.SetPropertyBlock(gb);
        }
        /// 刀光：記錄刀根與刀尖真正走過的位置，連成平滑的弧面
        class Swoosh
        {
            const int N = 40; readonly Vector3[] a = new Vector3[N], b = new Vector3[N]; readonly float[] ts = new float[N]; int n; Mesh m; GameObject go; readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> ix = new List<int>();
            static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t) { return .5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * (t * t) + (3 * p1 - p0 - 3 * p2 + p3) * (t * t * t)); }
            public void Tick(bool on, Vector3 root, Vector3 tip, Vector3 eye)
            {
                float now = Time.time, life = .15f; if (on && (n == 0 || (tip - b[n - 1]).sqrMagnitude > 1e-5f)) { if (n > 0 && ((tip - b[n - 1]).magnitude > 1.9f || now - ts[n - 1] > .12f)) n = 0; if (n == N) { System.Array.Copy(a, 1, a, 0, N - 1); System.Array.Copy(b, 1, b, 0, N - 1); System.Array.Copy(ts, 1, ts, 0, N - 1); n--; } a[n] = root; b[n] = tip; ts[n++] = now; }
                int k = 0; while (k < n && now - ts[k] > life) k++; if (k > 0) { System.Array.Copy(a, k, a, 0, n - k); System.Array.Copy(b, k, b, 0, n - k); System.Array.Copy(ts, k, ts, 0, n - k); n -= k; }
                if (n < 3) { if (go && go.activeSelf) go.SetActive(false); return; }
                if (!go) { m = new Mesh { name = "刀光" }; m.MarkDynamic(); go = new GameObject("刀光"); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = G.matParticle; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.layer = G.LayerActor; } if (!go.activeSelf) go.SetActive(true);
                v.Clear(); c.Clear(); ix.Clear(); const int S = 5; int seg = (n - 1) * S; for (int i = 0; i <= seg; i++) { int q = Mathf.Min(n - 2, i / S); float t = (i - q * S) / (float)S; int p0 = Mathf.Max(0, q - 1), p3 = Mathf.Min(n - 1, q + 2); var A = CR(a[p0], a[q], a[q + 1], a[p3], t); var B = CR(b[p0], b[q], b[q + 1], b[p3], t); float age = Mathf.Lerp(ts[q], ts[q + 1], t), u = 1 - Mathf.Clamp01((now - age) / life), hd = i / (float)seg; float al = u * u * hd; v.Add(Vector3.Lerp(A, B, .30f)); v.Add(Vector3.Lerp(A, B, .80f)); v.Add(B); c.Add(new Color(.70f, .78f, .90f, 0)); c.Add(new Color(.82f, .88f, .96f, .16f * al)); c.Add(new Color(1, 1, 1, .62f * al)); if (i > 0) { int o = (i - 1) * 3; for (int j = 0; j < 2; j++) { ix.Add(o + j); ix.Add(o + j + 1); ix.Add(o + j + 4); ix.Add(o + j); ix.Add(o + j + 4); ix.Add(o + j + 3); } } }
                m.Clear(); m.SetVertices(v); m.SetColors(c); m.SetTriangles(ix, 0); m.RecalculateBounds();
            }
            public void Kill() { if (go) Object.Destroy(go); if (m) Object.Destroy(m); }
        }
        Swoosh swoosh; public bool wantTrail;
        /// 骨架擺好後呼叫（第三人稱在 Tick 尾端，第一人稱在鏡頭定位後）
        void TrailTick(Transform held, Vector3 eye) { if (!wantTrail) return; if (swoosh == null) swoosh = new Swoosh(); bool on = held && atk > .24f && atk < .60f && armed && !bow; var d = held ? held.TransformDirection(new Vector3(0, -0.07f, 1)).normalized : Vector3.up; swoosh.Tick(on, held ? held.position + d * .10f : Vector3.zero, held ? held.position + d * (BladeLen * scale) : Vector3.zero, eye); }
        /// 空手：翻看自己的手套
        void InspectHands(Transform cam, Transform A, Transform F, Transform H, Transform B, Transform C, Transform D, float k, Vector3 bob)
        {
            Vector3 V(float x, float y, float z) { return cam.TransformDirection(new Vector3(x, y, z)); } float t = inspT < 0 ? 0 : inspT / Slow, q = IK.S(0, .7f, t) * (1 - IK.S(2.7f, 3.4f, t)) * inspK, flip = IK.S(1.35f, 2.0f, t);
            for (int i = 0; i < 2; i++) { float s = i == 0 ? 1 : -1; var g = Vector3.Lerp(new Vector3(.25f * s, -.46f, .32f), new Vector3(.115f * s, -.19f, .43f), q); var up = Vector3.Slerp(new Vector3(-.95f * s, .25f, .1f), new Vector3(.93f * s, .30f, -.18f), flip); var rot = Quaternion.LookRotation(V(up.x, up.y, up.z), -V(-.10f * s, .62f, .78f)); var pole = V(.6f * s, -1, -.2f); if (i == 0) Two(A, F, H, cam.TransformPoint(g + bob), pole, rot, k, 12); else Two(B, C, D, cam.TransformPoint(g + bob), pole, rot, k, 12); }
        }
        // 一個手臂姿勢：上臂、前臂方向、拇指側方向、劍與前臂的夾角（鏡頭座標）
        struct Joint { public Vector3 U, R, T; public float ph; } struct SlashDef { public Joint w, c, f; public Vector3 dir; public float over; }
        Joint poseNow, poseIdle, cutFrom; float cutT = 9; Vector2 reach = new Vector2(.274f, .273f); static readonly Vector3 Shoulder = new Vector3(0.19f, -0.27f, -0.10f);
        static Joint J(float a, float b, float c, float d, float e, float f, float g, float h, float i, float p) { return new Joint { U = new Vector3(a, b, c).normalized, R = new Vector3(d, e, f).normalized, T = new Vector3(g, h, i).normalized, ph = p }; }
        // 由程式最佳化：刀刃始終朝前進方向，路徑在畫面上是筆直穿過準心的一條線
        static readonly SlashDef[] Slashes = {
            new SlashDef { w = J(0.396f, -0.001f, 0.918f, 0.015f, 0.627f, 0.779f, 0.777f, 0.432f, -0.457f, 61), c = J(0.033f, 0.336f, 0.941f, -0.379f, 0.187f, 0.906f, 0.799f, 0.573f, 0.183f, 60), f = J(-0.308f, 0.332f, 0.892f, -0.614f, -0.205f, 0.762f, 0.352f, 0.830f, 0.432f, 8), dir = new Vector3(-0.8f, -0.6f, 0), over = .07f },
            new SlashDef { w = J(-0.147f, -0.163f, 0.976f, -0.770f, 0.267f, 0.579f, -0.384f, 0.477f, -0.790f, 70), c = J(-0.236f, 0.107f, 0.966f, 0.137f, 0.235f, 0.962f, -0.993f, 0.077f, 0.093f, 62), f = J(0.032f, 0.141f, 0.989f, 0.617f, 0.045f, 0.785f, -0.723f, 0.390f, 0.570f, 10), dir = new Vector3(0.985f, -0.17f, 0), over = .07f },
            new SlashDef { w = J(0.330f, 0.260f, 0.908f, -0.177f, 0.837f, 0.518f, -0.027f, 0.472f, -0.881f, 56), c = J(-0.021f, 0.372f, 0.928f, -0.162f, -0.021f, 0.987f, 0.062f, 0.998f, 0.021f, 58), f = J(-0.136f, 0.348f, 0.928f, -0.184f, -0.363f, 0.913f, 0.050f, 0.938f, 0.342f, 8), dir = new Vector3(-0.1f, -0.995f, 0), over = .07f } };
        public static Vector2 CutDir(int kind) { return Slashes[Mathf.Clamp(kind, 0, 2)].dir; }
        static Vector3 Perp(Vector3 t, Vector3 r) { return (t - r * Vector3.Dot(t, r)).normalized; }
        static Vector3 Arc3(Vector3 a, Vector3 b, float u) { return Vector3.SlerpUnclamped(a, b, u).normalized; }
        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, float u) { return Arc3(Arc3(a, b, u), Arc3(b, c, u), u); }
        static float Whip(float x) { x = Mathf.Clamp01(x); float p = Mathf.Pow(x, 2.3f); return p / (p + Mathf.Pow(1 - x, 1.45f) + 1e-6f); }
        static Joint Mix(Joint a, Joint b, float u, float v) { return new Joint { U = Arc3(a.U, b.U, u), R = Arc3(a.R, b.R, v), T = Arc3(a.T, b.T, v), ph = Mathf.Lerp(a.ph, b.ph, v) }; }
        Joint Slash(SlashDef k, float t)
        {
            float o = k.over * IK.S(.44f, .475f, t) * (1 - IK.S(.475f, .58f, t)), su = Whip((t - .27f) / .175f), sr = Whip((t - .285f) / .18f); var p = new Joint { U = Bez(k.w.U, k.c.U, k.f.U, su + o), R = Bez(k.w.R, k.c.R, k.f.R, sr + o), T = Bez(k.w.T, k.c.T, k.f.T, sr + o * .5f), ph = Mathf.Lerp(k.w.ph, k.f.ph, IK.S(.33f, .455f, t)) };
            if (t < .27f) p = Mix(cutFrom, k.w, 1 - Mathf.Pow(1 - IK.S(0, .25f, t), 1.3f), IK.S(0, .27f, t)); if (t > .62f) p = Mix(p, poseIdle, IK.S(.64f, 1, t), IK.S(.62f, 1, t)); return p;
        }
        /// 由關節姿勢算出握點、劍身、劍刃、手掌方向；手腕最多只彎 18 度
        void Bones(Joint p, out Vector3 g, out Vector3 b, out Vector3 e, out Vector3 hg, out Vector3 ht)
        {
            var T = Perp(p.T, p.R); float a = p.ph * Mathf.Deg2Rad, d = Mathf.Clamp((90 - p.ph) * .36f, 0, 18) * Mathf.Deg2Rad; b = p.R * Mathf.Cos(a) + T * Mathf.Sin(a); e = p.R * Mathf.Sin(a) - T * Mathf.Cos(a); hg = p.R * Mathf.Cos(d) - T * Mathf.Sin(d); ht = T * Mathf.Cos(d) + p.R * Mathf.Sin(d); g = Shoulder + p.U * reach.x + p.R * reach.y + hg * .085f;
        }
        // 刀光：直接由揮砍弧線往回取樣，不會出現折角
        Mesh trail; GameObject trailGo; const int TN = 14; readonly Vector3[] tv = new Vector3[TN * 2]; readonly Color[] tc = new Color[TN * 2];
        void Trail(Transform cam, SlashDef k, float t, bool on)
        {
            on &= t > .30f && t < .60f; if (trailGo && trailGo.activeSelf != on) trailGo.SetActive(on); if (!on) return;
            if (!trailGo) { trail = new Mesh { name = "刀光" }; trail.MarkDynamic(); var ix = new int[(TN - 1) * 6]; for (int i = 0; i < TN - 1; i++) { int o = i * 2, j = i * 6; ix[j] = o; ix[j + 1] = o + 1; ix[j + 2] = o + 3; ix[j + 3] = o; ix[j + 4] = o + 3; ix[j + 5] = o + 2; } trail.vertices = tv; trail.colors = tc; trail.triangles = ix; trail.bounds = new Bounds(Vector3.zero, Vector3.one * 8); trailGo = new GameObject("刀光"); trailGo.AddComponent<MeshFilter>().sharedMesh = trail; var mr = trailGo.AddComponent<MeshRenderer>(); mr.sharedMaterial = G.matParticle; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trailGo.layer = G.LayerActor; trailGo.transform.localScale = Vector3.one * 0.35f; }
            trailGo.transform.SetPositionAndRotation(cam.position, cam.rotation); float fade = IK.S(.30f, .36f, t) * (1 - IK.S(.46f, .60f, t)); for (int i = 0; i < TN; i++) { float u = i / (float)(TN - 1), tt = Mathf.Max(.29f, t - u * .10f); Bones(Slash(k, tt), out var g, out var b, out _, out _, out _); float a = (1 - u) * (1 - u) * fade; tv[i * 2] = g + b * .55f; tv[i * 2 + 1] = g + b * 1.04f; tc[i * 2] = new Color(.80f, .88f, 1, .10f * a); tc[i * 2 + 1] = new Color(1, 1, 1, .85f * a); }
            trail.vertices = tv; trail.colors = tc;
        }
        public void Dispose() { if(contactMesh)Object.Destroy(contactMesh); if (bowMesh != null && bowMesh.mesh) Object.Destroy(bowMesh.mesh); if (swoosh != null) swoosh.Kill(); if (trailGo) Object.Destroy(trailGo); if (trail) Object.Destroy(trail); }
        void Two(Transform A, Transform F, Transform H, Vector3 grip, Vector3 pole, Quaternion rot, float k, float flex = 5)
        {
            Quaternion a0 = A.rotation, f0 = F.rotation, h0 = H.rotation;
            var off = GripLocal(H == r.t["handL"]) * H.lossyScale.y; var th = rot * Vector3.forward; var fg = rot * Vector3.down; var hr = rot;
            // 手掌順著前臂的方向，只允許很小的彎曲；拇指方向決定前臂的旋轉
            for (int it = 0; it < 4; it++) { Solve(A, F, H, grip - hr * off, pole); var d = (H.position - F.position).normalized; var g = Vector3.RotateTowards(d, fg, flex * Mathf.Deg2Rad, 0); var t1 = (th - g * Vector3.Dot(th, g)).normalized; hr = Quaternion.LookRotation(t1, -g); }
            { var d = (H.position - F.position).normalized; var z0 = F.forward; z0 = (z0 - d * Vector3.Dot(z0, d)).normalized; var z1 = hr * Vector3.forward; z1 = (z1 - d * Vector3.Dot(z1, d)).normalized; F.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(z0, z1, d) * 0.85f, d) * F.rotation; }
            Quaternion a1 = A.rotation, f1 = F.rotation; A.rotation = Quaternion.Slerp(a0, a1, k); F.rotation = Quaternion.Slerp(f0, f1, k); H.rotation = Quaternion.Slerp(h0, hr, k);
        }

        /// 依情況張開或握緊手指
        public HandRig handR, handL; float loose;
        void Fingers(float dt, int st)
        {
            if (handR == null) return; bool ride = st == 3, act = atk >= 0 && atk < 0.75f; bool gr = ride || armed && !bow && !(drawing && drawU < .25f), gl = ride || armed && (bow && (!drawing || drawU > .24f) || shield && shOn || twoHand && (!drawing || drawU > .69f)); float run = IK.S(3.5f, 7f, speed), want = st == 1 ? -0.28f : st == 2 ? -0.25f : st == 5 ? 0.12f : st == 4 ? 0.35f : Mathf.Lerp(0.10f + 0.08f * IK.S(0.2f, 1.5f, speed), 0.66f, run); loose = Mathf.Lerp(loose, want, 1 - Mathf.Exp(-6 * dt));
            if (drawing && drawU < .30f) loose = Mathf.Lerp(loose, -.30f, 1 - Mathf.Exp(-14 * dt)); if (inspK > 0.01f) loose = Mathf.Lerp(loose, armed ? .10f : .06f + .5f * Mathf.Clamp01(1 - Mathf.Abs(inspT / Slow - 2.35f) * 4), inspK); float hook = bow && aim > 0.01f ? Mathf.Clamp01(raised * (1 - recoil)) : 0; bool fist = weapon == Weapon.None && atk >= 0; bool rein = ride && !armed; 
            float bladeTime = armed && PalmSword && !ride && !drawing && !act && inspK>.001f ? inspT : -1;
            handR.Tick(dt, fist ? 1 : loose, act ? 1 : block*.6f, gr, hook, rein,
                strokeTime: bladeTime, pressure: inspK);
            handL.Tick(dt, fist ? 1 : loose, act ? 1 : block, gl, 0, rein || ride,
                bladeTime>=0 ? inspK*Support(bladeTime) : 0, bladeTime);
        }

        // ───── 第一人稱揮砍：直接用動作捕捉的雙臂，換到眼睛的座標 ─────
        readonly Pose fa = new Pose(), fb = new Pose(); readonly Vector3[] fkP = new Vector3[Motion.N]; readonly Quaternion[] fkR = new Quaternion[Motion.N]; Vector3 fpKick; string fbClip;
        void FK(Pose q) { for (int i = 0; i < Motion.N; i++) { int pa = Motion.Parent[i]; var o = r.rest[Motion.Bones[i]]; if (pa < 0) { fkP[i] = q.hips; fkR[i] = q.q[i]; } else { if (i == Motion.ArmL) o += q.aL; if (i == Motion.ArmR) o += q.aR; fkP[i] = fkP[pa] + fkR[pa] * o; fkR[i] = fkR[pa] * q.q[i]; } } }
        public float chainBlend = .155f;
        readonly Pose fpFrom = new Pose();
        float fpBlendLeft, fpWeight, fpFromWeight;
        void FpMocap(Transform cam, Transform A, Transform F, Transform H, Transform B, Transform C, Transform D, float k, float dt, out Vector3 bl, out Vector3 ed)
        {
            var m = Motion.Get(atkClip);
            m.Strike(atk, fa);
            fpBlendLeft = Mathf.Max(0, fpBlendLeft-dt);
            float carry = MJ(0, chainBlend, fpBlendLeft);
            fa.Blend(fpFrom, carry);
            if (fbClip != atkClip || atk < .02f) { m.Strike(0, fb); fbClip = atkClip; }
            FK(fb);
            var c0 = fkR[Motion.Torso];
            FK(fa);
            // 眼睛：跟著胸口移動，但不跟著轉頭亂晃。出手瞬間手臂往畫面中央靠，才看得清楚刀路
            var eye = fkP[Motion.Torso] + new Vector3(0, .40f, .045f); float cu = Mathf.Clamp(m.EndU + .06f, .62f, .92f); float vis = IK.S(.04f, .30f, atk) * (1 - IK.S(cu, Mathf.Min(1, cu + .30f), atk)); var off = new Vector3(-.02f, .115f, .10f) * vis;
            var dq = fkR[Motion.Torso] * Quaternion.Inverse(c0); var fw = dq * Vector3.forward; float yw = Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg, pt = -Mathf.Asin(Mathf.Clamp(fw.y, -1, 1)) * Mathf.Rad2Deg; fpKick = new Vector3(Mathf.Clamp(pt * .16f, -4, 6), Mathf.Clamp(yw * .11f, -6, 6), Mathf.Clamp(-yw * .05f, -3, 3)) * vis;
            float weight = Mathf.Min(IK.S(0, .10f, atk), 1 - IK.S(Mathf.Max(.80f, Mathf.Min(cu, .90f)), 1, atk));
            fpWeight = Mathf.Lerp(weight, fpFromWeight, carry);
            float e = fpWeight*k;
            bool lf = !shield || !shOn || twoHand;
            void Arm(int a0, Transform a, Transform f, Transform h, float w) { var q1 = a.rotation; var q2 = f.rotation; var q3 = h.rotation; a.position = Vector3.Lerp(a.position, cam.TransformPoint((fkP[a0] - eye + off) * scale), w); a.rotation = Quaternion.Slerp(q1, cam.rotation * fkR[a0], w); f.rotation = Quaternion.Slerp(q2, cam.rotation * fkR[a0 + 1], w); h.rotation = Quaternion.Slerp(q3, cam.rotation * fkR[a0 + 2], w); }
            Arm(Motion.ArmR, A, F, H, e); if (lf) Arm(Motion.ArmL, B, C, D, e * (twoHand ? 1 : .92f)); bl = H.forward; ed = H.up;
        }
        // ───── 檢視武器：整把橫在眼前，不會因為指向遠方而看起來變短 ─────
        struct InspP { public float t; public Vector3 g, b; public float roll; public InspP(float t, float gx, float gy, float gz, float bx, float by, float bz, float ro) { this.t = t; g = new Vector3(gx, gy, gz); b = new Vector3(bx, by, bz).normalized; roll = ro; } }
        static readonly InspP[] Ins = { new InspP(1.35f, .28f, -.205f, .41f, -.84f, .40f, .36f, 0), new InspP(3.15f, .265f, -.195f, .42f, -.88f, .33f, .35f, 10), new InspP(4.45f, .275f, -.21f, .41f, -.83f, .42f, .36f, 180), new InspP(5.70f, .265f, -.20f, .42f, -.87f, .35f, .34f, 190), new InspP(6.85f, .30f, -.185f, .42f, -.94f, .15f, .31f, 292), new InspP(8.55f, .29f, -.175f, .42f, -.94f, .18f, .29f, 298), new InspP(9.45f, .23f, -.27f, .41f, -.42f, .86f, .30f, 360) };
        Vector3 igV, ibV; Vector3 igP, ibP; float iroP; bool insInit; public const float InsEnd = 10.6f;
        void InspectArm(Transform cam, Transform A, Transform F, Transform H, float k, ref Vector3 bl, ref Vector3 ed)
        {
            float t = Mathf.Max(0, inspT); var g0 = cam.InverseTransformPoint(H.position + H.rotation * BodyMesh.GripR * scale) / scale; var b0 = cam.InverseTransformDirection(bl); int n = Ins.Length; Vector3 g, b; float ro; Vector3 Lp(Vector3 x, Vector3 y, float u) { return Vector3.Lerp(x, y, u); }
            if (t <= Ins[0].t) { float u = IK.S(0, Ins[0].t, t); g = Lp(g0, Ins[0].g, u) + new Vector3(0, -.03f * Mathf.Sin(u * Mathf.PI), 0); b = Vector3.Slerp(b0, Ins[0].b, u); ro = 0; }
            else if (t >= Ins[n - 1].t) { float u = IK.S(Ins[n - 1].t, InsEnd - .1f, t); g = Lp(Ins[n - 1].g, g0, u); b = Vector3.Slerp(Ins[n - 1].b, b0, u); ro = 360; }
            else { int i = 0; while (t > Ins[i + 1].t) i++; float u = IK.S(Ins[i].t, Ins[i + 1].t, t); g = Lp(Ins[i].g, Ins[i + 1].g, u); b = Vector3.Slerp(Ins[i].b, Ins[i + 1].b, u); ro = Mathf.Lerp(Ins[i].roll, Ins[i + 1].roll, u); }
            // 長兵器退遠一點，整把都看得見；呼吸帶一點起伏
            float L = BladeLen; if (twoHand && L > 1.4f) g.y -= .04f; g.y += Mathf.Sin(idleT * 1.35f) * .0035f; float dt = Time.deltaTime; if (!insInit || t < .05f) { igP = g; ibP = b; iroP = ro; insInit = true; } igP = Vector3.Lerp(igP, g, 1 - Mathf.Exp(-9 * dt)); ibP = Vector3.Slerp(ibP, b, 1 - Mathf.Exp(-7 * dt)); iroP = Mathf.Lerp(iroP, ro, 1 - Mathf.Exp(-7 * dt)); 
            float w = IK.S(0, .9f, t) * (1 - IK.S(InsEnd - 1.0f, InsEnd - .1f, t)); var B = cam.TransformDirection(ibP).normalized; var nrm = cam.TransformDirection(new Vector3(.10f, .22f, -.97f)); nrm = (nrm - B * Vector3.Dot(nrm, B)).normalized; nrm = Quaternion.AngleAxis(iroP, B) * nrm; var E = Vector3.Cross(nrm, B);
            // 手跟著劍轉，但手腕最多彎 26 度，其餘由握法吸收
            var fr = (cam.TransformPoint(igP * scale) - A.position).normalized; var palm = Quaternion.LookRotation(B, -(fr - B * Vector3.Dot(fr, B)).normalized); Two(A, F, H, cam.TransformPoint(igP * scale), cam.TransformDirection(new Vector3(.62f, -1, -.15f)), palm, k, 26); bl = Vector3.Slerp(bl, B, w).normalized; ed = Vector3.Slerp(ed, E, w); ed = (ed - bl * Vector3.Dot(ed, bl)).normalized;
        }

        /// 讓盾牌面向指定方向並保持直立
        static readonly Quaternion ShieldBase = Quaternion.Inverse(Quaternion.Euler(0, -90, 0) * Quaternion.Euler(0, 0, 180));
        void ShieldFace(Vector3 fwd, Vector3 up, Vector3 pos, float k)
        {
            var s = r.t["shieldH"]; var q0 = s.parent.rotation; var p0 = s.parent.TransformPoint(r.rest["shieldH"]); s.SetPositionAndRotation(Vector3.Lerp(p0, pos, k), Quaternion.Slerp(q0, Quaternion.LookRotation(fwd, up) * ShieldBase, k));
        }

        public Vector3 kick; // 揮砍時帶動鏡頭
        static Quaternion Hand(Vector3 b, Vector3 e) { return Quaternion.LookRotation(b, -e); }

        void Ride(float t, Vector3 vel)
        {
            float k = Mathf.Clamp01(vel.magnitude / (rideDragon ? 45 : 18)); float ln = (rideDragon ? 6 + 24 * k + rideLean : 3 + 15 * k) * (fp ? .12f : 1); r.Off("hips", 0, 0, 0); r.RotK("hips", 14, 0); r.Rot("belly", ln * 0.4f); r.Rot("torso", ln * 0.7f); r.Rot("head", -ln * 0.8f + lookPitch, lookYaw); float sp = rideDragon ? 42 : 27;
            for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; string q = i == 0 ? "L" : "R"; r.Rot("leg" + q, -66, 0, s * sp); r.Rot("shin" + q, 72); r.Rot("foot" + q, -10); if (fp) { r.Rot("arm" + q, (rideDragon ? -72 : -52) - 5 * k, 0, -s * 3); r.Rot("fore" + q, -44 - 6 * k, -s * 10, 0); } else { r.Rot("arm" + q, -40 - 10 * k, 0, -s * 5); r.Rot("fore" + q, -34 - 10 * k, -s * 8, 0); } }
        }

        /// 第一人稱持武器、拉弓、守衛等固定姿勢
        void Upper(float t, float w, float run)
        {
            void Hand(string n) { r.RotK(n, 26, 0); }
            if (guard) { r.Rot("armR", -14, 0, 16); r.Rot("foreR", -70, 6, 0); r.RotK("handR", 18, -8); return; }
            if (fp && armed && atk < 0 && !bow) { float b0 = Mathf.Sin(phase * 12.566f) * 3 * w, br = Mathf.Sin(t * 1.7f) * 1.4f; r.Rot("armR", -60 + b0 + br + 12 * run, 4, 17); r.Rot("foreR", -46 - b0 + 10 * run, 2, -2); r.RotK("handR", 26, 4); if (shield) { float k = block; r.RotK("armL", 22, Mathf.Lerp(-20, -58, k), Mathf.Lerp(6, 34, k), Mathf.Lerp(-16, -6, k)); r.RotK("foreL", 22, Mathf.Lerp(-66, -58, k), Mathf.Lerp(16, 42, k), 0); } else { float b2 = Mathf.Sin(phase * 12.566f + 1) * 3 * w; r.Rot("armL", -34 + b2, 8, -12); r.Rot("foreL", -70 - b2, 26, 8); } Hand("handL"); }
            if (bow && armed && aim <= 0.01f) { r.Rot("armL", -26, 0, -12); r.Rot("foreL", -40, 10, 0); Hand("handL"); }
            if (aim > 0.01f) { float pt = lookPitch; r.RotK("torso", 26, pt * 0.5f, 58); r.RotK("belly", 26, 0); r.RotK("head", 26, pt * 0.3f, -52); r.RotK("armL", 26, -88 + pt * 0.6f, -62, 0); r.RotK("foreL", 26, -4); r.RotK("armR", 26, -84 + pt * 0.5f, -56 - 30 * aim, 0); r.RotK("foreR", 26, -96 - 34 * aim, -10, 0); Hand("handL"); Hand("handR"); r.Off("armL", 0, 0, 0); r.Off("armR", 0, 0, 0); }
        }
    }

    /// 四足動物的動作：慢步、快步、奔馳的真實踏步順序，腳會貼合地形
    public class QuadAnim
    {
        static readonly string[] N = { "FL", "FR", "BL", "BR" }; public Rig r; readonly float[] l1 = new float[4], l2 = new float[4], a1 = new float[4], a2 = new float[4], g = new float[4]; readonly Vector3[] hip = new Vector3[4]; readonly float[] fz = new float[4]; readonly float bodyY, H, foot;
        public float phase, speed, scale = 1, air, liftK = 1; float lastYaw, t; public Spring pitchS, rollS, tail1, tail2, tailY, neckS, neckY; public float slopePitch, bobOut; public System.Action onStep; float lastBeat; public float galK, trotK, tuck;
        public QuadAnim(Rig rig, float footH)
        {
            r = rig; r.smooth = true; foot = footH; bodyY = r.rest["body"].y; t = Random.value * 10; float hs = 0;
            for (int i = 0; i < 4; i++) { var u = r.rest["up" + N[i]]; var lo = r.rest["lo" + N[i]]; var ft = r.rest["ft" + N[i]]; hip[i] = r.rest["body"] + u; l1[i] = new Vector2(lo.y, lo.z).magnitude; l2[i] = new Vector2(ft.y, ft.z).magnitude; a1[i] = Mathf.Atan2(-lo.z, -lo.y) * Mathf.Rad2Deg; a2[i] = Mathf.Atan2(-ft.z, -ft.y) * Mathf.Rad2Deg; fz[i] = hip[i].z + lo.z + ft.z; hs += hip[i].y * 0.25f; }
            H = hs; foot = hip[0].y + r.rest["loFL"].y + r.rest["ftFL"].y;
        }
        static float P01(float x) { return x - Mathf.Floor(x); }
        /// 回傳身體的上下起伏，供頭頸做反向穩定
        public void Tick(float dt, float sp, float heading, bool terrain, float crouch = 0.03f)
        {
            t += dt; sp /= scale; speed = Mathf.Lerp(speed, sp, 1 - Mathf.Exp(-8 * dt)); float turn = Mathf.Clamp(Mathf.DeltaAngle(lastYaw, heading) / Mathf.Max(dt, 0.001f), -240, 240); lastYaw = heading; float u = speed / Mathf.Sqrt(9.81f * H);
            float w = IK.S(0.03f, 0.22f, u); trotK = IK.S(0.62f, 0.95f, u); galK = Mathf.Lerp(galK, IK.S(2.2f, 2.8f, u), 1 - Mathf.Exp(-4 * dt)); float L = H * (1.25f + 0.76f * u); phase = P01(phase + speed * dt / L); float D = Mathf.Lerp(Mathf.Lerp(0.64f, 0.44f, trotK), 0.25f, galK); float st = Mathf.Min(D * L, H * 1.18f);
            float[] walk = { 0.25f, 0.75f, 0f, 0.5f }; float[] trot = { 0.5f, 1f, 0f, 0.5f }; float[] gal = { 0.52f, 0.64f, 0f, 0.13f };
            float p2 = Mathf.Cos(phase * 12.566f), p1 = Mathf.Cos(phase * 6.2832f - 0.9f); float bob = (0.012f * p2 * (1 - trotK) + 0.036f * -p2 * trotK * (1 - galK)) * H * w + 0.085f * p1 * H * galK - crouch * H; float breath = Mathf.Sin(t * 1.5f) * 0.004f * H * (1 - w); bobOut = bob;
            float pit = Mathf.Sin(phase * 6.2832f - 0.5f) * 6.5f * galK + Mathf.Sin(phase * 12.566f) * 1.0f * w * (1 - galK); float ps = pitchS.To(pit, 5, 0.8f, dt); float roll = rollS.To(Mathf.Clamp(-turn * 0.055f * Mathf.Clamp01(u * 0.5f), -11, 11) + Mathf.Sin(phase * 6.2832f) * 1.6f * w * (1 - galK), 2, 0.75f, dt);
            float by = bob + breath + air * 0.05f * H; r.Off("body", Mathf.Sin(t * 0.6f) * 0.008f * H * (1 - w), by, 0); r.RotK("body", 30, ps, 0, roll); var root = r.root; float cp = Mathf.Cos(-ps * Mathf.Deg2Rad), spn = Mathf.Sin(-ps * Mathf.Deg2Rad);
            for (int i = 0; i < 4; i++)
            {
                float off = Mathf.Lerp(Mathf.Lerp(walk[i], trot[i], trotK), gal[i], galK); float p = P01(phase - off + 1); bool back = i >= 2; float z, lift, fp;
                if (p < D) { float q = p / D; z = Mathf.Lerp(st / 2, -st / 2, q); lift = 0; fp = IK.S(0.7f, 1, q) * 38; }
                else { float q = (p - D) / (1 - D); float e = q * q * (3 - 2 * q); z = Mathf.Lerp(-st / 2, st / 2, e); lift = Mathf.Sin(Mathf.Pow(q, 0.8f) * Mathf.PI) * H * Mathf.Lerp(Mathf.Lerp(0.10f, 0.19f, trotK), back ? 0.27f : 0.33f, galK) * liftK; fp = Mathf.Lerp(back ? 58 : 82, -4, IK.S(0.25f, 0.95f, q)) * (0.6f + 0.4f * trotK); }
                z *= w; lift *= w; fp *= w; float gy = 0; if (terrain) { var wp = root.TransformPoint(new Vector3(hip[i].x, 0, fz[i] + z)); gy = Mathf.Clamp(root.InverseTransformPoint(new Vector3(wp.x, WorldMap.Height(wp.x, wp.z), wp.z)).y, -0.30f * H, 0.30f * H); } g[i] = Mathf.Lerp(g[i], gy, 1 - Mathf.Exp(-16 * dt));
                // 目標轉到身體座標
                float ty = foot + lift + g[i] - (bodyY + by), tz = fz[i] + z; float yy = ty * cp - tz * spn, zz = ty * spn + tz * cp; float hy = hip[i].y - bodyY, hz = hip[i].z; IK.Leg(yy - hy, zz - hz, l1[i], l2[i], back ? -1 : 1, out float A, out float B);
                if (air > 0.01f) { A = Mathf.Lerp(A, back ? 34 : -46, air); B = Mathf.Lerp(B, back ? -22 : 84, air); fp = Mathf.Lerp(fp, back ? 40 : 60, air); }
                if (tuck > 0.01f) { A = Mathf.Lerp(A, back ? 58 : 40, tuck); B = Mathf.Lerp(B, back ? 18 : 66, tuck); fp = Mathf.Lerp(fp, back ? 96 : 130, tuck); }
                r.RotK("up" + N[i], 42, A - a1[i], 0, -roll * 0.8f); r.RotK("lo" + N[i], 42, B - a2[i] + a1[i]); r.RotK("ft" + N[i], 42, fp - A - B + a2[i] - ps);
            }
            float beat = Mathf.Floor(phase * (galK > 0.5f ? 3 : 4)); if (beat != lastBeat) { lastBeat = beat; if (w > 0.4f && air < 0.1f) onStep?.Invoke(); }
        }
        public float Sin(float k, float o = 0) { return Mathf.Sin(phase * 6.2832f * k + o); }
    }
}
