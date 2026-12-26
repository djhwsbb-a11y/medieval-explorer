using UnityEngine;

namespace Medieval
{
    public class Horse : Mount
    {
        float speed, airT, graze, wanderT; Vector3 home, goal; Quaternion tilt = Quaternion.identity; Transform model;

        public static Horse Spawn(Vector3 p, float yaw, string title, int coat, int mane)
        {
            var go = new GameObject(title); p.y = WorldMap.Height(p.x, p.z); go.transform.position = p;
            var h = go.AddComponent<Horse>(); h.title = title; h.heading = yaw; h.home = p; h.goal = p;
            h.body = new Body(go, 0.55f, 2.0f, 0.6f) { floatDepth = 1.35f, treeRadius = 0.7f, maxSlope = 0.60f };
            h.rig = Models.Horse(coat, mane, true).Spawn(title, G.mat, go.transform); h.model = h.rig.root; Models.Barding(h.rig, false, false, false, false, false);
            var s = new GameObject("seat").transform; s.SetParent(h.rig.t["body"], false); s.localPosition = new Vector3(0, 0.46f, -0.04f); h.seat = s;
            h.wanderT = Random.Range(2, 9); G.SetLayer(go.transform, G.LayerActor); h.Register(3f);
            return h;
        }
        public override Vector3 DismountPos { get { return transform.position + Quaternion.Euler(0, heading, 0) * Vector3.left * 1.3f; } }

        Momentum motion; float lean;
        public override void Ride(float dt, Vector2 mv)
        {
            bool sprint = Input.GetKey(KeyCode.LeftShift) && G.Playing;
            bool moving=mv.sqrMagnitude>.01f, air=!body.grounded&&!body.water;
            float diff=moving?Mathf.DeltaAngle(heading,G.cam.yaw+Mathf.Atan2(mv.x,mv.y)*Mathf.Rad2Deg):0;
            float factor=Mathf.Clamp01(speed/11.5f);
            float yaw=motion.Turn(ref heading,diff,Mathf.Lerp(170,48,factor)*(air?.18f:1),dt,11);
            float want=moving?(sprint?11.5f:6f)*Mathf.Clamp01(Mathf.Cos(diff*Mathf.Deg2Rad)+.12f):0;
            if(body.water) want=Mathf.Min(want,2.6f);
            if(body.onTerrain && !air){
                var n=WorldMap.Normal(transform.position.x,transform.position.z);
                want*=1+Mathf.Clamp(Vector3.Dot(n,Quaternion.Euler(0,heading,0)*Vector3.forward)*.65f,-.28f,.04f);
            }
            if(!air) speed=motion.Speed(speed,want,5.4f,Mathf.Abs(diff)>75?10:7.8f,dt);
            lean=Mathf.Lerp(lean,Mathf.Clamp(-yaw*factor*.12f,-8,8),1-Mathf.Exp(-6*dt));
            bool jump = G.Playing && Input.GetKeyDown(KeyCode.Space) && (body.grounded || airT < 0.15f) && !body.water;
            Go(dt, jump);
        }

