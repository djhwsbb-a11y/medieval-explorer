using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 玩家的戰鬥：攻擊、格擋、閃避、弓箭、受傷與倒下
    public class Combat : MonoBehaviour
    {
        public const float MaxHp = 100; public float hp = MaxHp, hurtK, block, pull, rollT = -1, atkT = -1, zoom; public bool dead; public float deadT; float idleT, dur, regenShow; int kind, combo; bool queued, struck; Vector3 rollDir; float drawIn, holdT;
        Player pl { get { return G.player; } }
        public bool Rolling { get { return rollT >= 0; } }
        public bool Attacking { get { return atkT >= 0 && atkT < 0.72f; } }
        public bool Aiming { get { return pull > 0.02f || zoom > 0.1f; } }
        public bool Locked { get { return dead; } }
        /// 面向鏡頭方向側移（格擋、瞄準時）
        public bool Strafe { get { return !dead && !Rolling && (block > 0.2f || Aiming); } }
        public float SpeedK { get { return dead ? 0 : Attacking ? 0.32f : Strafe ? 0.45f : 1; } }

        struct Stat { public float dmg, range, dur, push; }
        static Stat Of(Weapon w) { switch (w) { case Weapon.Sword: return new Stat { dmg = 24, range = 2.5f, dur = 0.74f, push = 3 }; case Weapon.Axe: return new Stat { dmg = 38, range = 2.4f, dur = 0.98f, push = 5 }; case Weapon.Halberd: return new Stat { dmg = 32, range = 3.3f, dur = 1.0f, push = 4 }; default: return new Stat { dmg = 9, range = 1.8f, dur = 0.56f, push = 2 }; } }
        /// 各種武器的連段。每一段都是不同的動作，站定、衝刺、翻滾後、重擊各有各的招
        static readonly string[][] SwordCombo = { new[] { "M1", "M2", "M6", "M3" }, new[] { "M4", "M7", "M8", "M9" }, new[] { "M2", "M6", "M7", "M4", "M9" } }, KatanaCombo = { new[] { "K1", "K2", "K3" }, new[] { "M6", "K2", "M7", "M8" }, new[] { "K1", "M4", "K3" } }, RapierCombo = { new[] { "M10", "M4", "M10", "M9" }, new[] { "M1", "M10", "M6" } },
            MaceCombo = { new[] { "M1", "M5", "M2" }, new[] { "M6", "M3" }, new[] { "M2", "M1", "M5" } }, GreatCombo = { new[] { "G4", "G5", "G1", "G2" }, new[] { "G1", "G6", "G7" }, new[] { "G5", "G4", "G3" } }, AxeCombo = { new[] { "M5", "M2", "M3" }, new[] { "M1", "M6", "M5" } };
        static readonly int[] AxeCuts = { 2, 0 }, GreatCuts = { 3, 0 }, FistCuts = { 3 }, OtherCuts = { 0, 1, 2 };
        int comboSet = -1; float rollEnd = -9; bool heavyAtk;
        string PickClip(Weapon w, bool heavy)
        {
            var arm = Gear.Arms[Mathf.Clamp(pl.look.arm, 0, Gear.Arms.Length - 1)];
            bool two = w == Weapon.Halberd;
            if (combo == 0) comboSet = (comboSet + 1 + (Random.value < .5f ? 1 : 0)) % 6;
            // 貼身時用站姿劈砍。只有主動朝前衝刺且有空間才接跳斬。
            bool room = focus == null || Gap() > reach;
            var attackForward = Quaternion.Euler(0,attackYaw,0)*Vector3.forward;
            bool sprint = room && combo == 0 && pl.body.grounded && Input.GetKey(KeyCode.LeftShift) &&
                          Vector3.Dot(pl.body.vel,attackForward) > 5.8f;
            if (heavy)
            {
                heavyAtk = true;
                if (sprint) return two ? "GSlide" : "MJump";
                if (two) return room && combo%2==0 ? "GJump" : "G3";
                return combo%2==0 ? "MCast" : "M3";
            }
            heavyAtk = false;
            if (combo == 0 && Time.time - rollEnd < .35f) return two ? "G2" : "M4";
            if (sprint) return two ? "GSlide" : "MJump";
            var set = arm.style == 1 ? KatanaCombo : arm.style == 2 ? RapierCombo : arm.style == 3 ? MaceCombo : two ? GreatCombo : w == Weapon.Axe ? AxeCombo : SwordCombo; var q = set[comboSet % set.Length]; return q[combo % q.Length];
        }

        static readonly float[] Armor = { 0, 0.15f, 0.28f, 0.40f };

        public void Tick(float dt, ref Vector2 mv)
        {
            var a = pl.anim; hurtK = Mathf.MoveTowards(hurtK, 0, dt * 1.6f); idleT += dt;
            if (dead) { deadT += dt; mv = Vector2.zero; a.dead = Mathf.MoveTowards(Mathf.Max(a.dead, 0.001f), 1, dt / 1.7f); a.atk = -1; a.aim = a.block = 0; if (deadT > 4.2f) Wake(); return; }
            if (idleT > 6 && hp < MaxHp) hp = Mathf.Min(MaxHp, hp + 7 * dt);
            var w = pl.drawn ? pl.look.weapon : Weapon.None; bool dragon = pl.mount is Dragon, water = !pl.mount && pl.body.water, can = G.Playing && !dragon && !water;
            bool lmb = G.Playing && Input.GetMouseButton(0), lmbDown = G.Playing && Input.GetMouseButtonDown(0), rmb = G.Playing && Input.GetMouseButton(1);
            if (water && pl.drawn) pl.Draw(false);
            if (can && G.Playing && Input.GetKeyDown(KeyCode.R) && pl.look.weapon != Weapon.None) pl.Draw(!pl.drawn);
            // 檢視武器
            if (can && !a.Inspecting && !pl.mount && !Rolling && !Attacking && G.Playing && Input.GetKeyDown(KeyCode.F)) { if (!G.cam.firstPerson) G.hud.Toast("按 V 切到第一人稱，再按 F 檢視武器"); else { if (!pl.drawn && pl.look.weapon != Weapon.None) { pl.Draw(true); wantInsp = true; } else a.StartInspect(); inspS = 0; } }
            if (wantInsp && pl.seq < 0) { wantInsp = false; if (pl.drawn && !Attacking) a.StartInspect(); }
            if (a.Inspecting && pl.drawn && !bow0)
            {
                float it = a.inspT;
                if (inspS == 0 && it > 4.8f) { inspS = 1; G.sfx.Play(G.sfx.bladeRing, .30f); }
                if (a.PalmSword && inspS == 1 && it > 8.6f) { inspS = 2; G.sfx.Play(G.sfx.bladeSlide, .35f, .62f); }
                if (a.Flourishing && inspS == 2 && it > 12.12f)
                {
                    inspS = 3;
                    var wh = Gear.Arms[Mathf.Clamp(pl.look.arm,0,Gear.Arms.Length-1)].wh;
                    G.sfx.Play(G.sfx.Wh(wh), .19f, .92f);
                }
            }
            // 藥水
            if (healT > 0) { float dose = Mathf.Min(dt, healT); healT -= dose; hp = Mathf.Min(MaxHp, hp + 42 * dose); }
            if (G.Playing && Input.GetKeyDown(KeyCode.Z)) Drink();
            // 閃避
            if (can && !pl.mount && G.Playing && Input.GetKeyDown(KeyCode.Q)) { Roll(mv); }
            if (rollT >= 0) { rollT += dt / 0.96f; if (rollT >= 1) { rollT = -1; rollEnd = Time.time; } }
            // 弓
            bool bow = w == Weapon.Bow; if (can && !pl.drawn && lmbDown && pl.look.weapon != Weapon.None) { pl.Draw(true, true); drawIn = 0.28f; if (pl.look.weapon == Weapon.Bow) lmbDown = false; else pend = true; w = pl.look.weapon; bow = w == Weapon.Bow; }
            drawIn -= dt;
            if (can && bow && !Rolling && pl.seq < 0)
            {
                bool hold = lmb && drawIn < 0; if (hold) { if (pull <= 0) G.sfx.Play(G.sfx.bowDraw, 0.5f); pull = Mathf.MoveTowards(pull, 1, dt / 0.75f); holdT = 0; } else if (pull > 0) { if (pull > 0.3f) Shoot(pull); pull = 0; holdT = 0.35f; }
            }
            else pull = 0;
            holdT -= dt; zoom = Mathf.MoveTowards(zoom, bow && can && (rmb || pull > 0.05f) ? 1 : 0, dt * 5); a.aim = bow && pl.seq < 0 && !Rolling && (pull > 0 || rmb || holdT > 0) ? Mathf.Max(0.02f, pull) : 0;
            if (bow0) pl.rig.Active("arrow", a.aim > 0 && (pull > .02f || holdT <= 0 && rmb));
            // 格擋
            if (pl.DrawBusy) { if (lmbDown && pl.seqOn && !bow) pend = true; lmbDown = false; } else if (pend) { pend = false; lmbDown = pl.drawn; }
            block = Mathf.MoveTowards(block, can && rmb && !pl.DrawBusy && !bow && !Rolling && !Attacking && !pl.mount ? 1 : 0, dt * 7); { bool bh = can && rmb && !bow; if (bh && !blockHeld) blockAt = Time.time; blockHeld = bh; } if (block > 0.1f && !pl.drawn && pl.look.weapon != Weapon.None) pl.Draw(true); a.block = block;
            // 近戰
            bool middle = pl.drawn && Input.GetMouseButtonDown(2);
            if (can && !bow && !Rolling && (lmbDown || middle))
            {
                bool heavy = middle || Input.GetKey(KeyCode.LeftAlt) ||
                             (Input.GetKey(KeyCode.LeftShift) && pl.body.vel.magnitude < 5.5f);
                if (atkT < 0) Swing(w, heavy);
                else
                {
                    queued = true;
                    queuedHeavy = heavy;
                }
            }
            if (can && Input.GetKeyDown(KeyCode.X) && !pl.mount && !Rolling && atkT < 0) Kick();
            if (atkT >= 0)
            {
                var s = Of(w);
                float previous = atkT;
                bool track = !pl.mount && can;
                if (!track || TurnToAttack(dt)) atkT += dt / dur;
                if (track) StepIntoStrike(previous);
                string wh = kicking || w == Weapon.None ? "whSmall" : Gear.Arms[Mathf.Clamp(pl.look.arm, 0, Gear.Arms.Length - 1)].wh;
                float pitch = kicking ? .7f : heavyAtk ? .84f : 1;
                if (!whooshed && (.40f - atkT) * dur * pitch <= Sfx.WhLead(wh)) { whooshed = true; G.sfx.Play(G.sfx.Wh(wh), heavyAtk ? 1 : .86f, pitch); } if (!struck && atkT >= 0.40f) { struck = true; Strike(s); }
                var mc = clipNow != null && Motion.All.TryGetValue(clipNow, out var mq) ? mq : null;
                float fin = mc == null ? .66f : Mathf.Clamp(Mathf.Max(mc.EndU,mc.Hit2) + .035f, .55f, .97f);
                if (mc != null && mc.Hit2 > 0 && !struck2)
                {
                    if (!whooshed2 && (mc.Hit2 - atkT) * dur * 1.06f <= Sfx.WhLead(wh))
                    {
                        whooshed2 = true;
                        G.sfx.Play(G.sfx.Wh(wh), .8f, 1.06f);
                    }
                    if (atkT >= mc.Hit2) { struck2 = true; Strike(s); }
                }
                if (queued && can && !bow && atkT >= fin) Swing(w, queuedHeavy);
                else if (atkT >= 1) { atkT = -1; combo = 0; focus = null; }
            }
            a.atk = atkT; a.atkKind = kind; a.weapon = w; a.twoHand = w == Weapon.Halberd; a.atkClip = atkT >= 0 ? clipNow : null;
            if (pl.drawn && !G.cam.firstPerson && atkT < 0 && !Aiming && block < 0.1f && !Enemies.Fight) { pl.drawnT -= dt; if (pl.drawnT < 0) pl.Draw(false); } else pl.drawnT = 14;
        }

        bool queuedHeavy, struck2, whooshed, whooshed2;
        string clipNow;
        Enemies.Foe focus;
        float reach, stride, attackYaw;

        float Gap()
        {
            var delta = focus.pos - pl.transform.position;
            delta.y = 0;
            return delta.magnitude - focus.radius;
        }

        bool KeepFocus()
        {
            if (focus == null || !Enemies.active.Contains(focus) || Gap() > reach+1.65f) return false;
            var p = pl.transform.position;
            float angle = Mathf.Abs(Mathf.DeltaAngle(G.cam.yaw, Yaw(focus.pos-p)));
            return angle < (G.cam.firstPerson ? 48 : 82) && Enemies.MeleeSight(p,focus);
        }

        void AimMelee(float range, float approach)
        {
            reach = range;
            if (pl.mount) { focus = null; return; }
            // 揮刀中途不換人，下一刀才重新選擇視線內的目標。
            if (atkT < 0 || !KeepFocus() || Gap() > reach+approach)
                focus = Enemies.Near(pl.transform.position, G.cam.yaw, reach+approach, G.cam.firstPerson ? 32 : 58);
            attackYaw = focus != null ? Yaw(focus.pos-pl.transform.position) : G.cam.yaw;
        }

        bool TurnToAttack(float dt)
        {
            if (focus != null && !KeepFocus())
            {
                focus = null;
                stride = 0;
            }
            if (focus != null) attackYaw = Yaw(focus.pos-pl.transform.position);
            if (G.cam.firstPerson)
            {
                // 讓滑鼠可以主動轉開，第一人稱只輕推水平視角。
                if (focus != null && Mathf.Abs(Input.GetAxis("Mouse X")) < .25f)
                    G.cam.yaw = Mathf.MoveTowardsAngle(G.cam.yaw, attackYaw, 105*dt);
                pl.heading = G.cam.yaw;
            }
            else
            {
                float turn = Mathf.DeltaAngle(pl.heading,attackYaw);
                float step = turn*(1-Mathf.Exp(-17*dt));
                pl.heading += Mathf.Clamp(step,-720*dt,720*dt);
            }
            // 背向較遠的目標時先轉進起手姿勢，保留整段前踏時間。
            return atkT > 0 || focus == null || stride <= 0 || Gap() <= reach*.78f || !RootMove ||
                   !pl.body.grounded || G.cam.firstPerson ||
                   Mathf.Abs(Mathf.DeltaAngle(pl.heading,attackYaw)) <= 18;
        }

        void StepIntoStrike(float previous)
        {
            if (!RootMove || !pl.body.grounded || stride<=0) return;
            // 每刀只積分一次前踏，收招與轉身的腳部修正留給逆向運動學。
            float advance = stride*(IK.S(.025f,.40f,atkT)-IK.S(.025f,.40f,previous));
            if (focus != null) advance = Mathf.Min(advance, Gap()-reach*.78f);
            float error = Mathf.Abs(Mathf.DeltaAngle(pl.heading,attackYaw));
            advance *= 1-IK.S(18,65,error);
            if (advance > 0) pl.RootStep(Quaternion.Euler(0,pl.heading,0)*Vector3.forward*advance);
        }
        public bool RootMove { get { return atkT >= 0 && !pl.mount && clipNow != null; } }
        /// 踢擊：把舉盾或貼身的敵人踢開
        void Kick()
        {
            stride = .22f;
            AimMelee(1.7f,stride);
            pl.EndDraw();
            atkT = 0;
            struck = struck2 = queued = heavyAtk = whooshed = whooshed2 = false;
            clipNow = pl.look.weapon == Weapon.Halberd && pl.drawn ? "GKick" : "MKick";
            kicking = true;
            dur = ClipDur(clipNow)*.95f;
            pl.anim.chainBlend = Mathf.Clamp(dur*.19f, .10f, .19f);
            kind = 0;
            G.sfx.Play(pl.look.armor >= 2 ? G.sfx.mail : G.sfx.leather, .4f);
        }
        bool kicking;
        public static float ClipDur(string c) { if (!Motion.All.TryGetValue(c, out var m)) return 1; float pre = m.strike / 30f / .4f, post = (m.n - 1 - m.strike) / 30f / .6f; return Mathf.Clamp((pre + post) * .5f / 1.16f, .72f, 1.75f); }
        void Swing(Weapon w, bool heavyIn = false)
        {
            if (atkT < 0) combo = 0;
            var arm = Gear.Arms[Mathf.Clamp(pl.look.arm, 0, Gear.Arms.Length - 1)];
            var stat = Of(w);
            AimMelee(stat.range * arm.reach, w == Weapon.None ? 0 : 1.16f);
            kicking = heavyAtk = false;
            clipNow = w == Weapon.None || pl.mount ? null : PickClip(w, heavyIn);
            if (clipNow != null && !Motion.All.ContainsKey(clipNow)) clipNow = w == Weapon.Halberd ? "G1" : "M1";
            // 參照原片段步幅，空揮只踏一小步，鎖定時補足進入刀圍所需的距離。
            float authored = clipNow == null ? 0 : Lunge.At(clipNow,1);
            stride = Mathf.Clamp(authored*.42f,.12f,.54f);
            if (focus != null)
                stride = Mathf.Clamp(Gap()-reach*.86f,0,1.16f);
            pl.EndDraw();
            atkT = 0;
            struck = struck2 = queued = whooshed = whooshed2 = false;
            dur = clipNow != null ? ClipDur(clipNow) / arm.speed : stat.dur;
            pl.anim.chainBlend = Mathf.Clamp(dur*.19f, .10f, .19f);
            int[] seq = w == Weapon.Axe ? AxeCuts : w == Weapon.Halberd ? GreatCuts : w == Weapon.None ? FistCuts : OtherCuts;
            kind = seq[combo++ % seq.Length];
            G.sfx.Play(pl.look.armor >= 2 ? G.sfx.mail : G.sfx.cloth, .14f);
        }
        static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        void Strike(Stat s)
        {
            var w0 = pl.drawn ? pl.look.weapon : Weapon.None; bool heavy = w0 == Weapon.Axe || w0 == Weapon.Halberd; var p = pl.transform.position; var arm0 = Gear.Arms[Mathf.Clamp(pl.look.arm, 0, Gear.Arms.Length - 1)]; float yaw = pl.mount ? G.cam.yaw : pl.heading, range = (kicking ? 1.7f : s.range * arm0.reach) + (pl.mount ? 1.2f : 0), dmg = kicking ? 7 : s.dmg * arm0.dmg * (heavyAtk ? 1.65f : 1) * (1 + .06f * Mathf.Min(combo - 1, 4)); if (kicking) s.push = 9; else if (heavyAtk) s.push *= 1.8f; heavy |= heavyAtk; if (pl.mount) { p = pl.mount.transform.position; dmg *= 1 + Mathf.Clamp01(pl.mount.body.vel.magnitude / 20) * 0.6f; }
            bool any = false, kill = false; var cr = G.cam.cam.transform; var sd = HumanAnim.CutDir(kind); var dirW = (cr.right * sd.x + cr.up * sd.y + cr.forward * .35f).normalized; foreach (var f in Enemies.active) { var d = f.pos - p; d.y = 0; if (d.magnitude > range + f.radius) continue; if (d.magnitude > f.radius + 0.5f && Mathf.Abs(Mathf.DeltaAngle(yaw, Yaw(d))) > (pl.mount ? 110 : 68)) continue;
                if (!Enemies.MeleeSight(p, f)) continue;
                f.Hurt(dmg * Random.Range(0.92f, 1.08f), d.normalized * s.push, false); any = true; kill |= f.Dead; var hp0 = Vector3.Lerp(f.pos + Vector3.up * f.height * .62f, p + Vector3.up * 1.35f, f.radius / Mathf.Max(d.magnitude, f.radius + .1f)); G.fx.Hit(hp0, dirW, f.Mat, (heavy ? 1.35f : 1) * (f.Dead ? 1.3f : 1), f.Gore, f.t, f.Dead); }
            if (any) { float k = (heavy ? 1.5f : heavyAtk ? 1.4f : 1) * (kill ? 1.25f : 1); Effects.Stop(kill ? .13f : heavy ? .10f : .065f); G.cam.shake = Mathf.Max(G.cam.shake, 0.22f * k); G.cam.Punch(new Vector3(-sd.y * 1.5f, sd.x * 1.5f, -sd.x * 1.1f) * k, 1.6f * k); if (kill) G.sfx.Play(G.sfx.thud, .6f, .8f); return; }
            // 沒砍到人但砍到牆、樹、木桶：彈開
            var o = G.cam.firstPerson ? cr.position : p + Vector3.up * 1.35f; var fw = G.cam.firstPerson ? cr.forward : Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (w0 != Weapon.None && Physics.Raycast(o, fw, out var hw, s.range * .72f, 1)) { bool wd = Sfx.IsWood(hw.collider.name); G.fx.Hit(hw.point + hw.normal * .03f, (hw.normal + dirW * .5f).normalized, wd ? 3 : 4, .8f); G.sfx.Play(wd ? G.sfx.blockWood : G.sfx.blockSteel, .55f, 1); Effects.Stop(.04f); G.cam.Punch(new Vector3(-1.2f, 0, sd.x), .8f); G.cam.shake = Mathf.Max(G.cam.shake, .2f); }
        }
        bool pend, wantInsp; int inspS; bool bow0 { get { return pl.look.weapon == Weapon.Bow; } }
        public void Drink() { if (dead) return; if (G.hud.save.potions <= 0) G.hud.Toast("沒有治療藥水了"); else if (hp >= MaxHp - 1) G.hud.Toast("體力是滿的"); else if (healT <= 0) { G.hud.save.potions--; healT = 1.3f; G.sfx.Play(G.sfx.drip, .9f, .8f); G.sfx.Play(G.sfx.leather, .4f); G.fx.Sparkle(pl.transform.position + Vector3.up * 1.1f, new Color(1.1f, .35f, .25f), 14); } }
        float healT; float blockAt = -9; bool blockHeld;

        void Roll(Vector2 mv)
        {
            if (Rolling || !pl.body.grounded) return; rollT = 0; atkT = -1; queued = false; combo = 0; pull = 0; rollDir = mv.sqrMagnitude > 0.01f ? Quaternion.Euler(0, G.cam.yaw, 0) * new Vector3(mv.x, 0, mv.y).normalized : Quaternion.Euler(0, pl.heading, 0) * Vector3.forward; rollBack = false; G.sfx.Play(pl.look.armor >= 2 ? G.sfx.mail : G.sfx.leather, 0.5f, 0.9f); G.sfx.Play(G.sfx.cloth, 0.6f, 0.8f); G.sfx.Play(G.sfx.land, .28f, 1.2f); G.fx.Dust(pl.transform.position, 4);
        }
        bool rollBack; public Vector3 RollVel { get { return rollDir * Mathf.Lerp(7.4f, 1.6f, Mathf.Clamp01(rollT * rollT * rollT)); } } public Vector3 RollDir { get { return rollDir; } } public bool RollBack { get { return rollBack; } }

        void Shoot(float k)
        {
            var cam = G.cam.cam.transform; var from = pl.mount ? pl.rig.t["torso"].position + Vector3.up * 0.2f : pl.transform.position + Vector3.up * 1.42f; var to = cam.position + cam.forward * 90;
            { float best = 90; if (Physics.Raycast(cam.position, cam.forward, out var h, 90, 1)) best = h.distance; for (float t = 3; t < best; t += 1.5f) { var q = cam.position + cam.forward * t; if (q.y < WorldMap.Height(q.x, q.z)) { best = t; break; } } to = cam.position + cam.forward * Mathf.Max(6, best); }
            var dir = (to - from).normalized; float dist = (to - from).magnitude, v = 52 * Mathf.Lerp(0.55f, 1, k); dir = (dir + Vector3.up * (dist / v * 9 * 0.5f / v)).normalized; // 牆面貼在弓前時，箭必須先從弓手這一側做碰撞檢查。
            float muzzle = Physics.Raycast(from, dir, out var near, .77f, 1, QueryTriggerInteraction.Ignore) ? Mathf.Max(0, near.distance - .11f) : .70f;
            Arrows.Fire(from + dir * muzzle, dir * v, 34 * Mathf.Lerp(0.4f, 1, k), true); G.sfx.Play(G.sfx.bow, 0.7f);
        }

        /// 敵人命中玩家；回傳是否造成傷害
        public bool Hurt(float dmg, Vector3 from, string by = null)
        {
            if (dead || Rolling && rollT < 0.55f || G.hud.state == Hud.State.Title) return false; var d = from - pl.transform.position; d.y = 0; idleT = 0; float yaw = pl.heading;
            if (block > 0.5f && Mathf.Abs(Mathf.DeltaAngle(yaw, Yaw(d))) < 75) { bool sh = pl.look.shield >= 0, perfect = Time.time - blockAt < .26f; dmg *= perfect ? 0 : sh ? 0.08f : 0.42f; var at = pl.transform.position + Vector3.up * 1.28f + d.normalized * 0.62f; if (G.cam.firstPerson) { var c = G.cam.cam.transform; at = c.position + c.forward * .85f + c.right * (sh ? -.20f : .05f) - c.up * .12f; } G.fx.Block(at, d.normalized, perfect); G.sfx.Play(perfect ? G.sfx.blockPerfect : sh ? G.sfx.blockWood : G.sfx.blockSteel, .95f, 1); if (sh && !perfect) G.sfx.Play(G.sfx.blockSteel, .35f, .92f); pl.anim.flinch = perfect ? .6f : 1; Effects.Stop(perfect ? .12f : .05f); G.cam.Punch(new Vector3(-2.2f, Random.Range(-1f, 1f), 1.4f) * (perfect ? 1.3f : 1), perfect ? 2.6f : 1.2f); G.cam.shake = Mathf.Max(G.cam.shake, 0.3f); pl.shove = -d.normalized * (perfect ? .8f : 2.2f);
                if (perfect) { Popup(at + Vector3.up * .5f, "完美格擋", new Color(1, .88f, .5f), 30); foreach (var f in Enemies.active) if (!f.Dead && !f.ranged && (f.pos - from).sqrMagnitude < 4) { f.stag = f.boss ? .5f : 1.25f; f.atk = -1; f.cd = 1.2f; f.push += -(pl.transform.position - f.pos).normalized * (f.boss ? 1 : 4); if (f.ha != null) f.ha.flinch = 1; } } }
            else { G.sfx.Play(G.sfx.hurt, 0.6f); G.sfx.Play(pl.look.armor == 3 ? G.sfx.hitPlate : pl.look.armor == 2 ? G.sfx.hitMail : pl.look.armor == 1 ? G.sfx.hitLeather : G.sfx.hit, .85f); hurtK = 1; Wounded(d.normalized, dmg); G.cam.Punch(new Vector3(2.4f, Random.Range(-2f, 2f), Random.Range(-2.5f, 2.5f)), -1.2f); Effects.Stop(.04f); pl.anim.flinch = 1; pl.shove = -d.normalized * 3.6f; G.cam.shake = Mathf.Max(G.cam.shake, 0.7f); if (atkT >= 0 && atkT < 0.36f) atkT = -1; pull = 0; }
            hp -= dmg * (1 - Armor[Mathf.Clamp(pl.look.armor, 0, 3)]) * (pl.mount ? 0.7f : 1); if (hp <= 0) Die(); return true;
        }
        /// 自己受傷：血從身上往來襲的方向濺出，也濺到鏡頭上
        void Wounded(Vector3 to, float dmg)
        {
            float k = Mathf.Clamp(dmg / 22f, .45f, 1.5f) * (pl.look.armor >= 2 ? .6f : 1); var side = Vector3.Cross(Vector3.up, to) * (Random.value < .5f ? -1 : 1); var at = pl.transform.position + Vector3.up * Random.Range(1.05f, 1.4f) + to * .2f; if (pl.mount) at = pl.rig.t["torso"].position + to * .2f; if (G.cam.firstPerson) { var c = G.cam.cam.transform; at = c.position + c.forward * .85f - c.up * .42f + c.right * Random.Range(-.25f, .25f); }
            G.fx.Bleed(at, (to * .5f + side * .7f + Vector3.up * .35f).normalized, k, pl.transform, false); G.cam.Gore(k * (G.cam.firstPerson ? 1 : .2f)); if (pl.look.armor >= 2) G.fx.Hit(at, to, 2, .6f);
        }
        void Die()
        {
            hp = 0; dead = true; deadT = 0; atkT = -1; block = pull = zoom = 0; rollT = -1; if (pl.mount) pl.Dismount(); G.sfx.Play(G.sfx.thud, 0.8f, 0.8f); Lost = Mathf.RoundToInt(G.hud.save.coins * 0.1f); G.hud.save.coins -= Lost;
        }
        public int Lost;
        void Wake()
        {
            Poi best = null; float bd = 1e18f; var p = pl.transform.position; foreach (var q in WorldMap.Pois) if (q.type == PoiType.Village || q.type == PoiType.Plains || q.type == PoiType.Hamlet || q.type == PoiType.Mine || q.type == PoiType.Port || q.type >= PoiType.Willow && q.type <= PoiType.Mirror || q.type == PoiType.Inn) { float d = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z); if (d < bd) { bd = d; best = q; } }
            dead = false; hp = MaxHp; pl.anim.dead = 0; pl.Draw(false); idleT = 99; Enemies.Calm(); pl.Teleport(best.Pos + new Vector3(0, 0, -12)); wakeT = 1.2f; G.hud.Toast("你在" + best.name + "醒來，遺失了 " + Lost + " 枚金幣"); G.hud.Save();
        }
        public float wakeT;

        // ---------- 介面 ----------
        class Pop { public Vector3 p; public string s; public float t; public Color c; public int size; } readonly List<Pop> pops = new List<Pop>();
        public void Popup(Vector3 p, string s, Color c, int size = 26) { pops.Add(new Pop { p = p + Random.insideUnitSphere * 0.25f, s = s, c = c, size = size }); }
        static readonly Color Red = new Color(0.80f, 0.17f, 0.17f), Ink = new Color(0.13f, 0.10f, 0.12f), Paper = new Color(0.96f, 0.91f, 0.78f), Gold = new Color(0.95f, 0.76f, 0.32f); float shown = MaxHp;
        void Update() { float dt = Time.deltaTime; shown = Mathf.MoveTowards(shown, hp, dt * 38); if (shown < hp) shown = hp; wakeT -= dt; for (int i = pops.Count - 1; i >= 0; i--) { pops[i].t += dt; pops[i].p += Vector3.up * dt * 0.9f; if (pops[i].t > 0.95f) pops.RemoveAt(i); } }
        void Bar(Hud h, float x, float y, float w, float hh, float k, float k2, Color c) { h.Rect(x - 3, y - 3, w + 6, hh + 6, Ink); h.Rect(x, y, w, hh, new Color(0.28f, 0.20f, 0.20f)); h.Rect(x, y, w * Mathf.Clamp01(k2), hh, new Color(0.95f, 0.85f, 0.6f)); h.Rect(x, y, w * Mathf.Clamp01(k), hh, c); h.Rect(x, y, w * Mathf.Clamp01(k), hh * 0.35f, new Color(1, 1, 1, 0.16f)); }
        public void Draw(Hud h, float W, float H)
        {
            var cam = G.cam.cam; if (hurtK > 0.01f) h.Rect(0, 0, W, H, new Color(0.45f, 0.01f, 0.01f, hurtK * 0.10f)); else if (hp < 30 && !dead) h.Rect(0, 0, W, H, new Color(0.5f, 0, 0, 0.06f + 0.04f * Mathf.Sin(Time.time * 5)));
            // Cinder UI 血條（左上）：back/fill/frame 三層真素材
            if (h.uiBarBack) { var br = new Rect(36, 48, 380, 26); GUI.DrawTexture(br, h.uiBarBack, ScaleMode.StretchToFill, true);
                if (h.uiBarFill) GUI.DrawTextureWithTexCoords(new Rect(br.x, br.y, br.width * Mathf.Clamp01(hp / MaxHp), br.height), h.uiBarFill, new Rect(0, 0, Mathf.Clamp01(hp / MaxHp), 1));
                if (h.uiBarFrame) GUI.DrawTexture(br, h.uiBarFrame, ScaleMode.StretchToFill, true); }
            else Bar(h, 36, 54, 360, 7, hp / MaxHp, shown / MaxHp, Red);
            // 右下道具欄：藥水格（金細框）
            float sx = W - 150, sy = H - 150; if (h.uiSlot) GUI.DrawTexture(new Rect(sx, sy, 96, 96), h.uiSlot, ScaleMode.StretchToFill, true); else h.Rect(sx, sy, 96, 96, new Color(0.05f, 0.04f, 0.03f, 0.72f));
            var gd = new Color(0.72f, 0.58f, 0.32f, 0.9f); h.Rect(sx, sy, 96, 1.5f, gd); h.Rect(sx, sy + 94.5f, 96, 1.5f, gd); h.Rect(sx, sy, 1.5f, 96, gd); h.Rect(sx + 94.5f, sy, 1.5f, 96, gd);
            h.Text(sx, sy + 14, 96, 40, "藥水", 24, Paper); h.Text(sx, sy + 52, 96, 34, "× " + h.save.potions, 22, new Color(1, .72f, .6f)); h.Text(sx - 30, sy + 100, 156, 30, "Z 喝", 18, new Color(0.82f, 0.76f, 0.62f));
            bool S(Vector3 p, out Vector2 o) { var v = cam.WorldToViewportPoint(p); o = new Vector2(v.x * W, (1 - v.y) * H); return v.z > 0.3f && v.x > -0.1f && v.x < 1.1f; }
            Enemies.Foe boss = null; foreach (var f in Enemies.active) { if (f.Dead || f.dummy) continue; if (f.boss) { if (f.aggro) boss = f; continue; } if (f.show <= 0) continue; if (S(f.pos + Vector3.up * (f.height + 0.35f), out var o)) { float w = 70; Bar(h, o.x - w / 2, o.y, w, 7, f.hp / f.max, f.lag / f.max, Red); } }
            foreach (var q in pops) if (S(q.p, out var o)) { var c = q.c; c.a = Mathf.Clamp01((0.95f - q.t) * 3); h.Text(o.x - 100, o.y - 20, 200, 40, q.s, q.size, c); }
            if (boss != null) { h.Text(0, H - 176, W, 40, boss.name, 28, Paper); Bar(h, W / 2 - 360, H - 134, 720, 16, boss.hp / boss.max, boss.lag / boss.max, Red); }
            if (!dead && !(pl.mount is Dragon) && (Aiming || pl.drawn && G.cam.firstPerson)) { float g = Aiming ? Mathf.Lerp(20, 6, pull) : 7; var c = new Color(1, 1, 1, 0.85f); h.Rect(W / 2 - g - 10, H / 2 - 1.5f, 10, 3, c); h.Rect(W / 2 + g, H / 2 - 1.5f, 10, 3, c); h.Rect(W / 2 - 1.5f, H / 2 - g - 10, 3, 10, c); h.Rect(W / 2 - 1.5f, H / 2 + g, 3, 10, c); }
            if (dead) { float k = Mathf.Clamp01((deadT - 0.6f) / 1.4f); h.Rect(0, 0, W, H, new Color(0.03f, 0.01f, 0.02f, Mathf.Clamp01(k * 0.75f + Mathf.Clamp01((deadT - 3.4f) / 0.7f) * 0.25f))); h.Text(0, H / 2 - 70, W, 110, "你倒下了", 88, new Color(0.78f, 0.16f, 0.16f, k)); }
            else if (wakeT > 0) h.Rect(0, 0, W, H, new Color(0.03f, 0.01f, 0.02f, Mathf.Clamp01(wakeT)));
        }
    }

    /// 飛行中的箭
    public class Arrows : MonoBehaviour
    {
        class A { public Transform t; public Vector3 v; public float dmg, life; public bool mine, stuck; } static readonly List<A> all = new List<A>(); static Mesh mesh; static Arrows inst;
        public static void Reset() { all.Clear(); mesh = null; inst = new GameObject("箭").AddComponent<Arrows>(); }
        public static void Fire(Vector3 p, Vector3 v, float dmg, bool mine)
        {
            if (!mesh) { var b = new SB(); b.Tint(0x9a7248); b.Box(0, 0, 0, 0.026f, 0.026f, 0.74f, L.Plank); b.Tint(0xc6ccd6); b.Taper(new Vector3(0, 0, 0.37f), new Vector3(0, 0, 0.50f), 0.06f, 0.06f, 0.004f, 0.004f, L.Metal); b.Tint(mine ? 0xe8e0d0 : 0xb03a40); b.Double(new Vector3(-0.055f, 0, -0.36f), new Vector3(-0.055f, 0, -0.22f), new Vector3(0.055f, 0, -0.22f), new Vector3(0.055f, 0, -0.36f), L.Flat); b.Double(new Vector3(0, -0.055f, -0.36f), new Vector3(0, -0.055f, -0.22f), new Vector3(0, 0.055f, -0.22f), new Vector3(0, 0.055f, -0.36f), L.Flat); mesh = b.Build("箭"); }
            var go = new GameObject("箭") { layer = G.LayerActor }; go.transform.SetParent(inst.transform, false); go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(v)); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = G.mat; all.Add(new A { t = go.transform, v = v, dmg = dmg, mine = mine });
            if (all.Count > 60) { Destroy(all[0].t.gameObject); all.RemoveAt(0); }
        }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var a = all[i]; a.life += dt; if (!a.t || a.life > (a.stuck ? 9 : 6)) { if (a.t) Destroy(a.t.gameObject); all.RemoveAt(i); continue; } if (a.stuck) continue;
                a.v += Vector3.down * 9 * dt; var p = a.t.position; float len = a.v.magnitude * dt; var dir = a.v.normalized; bool gone = false; if (Physics.Raycast(p, dir, out var h, len + 0.3f, 1)) { a.t.position = h.point - dir * 0.32f; a.stuck = true; a.life = 0; G.sfx.At(G.sfx.arrowHit, h.point, 1, 1, 50); continue; }
                int n = Mathf.CeilToInt(len / 0.3f); for (int k = 1; k <= n && !gone; k++)
                {
                    var q = p + dir * (len * k / n); float gy = WorldMap.Height(q.x, q.z); if (q.y < 0 && gy < 0) { G.fx.Splash(new Vector3(q.x, 0.05f, q.z), 5); gone = true; break; } if (q.y < gy) { a.t.position = q - dir * 0.3f; a.stuck = true; a.life = 0; break; }
                    if (a.mine) { foreach (var f in Enemies.active) { if (f.Dead) continue; var d = q - f.pos; float y = d.y; d.y = 0; if (y < -0.1f || y > f.height + 0.1f || d.magnitude > f.radius + 0.18f) continue; bool head = y > f.height * 0.82f && !f.beast; f.Hurt(a.dmg * (head ? 1.6f : 1), dir * 2.4f, head); G.fx.Hit(q, (-dir + Vector3.up * .25f).normalized, f.Mat, head ? 1.1f : .7f, f.Gore, f.t, f.Dead); gone = true; break; } }
                    else { var bp = G.player.transform.position; var d = q - bp; float y = d.y; d.y = 0; if (y > 0 && y < 1.85f && d.magnitude < 0.45f) { if (G.player.combat.Hurt(a.dmg, bp - dir * 3)) gone = true; } }
                }
                if (gone) { Destroy(a.t.gameObject); all.RemoveAt(i); continue; } if (!a.stuck) { a.t.position = p + dir * len; a.t.rotation = Quaternion.LookRotation(a.v); }
            }
        }
    }
}
