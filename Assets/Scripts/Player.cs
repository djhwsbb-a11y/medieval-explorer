using UnityEngine;

namespace Medieval
{
    public class Player : MonoBehaviour
    {
        public Body body; public Rig rig; public Mount mount; public float heading;
        public Horse lastHorse; public Dragon lastDragon;
        public Combat combat; public float faceYaw, faceT; public Vector3 shove;
        bool shownFP; float airT, turnV; public Interact current;

        public static Player Spawn(Vector3 p)
        {
            var go = new GameObject("主角"); go.transform.position = p;
            var pl = go.AddComponent<Player>(); pl.combat = go.AddComponent<Combat>(); pl.body = new Body(go, 0.34f, 1.75f, 0.5f);
            pl.Equip();
            G.SetLayer(go.transform, G.LayerActor);
            return pl;
        }

        public static Vector2 MoveInput()
        {
            float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            var v = new Vector2(x, y); return v.sqrMagnitude > 1 ? v.normalized : v;
        }

        void Update()
        {
            if (!G.Ready) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0) return;
            Doors.Tick(dt);
            if (Resting.Tick(this, dt)) return;
            var mv = Vector2.zero;
            if (G.Playing)
            {
                G.cam.LookInput(); mv = MoveInput();
                if (Input.GetKeyDown(KeyCode.V)) G.hud.ToggleView();
                if (Input.GetKeyDown(KeyCode.Alpha1)) Whistle(false);
                if (Input.GetKeyDown(KeyCode.Alpha2)) Whistle(true);
            }
            combat.Tick(dt, ref mv);
            G.sky.skip = G.Playing && Input.GetKey(KeyCode.T);
            bool wantFP = G.cam.firstPerson && !combat.dead && G.hud.state != Hud.State.Gear; if (shownFP != wantFP) { shownFP = wantFP; rig.FirstPerson(shownFP); } bool wantView = wantFP && !mount && !body.water; if (shownView != wantView) { shownView = wantView; rig.ViewModel(wantView); }
            if (mount)
            {
                if (G.Playing && !combat.dead && Input.GetKeyDown(KeyCode.E))
                {
                    if (mount.CanDismount) { Dismount(); return; }
                    G.hud.Toast("先降落，再下龍");
                }
                mount.Ride(dt, mv);
                PoseRide(dt); current = null; return;
            }
            Walk(dt, mv);
            FindInteract();
            if (G.Playing && !combat.dead && current != null && Input.GetKeyDown(KeyCode.E)) current.act();
        }

        void FindInteract()
        {
            current = null; float best = 1e9f; var p = transform.position + Vector3.up * 0.5f;
            foreach (var i in G.interacts)
            {
                float sq = (i.pos() - p).sqrMagnitude; if (sq > i.radius*i.radius) continue; float d=Mathf.Sqrt(sq); if (d - i.priority > best) continue;
                if (i.label() == null) continue; best = d - i.priority; current = i;
            }
        }