        void Go(float dt, bool jump)
        {
            var f = Quaternion.Euler(0, heading, 0) * Vector3.forward; var before = transform.position;
            body.vel.x = f.x * speed; body.vel.z = f.z * speed;
            if (jump) { body.vel.y = 9.6f; body.grounded = false; airT = 1; }
            bool was = body.grounded; float fall = body.vel.y;
            body.Step(dt, !jump);
            if (!was && body.grounded && fall < -6) { G.sfx.At(G.sfx.land, transform.position, 1, .85f, 40); G.sfx.Hoof(transform.position, body.onTerrain, 1, ridden); G.fx.Dust(transform.position, 10); }
            airT = body.grounded || body.water ? 0 : airT + dt;
            var mvd = transform.position - before; mvd.y = 0; float real = mvd.magnitude / dt; if (real < speed * 0.5f) speed = Mathf.Lerp(speed, real, 1 - Mathf.Exp(-6 * dt));
            var n = body.onTerrain && !body.water ? WorldMap.Normal(transform.position.x, transform.position.z) : Vector3.up;
            tilt = Quaternion.Slerp(tilt, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, 0.62f)), 1 - Mathf.Exp(-7 * dt));
            transform.rotation = Quaternion.Euler(0, heading, 0); if(!ridden) lean=Mathf.MoveTowards(lean,0,dt*30); model.rotation = tilt * transform.rotation * Quaternion.Euler(0,0,lean);
            Animate(dt);
        }

        /// 只有你最近騎的那匹馬會穿上馬鎧
        public void Armor() { var s = G.hud.save; bool on = G.player.lastHorse == this; Models.Barding(rig, on && s.hbH, on && s.hbN, on && s.hbC, on && s.hbF, on && s.hbR); }
        float snT = 5; QuadAnim q; float airK, turnV, lastH;
        void Animate(float dt)
        {
            if (q == null) { q = new QuadAnim(rig, 0.17f); q.onStep = Hoof; }
            airK = Mathf.MoveTowards(airK, airT > 0.1f ? 1 : 0, dt * 5); q.air = airK; q.Tick(dt, speed, heading, body.onTerrain && !body.water, 0.025f + 0.02f * Mathf.Clamp01(speed / 15)); float t = Time.time + home.x, w = Mathf.Clamp01(speed / 2), idle = 1 - w, gk = q.galK;
            turnV = Mathf.Lerp(turnV, Mathf.DeltaAngle(lastH, heading) / Mathf.Max(dt, 0.001f), 1 - Mathf.Exp(-6 * dt)); lastH = heading; float g = graze * idle;
            // 慢步每步點頭，奔馳時頭頸與背部反向
            float nod = q.Sin(2, 0.6f) * 2.6f * w * (1 - gk) + q.Sin(1, 2.2f) * 7.5f * gk; float look = Mathf.Sin(t * 0.37f) * Mathf.Sin(t * 0.21f) * 26 * idle * (1 - g);
            float nk = q.neckS.To(74 * g + nod + 9 * gk + 4 * w - 3 * idle - body.vel.y * 1.2f * airK, 1.5f, 0.75f, dt), ny = q.neckY.To(look + Mathf.Clamp(turnV * 0.11f, -20, 20), 1.3f, 0.7f, dt);
            rig.RotK("neck", 34, nk, ny * 0.6f, -ny * 0.12f); rig.RotK("head", 26, 14 * g - nod * 0.7f + 7 * gk - 3 * idle + Mathf.Sin(t * 5.2f) * 2.4f * g, ny * 0.5f, Mathf.Sin(t * 0.5f) * 3 * idle);
            // 尾巴帶慣性，偶爾甩一下
            float sw = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 0.55f)), 6) * Mathf.Sin(t * 5.5f) * 34 * idle; float tx = q.tail1.To(4 + 13 * w + 30 * gk + q.Sin(1) * 7 * gk, 1.3f, 0.45f, dt), tz = q.tailY.To(sw - turnV * 0.10f + q.Sin(1) * 5 * w, 1.4f, 0.4f, dt), t2 = q.tail2.To(-2 + 12 * gk + q.Sin(1, -1) * 9 * gk, 1.6f, 0.4f, dt);
            rig.RotK("tail", 40, tx, 0, tz); rig.RotK("tail2", 40, t2, 0, tz * 0.7f); rig.RotK("tail3", 40, t2 * 0.8f, 0, tz * 0.6f); rig.Flush(dt);
        }
        /// 沒有玩家控制的馬（旅人、騎士、商隊）：點頭、甩尾、呼吸，並把四條腿的姿勢真正套上去
        public static void Life(Rig rig, QuadAnim q, float dt, float speed, float heading, float seed)
        {
            float t = Time.time + seed, w = Mathf.Clamp01(speed / 1.2f), idle = 1 - w, gk = q.galK, nod = q.Sin(2, .6f) * 3.2f * w * (1 - gk) + q.Sin(1, 2.2f) * 7.5f * gk, look = Mathf.Sin(t * .37f) * Mathf.Sin(t * .21f) * 22 * idle, nk = q.neckS.To(nod + 9 * gk + 5 * w - 2 * idle, 1.5f, .75f, dt), ny = q.neckY.To(look, 1.3f, .7f, dt);
            rig.RotK("neck", 34, nk, ny * .6f, -ny * .12f); rig.RotK("head", 26, -nod * .7f + 7 * gk - 3 * idle, ny * .5f, Mathf.Sin(t * .5f) * 3 * idle); float sw = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * .55f)), 6) * Mathf.Sin(t * 5.5f) * 34; float tx = q.tail1.To(4 + 13 * w + 30 * gk + q.Sin(1) * 7 * gk, 1.3f, .45f, dt), tz = q.tailY.To(sw * idle + q.Sin(1) * 6 * w, 1.4f, .4f, dt), t2 = q.tail2.To(-2 + 12 * gk + q.Sin(1, -1) * 9 * gk, 1.6f, .4f, dt);
            rig.RotK("tail", 40, tx, 0, tz); rig.RotK("tail2", 40, t2, 0, tz * .7f); rig.RotK("tail3", 40, t2 * .8f, 0, tz * .6f); rig.Flush(dt);
        }
        void Hoof()
        {
            var p = transform.position; bool shallow = p.y < 0.1f && body.onTerrain; float gk = q.galK;
            if (body.water || shallow) { if (Random.value < 0.6f) G.fx.Splash(new Vector3(p.x, 0.06f, p.z), 6); G.sfx.Hoof(p, body.onTerrain, .8f, ridden); return; }
            if (gk > 0.5f) G.fx.Dust(p - transform.forward * 0.7f, 2); G.sfx.Hoof(p, body.onTerrain, .55f + .35f * gk, ridden); if (ridden) { G.sfx.Play(G.sfx.leather, .10f + .08f * gk, .85f); if (G.hud.save.hbC || G.hud.save.hbR) G.sfx.Play(G.sfx.mail, .06f + .10f * gk, .8f); }
        }

        public override void Idle(float dt)
        {
            float far = (transform.position - G.cam.focus).sqrMagnitude; snT -= dt; if (snT < 0) { snT = Random.Range(9f, 26f); if (far < 30 * 30) G.sfx.At(Random.value < .82f ? G.sfx.snort : G.sfx.neigh, transform.position + Vector3.up * 1.8f, .7f, 1, 34); } if (far > 260 * 260 && !called) return;
            Vector3 tgt = goal; float sp = 1.6f;
            if (called) { tgt = callTarget; float d0 = (tgt - transform.position).magnitude; sp = d0 > 14 ? 15 : 6; if (d0 < 1.6f) { called = false; goal = home = transform.position; wanderT = 12; } }
            else
            {
                wanderT -= dt;
                if (wanderT < 0) { wanderT = Random.Range(6, 16); if (Random.value < 0.55f) { var o = Random.insideUnitCircle * 7; var q = home + new Vector3(o.x, 0, o.y); if (WorldMap.Height(q.x, q.z) > 1 && !Physics.CheckSphere(q + Vector3.up * 1.5f, 1.2f, 1)) goal = q; } }
            }
            var dv = tgt - transform.position; dv.y = 0; float want = 0;
            if (dv.magnitude > 1.1f) { float a = Mathf.Atan2(dv.x, dv.z) * Mathf.Rad2Deg; heading = Mathf.MoveTowardsAngle(heading, a, 170 * dt); want = sp * Mathf.Clamp01(Mathf.Cos(Mathf.DeltaAngle(heading, a) * Mathf.Deg2Rad)); }
            speed = Mathf.MoveTowards(speed, want, 10 * dt);
            graze = Mathf.MoveTowards(graze, !called && want < 0.1f && Mathf.Repeat(Time.time * 0.07f + home.x, 1) < 0.55f ? 1 : 0, dt * 0.7f);
            Go(dt, false);
        }
    }
}