        Vector3 runOut; public bool walkMode; // Ctrl 切換走路與跑步，Shift 仍是衝刺
        void Walk(float dt, Vector2 mv)
        {
            var f = Quaternion.Euler(0, G.cam.yaw, 0) * new Vector3(mv.x, 0, mv.y);
            bool run = Input.GetKey(KeyCode.LeftShift) && G.Playing, walk = walkMode; if (G.Playing && Input.GetKeyDown(KeyCode.LeftControl)) { walkMode = !walkMode; G.hud.Toast(walkMode ? "走路" : "跑步"); }
            float sp = body.water ? (run ? 4.4f : 2.8f) : run ? 6.2f : walk ? 1.45f : 3.65f;
            sp *= combat.SpeedK; if (combat.Strafe) sp = Mathf.Min(sp, 2.3f); if (combat.Rolling) { f = combat.RollVel; sp = 1; } else if (combat.RootMove) { f = Vector3.zero; sp = 0; }
            var target = f * sp; var h = new Vector3(body.vel.x, 0, body.vel.z); if (combat.RootMove) { runOut = combat.atkT < .02f && h.sqrMagnitude > .01f ? h : Vector3.MoveTowards(runOut, Vector3.zero, 26 * dt); h = Vector3.zero; } else runOut = Vector3.zero; bool free = !G.cam.firstPerson && body.grounded && !body.water && !combat.Strafe && !combat.Rolling;
            if (free)
            {
                // 沿著身體朝向移動：先轉身再加速，跑動中轉彎會走弧線，急回頭會先煞住
                float cur = h.magnitude, want = 0; if (f.sqrMagnitude > 0.01f)
                {
                    float df = Mathf.DeltaAngle(heading, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg), ad = Mathf.Abs(df); float rate = Mathf.Lerp(620, 250, Mathf.Clamp01(cur / 6.2f)); if (ad > 120 && cur > 3) rate = 420; turnV = Mathf.Lerp(turnV, Mathf.Clamp(df * 9, -rate, rate), 1 - Mathf.Exp(-16 * dt)); float st = turnV * dt; if(Mathf.Sign(st)!=Mathf.Sign(df))st=0;
                    if (Mathf.Abs(st) >= ad){st = df;turnV=0;} heading += st; want = sp * Mathf.Clamp(1.15f - ad / 130f, ad > 120 ? 0 : 0.25f, 1);
                }
                else turnV = 0;
                float ac = want > cur ? Mathf.Lerp(6.5f,run?8f:9f,IK.S(.3f,2.5f,cur)) : want < .1f ? Mathf.Lerp(10,16,IK.S(2,7,cur)) : 14; cur = Mathf.MoveTowards(cur, want, ac * dt); h = Quaternion.Euler(0, heading, 0) * Vector3.forward * cur;
            }
            else h = Vector3.MoveTowards(h, target, (combat.Rolling ? 90 : body.grounded ? (combat.Strafe?20:12) : body.water ? 9 : 7) * dt);
            faceT -= dt; if (faceT > 0 && !G.cam.firstPerson) { heading = Mathf.MoveTowardsAngle(heading, faceYaw, 720 * dt); }
            shove = Vector3.Lerp(shove, Vector3.zero, 1 - Mathf.Exp(-9 * dt)); body.vel.x = h.x; body.vel.z = h.z; var extra = shove; if (extra.sqrMagnitude > 0.01f && body.grounded) body.cc.Move(extra * dt);
            bool jumped = false;
            if (G.Playing && !combat.dead && !combat.Rolling && Input.GetKeyDown(KeyCode.Space) && (body.grounded || airT < 0.12f || body.water)) { body.vel.y = body.water ? 5.5f : 8.4f; body.grounded = false; body.water = false; jumped = true; airT = 1; G.sfx.Step(transform.position, body.onTerrain, .9f, .92f, true); G.sfx.Play(G.sfx.cloth, .25f); }
            bool was = body.grounded; float fall = body.vel.y; var before = transform.position;
            body.Step(dt, !jumped);
            var p = transform.position;
            bool wet = p.y < .04f && WorldMap.Height(p.x,p.z) < 0;
            if (wet && !fpWet)
            {
                // 在實際穿過水面的位置產生水冠，落差決定水花大小。
                float t = Mathf.InverseLerp(before.y, p.y, 0);
                var hit = Vector3.Lerp(before, p, t);
                hit.y = .04f;
                G.fx.Splash(hit, Mathf.Clamp(4 + Mathf.RoundToInt(-fall*.6f), 4, 15));
            }
            fpWet = wet;
            if (!was && body.grounded && fall < -9) { anim.land = Mathf.Clamp01(-fall / 16); G.sfx.Play(G.sfx.land, 0.55f); G.sfx.Step(transform.position, body.onTerrain, 1.2f, .85f, true); if (look.armor >= 2) G.sfx.Play(G.sfx.mail, .3f); if (!wet) G.fx.Dust(transform.position, 8); }
            airT = body.grounded || body.water ? 0 : airT + dt;
            var mvd = transform.position - before; mvd.y = 0; float real = mvd.magnitude / dt, sp0 = new Vector2(body.vel.x, body.vel.z).magnitude; if (sp0 > 1 && real < sp0 * 0.5f) { float k = Mathf.Lerp(1, Mathf.Max(real, 0.6f) / sp0, 1 - Mathf.Exp(-9 * dt)); body.vel.x *= k; body.vel.z *= k; }
            if (combat.Strafe && !G.cam.firstPerson) heading = Mathf.LerpAngle(heading, G.cam.yaw, 1 - Mathf.Exp(-14 * dt)); else if (combat.Rolling && !G.cam.firstPerson) { float ry = Mathf.Atan2(combat.RollDir.x, combat.RollDir.z) * Mathf.Rad2Deg ; heading = Mathf.LerpAngle(heading, ry, 1 - Mathf.Exp(-20 * dt)); }
            else if (!free && f.sqrMagnitude > 0.01f) heading = Mathf.LerpAngle(heading, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-12 * dt));
            if (G.cam.firstPerson) heading = G.cam.yaw;
            transform.rotation = Quaternion.Euler(0, heading, 0);
            Animate(dt); Tumble();
        }

        /// 翻滾與倒地時轉動整個模型
        void Tumble()
        {
            var rt = rig.root; if (combat.dead) { rt.localPosition = Vector3.zero; }
        }

        float ripT, swimT; bool fpSwim,fpWet,leftWake; bool shownView; public HumanAnim anim; public Look look; public bool drawn; public float drawnT;
        /// 依目前裝備重建外觀
        public void Equip()
        {
            Resting.End(this);
            look = Gear.Build(G.hud.save); look.hero = true; var parent = rig != null ? rig.root.parent : transform; if (rig != null) Destroy(rig.root.gameObject);
            rig = Models.Human(look).Spawn("主角模型", G.mat, transform); G.SetLayer(rig.root, G.LayerActor); anim?.Dispose(); anim = new HumanAnim(rig) { graceful = look.female, souls = true, wantTrail = true, reachLen = Models.Reach(look), leftOff = Gear.Arms[Mathf.Clamp(look.arm, 0, Gear.Arms.Length - 1)].left }; anim.handR = Models.HeroHand(rig, look, 0, G.mat); anim.handL = Models.HeroHand(rig, look, 1, G.mat); G.SetLayer(rig.root, G.LayerActor); anim.onStep = Foot; anim.weapon = look.weapon; anim.inspectModel = look.wm; shownFP = shownView = false; seq = -1; Show(drawn);
        }
        // ───── 拔刀、收刀 ─────
        public float seq = -1; public bool seqOn; float seqDur = 1; bool seqSnd; public bool DrawBusy { get { return seq >= 0 && !(seqOn && seq > .64f); } }
        /// fast：沒拔刀就攻擊時的快速拔刀
        public void Draw(bool on, bool fast = false)
        {
            on &= look.weapon != Weapon.None; bool was = drawn; if (was == on) { if (seq < 0) Show(on); return; } if (mount || body.water || combat && combat.dead) { seq = -1; anim.drawing = false; Show(on); G.sfx.Play(G.sfx.leather, .5f); return; }
            drawn = on; drawnT = 12; seq = seq >= 0 ? Mathf.Clamp01(1 - seq) : 0; seqOn = on; seqSnd = false; seqDur = on ? fast ? .62f : 1.40f : 2.10f; if (look.weapon == Weapon.Bow) seqDur = on ? fast ? .39f : .93f : 1.16f;
            else if (look.weapon != Weapon.Sword && look.weapon != Weapon.Dagger) seqDur *= .92f; anim.drawBack = look.weapon != Weapon.Sword && look.weapon != Weapon.Dagger; anim.armed = true; G.sfx.Play(look.armor >= 2 ? G.sfx.mail : G.sfx.leather, .22f);
        }
        public void EndDraw() { if (seq >= 0) { seq = -1; anim.drawing = false; Show(drawn); } }
        // 收刀的速度變化：帶回來→ 對準鞘口時放慢但不停→ 推到底→ 放鬆
        static readonly float[] Ct = { 0, .32f, .46f, .80f, 1 }, Cu = { 1, .66f, .585f, .30f, 0 }, Cv = { 0, -.75f, -.60f, -1.0f, 0 };
        static float Curve(float t) { int i = 0; while (i < 3 && t > Ct[i + 1]) i++; float h = Ct[i + 1] - Ct[i], s = Mathf.Clamp01((t - Ct[i]) / h), s2 = s * s, s3 = s2 * s; return Cu[i] * (2 * s3 - 3 * s2 + 1) + Cv[i] * h * (s3 - 2 * s2 + s) + Cu[i + 1] * (3 * s2 - 2 * s3) + Cv[i + 1] * h * (s3 - s2); }
        void DrawTick(float dt)
        {
            if (seq < 0) return; seq += dt / seqDur; if (seq >= 1) { EndDraw(); return; }
            // 收刀：對準鞘口時停一下，再慢慢推進去
            float t = seq, u = seqOn ? t : Curve(t);
            anim.drawing = true; anim.sheathing = !seqOn; anim.drawU = u;
            bool held = u > .30f;
            rig.Active("heldL", held && look.weapon == Weapon.Bow); rig.Active("heldR", held); rig.Active("stow", !held); rig.Active("shieldH", u > .42f); rig.Active("shieldB", u <= .42f);
            if (!seqSnd && (seqOn ? t > .33f : t > .52f)) { seqSnd = true; if (anim.drawBack) { G.sfx.Play(G.sfx.leather, .8f, .85f); G.sfx.Play(G.sfx.cloth, .5f); } else { G.sfx.Play(seqOn ? G.sfx.draw : G.sfx.sheath, .75f, seqOn ? 1 : .80f); if (seqOn) G.sfx.Play(G.sfx.bladeRing, .16f); } }
        }
        void Show(bool on)
        {
            drawn = on && look.weapon != Weapon.None; anim.armed = drawn; bool bow = look.weapon == Weapon.Bow; rig.Active("heldR", drawn); rig.Active("heldL", drawn && bow); rig.Active("arrow", false); rig.Active("stow", !drawn); rig.Active("shieldH", drawn); rig.Active("shieldB", !drawn); drawnT = 12;
        }
        void Foot(float run)
        {
            var p = transform.position;
            if (fpWet && body.grounded)
            {
                G.sfx.Step(p, true, .5f + .3f * run, 1, true);
                leftWake = !leftWake;
                p += transform.right * (leftWake ? .14f : -.14f) + transform.forward*.16f;
                p.y = .05f;
                G.fx.Splash(p, 3 + Mathf.RoundToInt(4*run));
                return;
            }
            bool hard = !body.onTerrain || WorldMap.W1At(p.x, p.z).a > 90; G.sfx.Step(p, body.onTerrain, .50f + .34f * run, 1 + .04f * run, true); if (look.armor >= 2) G.sfx.Play(G.sfx.mail, 0.07f + 0.10f * run); else G.sfx.Play(G.sfx.leather, 0.05f + 0.06f * run); if (run > 0.5f && !hard) G.fx.Dust(p, 1);
        }
        /// 攻擊時由腳步推動身體：不穿牆、不穿過敵人
        void RootStep(Vector3 d)
        {
            if (!body.grounded || mount) return; var p = transform.position; foreach (var f in Enemies.active) { if (f.Dead || f.asleep) continue; var q = f.pos - p; if (Mathf.Abs(q.y) > 2) continue; q.y = 0; float m = f.radius + (G.cam.firstPerson ? f.beast ? .75f : 1f : .55f), l = q.magnitude; if (l < 1e-3f) continue; var n = q / l; float into = Vector3.Dot(d, n), room = Mathf.Max(0, l - m); if (into > room) d -= n * (into - room); }
            body.cc.Move(d);
            if (!body.onTerrain) return;
            // 移步跨上低階或地板時，貼地也要經過碰撞檢查。
            var t = transform.position;
            float dy = WorldMap.Height(t.x, t.z) - t.y;
            if (Mathf.Abs(dy) < .5f) body.cc.Move(Vector3.up * dy);
        }
        void Animate(float dt)
        {
            DrawTick(dt); rig.root.localPosition = Vector3.zero; rig.root.localRotation = Quaternion.identity; anim.roll = combat.Rolling ? combat.rollT : -1; anim.fp = shownFP; anim.lookPitch = combat.Aiming ? Mathf.Clamp(G.cam.pitch, -50, 50) : Mathf.Clamp(G.cam.pitch * 0.5f, -30, 32) * (G.cam.firstPerson ? 1 : 0.4f); anim.lookYaw = Mathf.Clamp(Mathf.DeltaAngle(heading, G.cam.yaw), -60, 60) * 0.35f;
            anim.onRoot ??= RootStep; if (rig.face) rig.face.angry = Enemies.Fight && drawn; anim.Tick(dt, combat.RootMove ? runOut : body.vel, heading, body.water ? HumanAnim.Mode.Swim : airT > 0.12f ? HumanAnim.Mode.Air : HumanAnim.Mode.Ground, body.onTerrain);
            { bool fs = body.water && G.cam.firstPerson; if (fs != fpSwim) { fpSwim = fs; if (!fs) rig.Active("shieldB", !drawn); } if (fs) rig.Active("shieldB", false); }
            if (body.water)
            {
                var travel = new Vector3(body.vel.x, 0, body.vel.z);
                float speed = travel.magnitude;
                ripT -= dt*(.4f + speed);
                if (ripT <= 0)
                {
                    ripT = .72f;
                    var wake = transform.position - travel.normalized*.24f;
                    Ripples.Add(wake, .26f + .14f*speed);
                }
                swimT -= dt*Mathf.Min(speed,3);
                if (swimT <= 0 && speed > .1f)
                {
                    swimT = 1.7f;
                    leftWake = !leftWake;
                    G.sfx.Play(G.sfx.swim, .5f);
                    var hand = transform.position + transform.forward*.48f + transform.right*(leftWake ? .32f : -.32f);
                    hand.y = .05f;
                    G.fx.Splash(hand, 4);
                }
            }
        }
        void PoseRide(float dt)
        {
            anim.rideDragon = mount is Dragon; anim.rideLean = mount is Dragon rd ? rd.Rear * 26 - rd.DiveK * 6 : 0; anim.fp = shownFP; anim.lookYaw = Mathf.Clamp(Mathf.DeltaAngle(mount.heading, G.cam.yaw), -60, 60) * 0.6f; anim.lookPitch = 0; anim.Tick(dt, mount.body.vel, mount.heading, HumanAnim.Mode.Ride, false);
        }

        public void MountUp(Mount m)
        {
            mount = m; Draw(false); m.ridden = true; m.called = false; body.cc.enabled = false; body.vel = Vector3.zero;
            transform.SetParent(m.seat, false); transform.localPosition = new Vector3(0, -0.94f, 0); transform.localRotation = Quaternion.identity; rig.root.localPosition = Vector3.zero; rig.root.localRotation = Quaternion.identity;
            if (m is Horse h) { lastHorse = h; G.hud.MountArmor(); G.sfx.Play(G.sfx.neigh, 0.5f); G.hud.Hint("騎馬：WASD 移動　Shift 奔馳　空白鍵 跳躍　E 下馬"); }
            if (m is Dragon d) { lastDragon = d; G.sfx.Play(G.sfx.dragonGrowl, 0.8f); G.hud.Hint("騎龍：空白鍵 起飛／上升　W 前進　Shift 衝刺　C 下降　左鍵 噴火　E 落地後下龍"); }
        }

        public void Dismount()
        {
            var m = mount; var p = m.DismountPos; mount = null; m.ridden = false; m.body.vel = Vector3.zero;
            transform.SetParent(null, true); body.cc.enabled = false; p.y = Mathf.Max(p.y, WorldMap.Height(p.x, p.z)); transform.position = p + Vector3.up * 0.1f; heading = m.heading; transform.rotation = Quaternion.Euler(0, heading, 0); body.cc.enabled = true; body.vel = Vector3.zero;
        }

        public void Teleport(Vector3 p)
        {
            Resting.End(this);
            p.y = Mathf.Max(p.y, Mathf.Max(0, WorldMap.Height(p.x, p.z)));
            if (mount) { mount.body.Teleport(p + Vector3.up * 0.2f); if (mount is Dragon d) d.flying = false; } else body.Teleport(p + Vector3.up * 0.2f);
            G.cam.Snap();
        }

        public void Whistle(bool dragon)
        {
            if (combat.dead) return;
            if (mount) { G.hud.Toast("已經騎在" + mount.title + "上"); return; }
            Mount best = dragon ? (Mount)lastDragon : lastHorse;
            if (!best) { float b = 1e18f; foreach (var m in G.mounts) if (dragon ? m is Dragon : m is Horse) { float d = (m.transform.position - transform.position).sqrMagnitude; if (d < b) { b = d; best = m; } } }
            if (!best) return;
            G.sfx.Play(G.sfx.whistle, 0.5f);
            var side = Quaternion.Euler(0, G.cam.yaw + 100, 0) * Vector3.forward;
            best.callTarget = transform.position + side * (dragon ? 9 : 3.2f);
            best.called = true;
            float far = (best.transform.position - transform.position).magnitude;
            if (dragon) { ((Dragon)best).CallFrom(transform.position, far); G.hud.Toast(best.title + "聽見了你的呼喚"); }
            else
            {
                if (far > 70)
                {
                    // 從看不見的後方趕來
                    var from = transform.position - Quaternion.Euler(0, G.cam.yaw, 0) * Vector3.forward * 45; from.y = WorldMap.Height(from.x, from.z);
                    if (from.y < 0.5f) from = transform.position + side * 4; best.body.Teleport(from + Vector3.up * 0.3f);
                }
                G.hud.Toast(best.title + "正在趕來");
            }
        }
    }
}
