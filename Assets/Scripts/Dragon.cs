using UnityEngine;

namespace Medieval
{
    public class Dragon : Mount
    {
        public bool flying; public float speed; float flap, bank, pitchV, fold = 1, vy, callT; Vector3 dir = Vector3.forward; Quaternion tilt = Quaternion.identity;
        float[] neckY = new float[Models.NeckN], tailY = new float[Models.TailN], tailX = new float[Models.TailN]; float lastHead, jaw; public float Bank { get { return bank; } } float roarT = 20; Transform mouth; ParticleSystem fire; Lamps.Lamp fireLamp; float fireK; float amp = 1;
        public float Altitude { get { return transform.position.y - Mathf.Max(0, WorldMap.Height(transform.position.x, transform.position.z)); } }

        public static Dragon Spawn(Vector3 p, float yaw, string title, int main, int belly, int wing, int horn)
        {
            var go = new GameObject(title); p.y = Mathf.Max(p.y, WorldMap.Height(p.x, p.z)); go.transform.position = p;
            var d = go.AddComponent<Dragon>(); d.title = title; d.heading = yaw; d.lastHead = yaw; d.home = p.x * 0.37f; d.wingCol = wing;
            d.body = new Body(go, 1.25f, 3.4f, 1.0f) { floatDepth = 2.6f, trees = false, maxSlope = 0.45f };
            d.rig = Models.Dragon(main, belly, wing, horn).Spawn(title, G.mat, go.transform);
            var s = new GameObject("seat").transform; s.SetParent(d.rig.t["body"], false); s.localPosition = new Vector3(0, 1.58f, 0.78f); d.seat = s;
            d.mouth = new GameObject("mouth").transform; d.mouth.SetParent(d.rig.t["head"], false); d.mouth.localPosition = new Vector3(0, -0.12f, 1.85f);
            d.fire = G.fx.MakeFire(d.mouth); d.fireLamp = G.lamps.Add(p, 30, new Color(1.9f, 0.95f, 0.35f), true); d.fireLamp.follow = d.mouth; d.fireLamp.power = 0;
            G.SetLayer(go.transform, G.LayerActor); d.Armor(); d.Register(7.5f); d.transform.rotation = Quaternion.Euler(0, yaw, 0); d.Pose(0.016f, Vector3.zero);
            return d;
        }
        /// 龍鎧：頭、頸、胸可以分開穿脫
        public void Armor() { var s = G.hud.save; rig.Active("armH", s.dragH); rig.Active("armC", s.dragC); rig.Active("armB", s.dragB); rig.Active("armT", s.dragT); rig.Active("armW", s.dragW); rig.Active("armL", s.dragL); for (int i = 0; i < Models.NeckN; i++) rig.Active("armN" + i, s.dragN); }
        public override Vector3 DismountPos { get { return transform.position + Quaternion.Euler(0, heading, 0) * new Vector3(-3.4f, 0, 0.5f); } }
        public override bool CanDismount { get { return !flying || Altitude < 2.2f; } }

        public void CallFrom(Vector3 pl, float far)
        {
            if (far > 160) { var f = Quaternion.Euler(0, G.cam.yaw + 160, 0) * Vector3.forward; body.Teleport(new Vector3(pl.x, Mathf.Max(pl.y, WorldMap.Height(pl.x, pl.z)) + 55, pl.z) + f * 130); }
            if (!flying) TakeOff(); flying = true; callT = 0; stuck = 0; G.sfx.At(G.sfx.roar, transform.position, 1, 1, 420);
        }

        Vector3 aimDir;
        /// 龍火朝準心所指的地方噴，限制在龍頭轉得到的角度內
        Vector3 AimDir()
        {
            var c = G.cam.cam.transform; float best = 110; for (float t = 8; t < 110; t += 2) { var q = c.position + c.forward * t; if (q.y < Mathf.Max(0, WorldMap.Height(q.x, q.z))) { best = t; break; } }
            var d = (c.position + c.forward * best - mouth.position).normalized; return Vector3.RotateTowards(Quaternion.Euler(0, heading, 0) * Vector3.forward, d, 80 * Mathf.Deg2Rad, 0);
        }
        void Fire(bool on, float dt)
        {
            if (on && ridden) { aimDir = AimDir(); Enemies.Flame(mouth.position, aimDir, dt); }
            fireK = Mathf.MoveTowards(fireK, on ? 1 : 0, dt * 6); var em = fire.emission; em.enabled = on; fireLamp.power = fireK; jaw = Mathf.MoveTowards(jaw, on ? 32 : 0, dt * 190);
            G.sfx.fireVol = ridden ? fireK : G.sfx.fireVol; if (on) G.cam.shake = Mathf.Max(G.cam.shake, 0.35f);
        }

        public override void Ride(float dt, Vector2 mv)
        {
            Fire(G.Playing && Input.GetMouseButton(0), dt);
            bool up = G.Playing && Input.GetKey(KeyCode.Space), down = G.Playing && (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl)), boost = G.Playing && Input.GetKey(KeyCode.LeftShift);
            if (!flying) { if (up) TakeOff(); else { Ground(dt, mv, boost); return; } }
            Fly(dt, mv, up, down, boost);
        }

        float noLand, stuck; void TakeOff() { noLand = 1.6f; flying = true; body.vel.y = 12; vy = 12; flap = 0; G.sfx.At(G.sfx.flap, transform.position, 1, .85f, 90); if (ridden) G.sfx.Play(G.sfx.dragonGrowl, .5f, .9f); G.fx.Dust(transform.position, 26); G.cam.shake = 0.6f; }

        Momentum motion;
        void Ground(float dt, Vector2 mv, bool run)
        {
            float want = 0;
            if (mv.sqrMagnitude > 0.01f) { float a = G.cam.yaw + Mathf.Atan2(mv.x, mv.y) * Mathf.Rad2Deg; float df = Mathf.DeltaAngle(heading, a); heading += Mathf.Clamp(df, -95 * dt, 95 * dt); want = (run ? 7f : 3.8f) * Mathf.Clamp01(Mathf.Cos(df * Mathf.Deg2Rad) + 0.2f); }
            speed = motion.Speed(speed,want,3.8f,6f,dt); GroundMove(dt);
        }
        void GroundMove(float dt)
        {
            if (flying) { FlyMove(dt, heading, 0, 14, false); return; }
            var f = Quaternion.Euler(0, heading, 0) * Vector3.forward; body.vel.x = f.x * speed; body.vel.z = f.z * speed; body.Step(dt, true);
            if (!body.grounded && !body.water && Altitude > 6) { flying = true; vy = body.vel.y; }
            var n = body.onTerrain && !body.water ? WorldMap.Normal(transform.position.x, transform.position.z) : Vector3.up; tilt = Quaternion.Slerp(tilt, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, 0.8f)), 1 - Mathf.Exp(-5 * dt));
            transform.rotation = Quaternion.Euler(0, heading, 0); att = attS.To(0, 1.25f, .92f, dt); rise = sink = hover = 0; Balance(tilt * Quaternion.Euler(-att, heading, 0)); dir = f; bank = Mathf.Lerp(bank, 0, 1 - Mathf.Exp(-5 * dt)); pitchV = Mathf.Lerp(pitchV, 0, 1 - Mathf.Exp(-5 * dt));
            Pose(dt, body.vel);
        }

        void Fly(float dt, Vector2 mv, bool up, bool down, bool boost)
        {
            float yawT = heading, pitchT = 0, want = 0;
            if (mv.y > 0.1f) { yawT = G.cam.yaw + mv.x * 38; pitchT = -(G.cam.pitch - 9); want = boost ? 78 : 40; }
            else if (Mathf.Abs(mv.x) > 0.1f) { yawT = heading + mv.x * 45; want = 17; }
            else if (mv.y < -0.1f) want = 0;
            else want = Mathf.Max(0, speed - 7 * dt * 10) * 0 + Mathf.Min(speed, 14); // 放開時滑翔減速
            pitchT = Mathf.Clamp(pitchT, -62, 52);
            // 俯衝加速、爬升減速
            if (mv.y > 0.1f) want *= 1 + Mathf.Clamp(-pitchT / 62f, -0.35f, 0.5f);
            speed = Mathf.MoveTowards(speed, want, (mv.y < -0.1f ? 34 : want > speed ? 20 : 11) * dt);
            FlyMove(dt, yawT, pitchT, (up ? 15 : 0) - (down ? 17 : 0), down || mv.sqrMagnitude < 0.01f);
        }

        void FlyMove(float dt, float yawT, float pitchT, float lift, bool mayLand)
        {
            float df = Mathf.DeltaAngle(heading, yawT); float rate = Mathf.Lerp(105, 62, Mathf.Clamp01(speed / 60)); float turn = Mathf.Clamp(df * 2.2f, -rate, rate); heading += turn * dt;
            bank = Mathf.Lerp(bank, -turn * Mathf.Lerp(0.18f, 0.72f, Mathf.Clamp01(speed / 40)), 1 - Mathf.Exp(-4 * dt)); pitchV = Mathf.Lerp(pitchV, pitchT, 1 - Mathf.Exp(-3.2f * dt));
            dir = Quaternion.Euler(-pitchV, heading, 0) * Vector3.forward; vy = Mathf.Lerp(vy, lift, 1 - Mathf.Exp(-3 * dt));
            body.vel = dir * speed + Vector3.up * vy; var before = transform.position;
            body.cc.Move(body.vel * dt); var p = transform.position; float real = (p - before).magnitude / dt; if (speed > 6 && real < speed * 0.4f) speed = Mathf.Lerp(speed, real, 1 - Mathf.Exp(-8 * dt));
            float terrain = WorldMap.Height(p.x, p.z);
            float g = Mathf.Max(terrain, -1.0f);
            // 高速下降可能在一幀內碰到河床。掠水高度以下的接觸不能當成可降落的橋面。
            bool floor = body.cc.isGrounded && p.y > g;
            noLand -= dt; if (noLand > 0 && (p.y < g + 0.05f || floor)) { if (p.y < g) body.cc.Move(new Vector3(0, g - p.y, 0)); vy = Mathf.Max(vy, 9); }
            else if (p.y < g + 0.05f || floor)
            {
                if (p.y < g) body.cc.Move(new Vector3(0, g - p.y, 0));
                if (terrain < -1.5f && !floor) { if (Random.value < dt * 14) G.fx.Splash(new Vector3(p.x, 0.1f, p.z), 12); vy = Mathf.Max(vy, 2); pitchV = Mathf.Max(pitchV, 0); }
                else if (mayLand || speed < 9) { flying = false; body.vel.y = 0; body.grounded = true; vy = 0; speed = Mathf.Min(speed, 12); G.sfx.At(G.sfx.dragonLand, transform.position, 1, 1, 140); G.fx.Dust(p, 30); G.cam.shake = 0.8f; }
                else { pitchV = Mathf.Max(pitchV, 4); vy = Mathf.Max(vy, 1.5f); }
            }
            Wake(dt, p);
            transform.rotation = Quaternion.Euler(0, heading, 0); tilt = Quaternion.identity; Attitude(dt); Balance(Quaternion.Euler(-att, heading, bank));
            Pose(dt, body.vel);
        }

        // 身體姿態：原地上升時上半身後仰、靠後腿與尾巴垂下平衡；前進爬升整條身體順著航線上揚；俯衝機頭朝下；下降與煞車時微微後仰張翼
        Spring attS; float att, rise, sink, hover, pull, lastPitch, snapT;
        public float Rear { get { return rise; } } public float DiveK { get; private set; } public float Beat { get; private set; } public float Load { get { return Mathf.Max(pull, airBrake * .7f); } }
        void Attitude(float dt)
        {
            float E(float k) => 1 - Mathf.Exp(-k * dt);
            hover = Mathf.Lerp(hover, 1 - IK.S(7, 27, speed), E(4)); rise = Mathf.Lerp(rise, IK.S(1.5f, 12, vy) * hover, E(4.5f)); sink = Mathf.Lerp(sink, IK.S(1.5f, 13, -vy) * hover, E(3.5f));
            float rate = (pitchV - lastPitch) / Mathf.Max(dt, .001f); lastPitch = pitchV; pull = Mathf.Lerp(pull, IK.S(10, 46, rate) * IK.S(24, 58, speed), E(5));
            float want = pitchV * .92f + hover * 5 + rise * 31 + sink * 8 + approach * 15 + Mathf.Max(0, airBrake - approach) * 13 + (1 - hover) * Mathf.Clamp(vy, -12, 12) * .9f;
            att = attS.To(Mathf.Clamp(want, -64, 56), 1.05f + .35f * DiveK, .74f, dt);
        }
        // 以胸腹為支點傾斜；貼近地面時改由後腳撐著，避免後腿插進地裡
        void Balance(Quaternion r)
        {
            const float mid = 2.3f; float low = 1 - IK.S(.4f, 5.5f, flying ? Altitude : 0); var c = Vector3.up * mid;
            var air = c - r * c + Vector3.up * (Mathf.Sin(Mathf.Max(0, att) * Mathf.Deg2Rad) * 1.9f * low); rig.root.rotation = r;
            rootOff = Vector3.Lerp(rootOff, flying ? air : Vector3.up * (Mathf.Sin(Mathf.Max(0, att) * Mathf.Deg2Rad) * 1.6f), 1 - Mathf.Exp(-16 * Time.deltaTime)); rig.root.position = transform.position + rootOff;
        }
        Vector3 rootOff;
        static readonly float[] NeckLevel = { -.12f, .08f, .28f, .38f, .38f }, NeckDive = { 3, 1, 0, -1, -2 }, TailRise = { -10, -7, -4, -1, 2, 4, 5, 5 }, TailSink = { 5, 4, 2, 1, 0, -1, -2, -3 };

        /// 低空掠過水面：翅膀風壓在水上拉出兩道水痕與水霧
        float wakeT; void Wake(float dt, Vector3 p)
        {
            if (p.y > 15 || WorldMap.Height(p.x, p.z) > -.3f || (p - G.cam.focus).sqrMagnitude > 150 * 150) return; float k = Mathf.Clamp01(1.25f - p.y / 13) * Mathf.Clamp01(speed / 18); if (k < .05f) return; wakeT -= dt * Mathf.Clamp(speed / 14, .6f, 4); if (wakeT > 0) return; wakeT = .10f; var f = Quaternion.Euler(0, heading, 0) * Vector3.forward; var rt = new Vector3(f.z, 0, -f.x); side ^= 1;
            var w = new Vector3(p.x, .05f, p.z) - f * 2 + rt * ((side == 0 ? -1 : 1) * Mathf.Lerp(1.6f, 4.8f, Random.value)); Ripples.Add(w, .5f + 1.1f * k); G.fx.Spray(w, body.vel, .5f + 1.1f * k); if (p.y < 5) G.fx.Splash(new Vector3(p.x, .05f, p.z) - f, 8);
        }
        int side; QuadAnim q; Spring heave, neckP, twist; Vector3 lastV; float glide;
        internal static readonly string[] NeckNames={"neck0","neck1","neck2","neck3","neck4"};
        internal static readonly string[] TailNames={"tail0","tail1","tail2","tail3","tail4","tail5","tail6","tail7"};
        static readonly float[] highGround={-38,-22,-5,18,24}, highAir={-15,-7,2,7,10},
            lowGround={-13,-7,1,7,9}, lowAir={-2,-1,1,2,3};
        static readonly string[] Thigh={"upFL","upFR","upBL","upBR"}, Shin={"loFL","loFR","loBL","loBR"}, Paw={"ftFL","ftFR","ftBL","ftBR"};
        float approach, airBrake, yawRate, acceleration, headLow, springLoad, prevLift;
        bool wasAir;
        Spring touchdown;
        readonly float[] neckPitch=new float[Models.NeckN];
        // Use only the visual skeleton for flight dynamics. The mount controller
        // owns velocity, collision and rider steering.
        void Pose(float dt, Vector3 v)
        {
            if (q == null) { q = new QuadAnim(rig, 0.4f); q.liftK = 0.85f; q.onStep = () => { if (flying) return; G.sfx.At(G.sfx.dragonStep, transform.position, ridden ? .8f : .9f, 1, 60); G.fx.Dust(transform.position, 4); if (ridden) G.cam.shake = Mathf.Max(G.cam.shake, 0.12f); }; }
            float t=Time.time+home;
            dt=Mathf.Clamp(dt,.001f,.1f);
            float Ease(float k)=>1-Mathf.Exp(-dt*k);
            float dz=Vector3.Dot(v-lastV,transform.forward)/dt;
            acceleration=Mathf.Lerp(acceleration,Mathf.Clamp(dz,-36,26),Ease(6));
            yawRate=Mathf.Lerp(yawRate,Mathf.Clamp(Mathf.DeltaAngle(lastHead,heading)/dt,-110,110),Ease(7));
            lastV=v;lastHead=heading;
            float cruise=IK.S(12,68,speed), slow=1-IK.S(3,32,speed);
            float climb=IK.S(-2,22,v.y), dive=IK.S(10,35,-pitchV)*IK.S(20,57,speed);
            float landing=0;
            if(flying&&v.y<-.25f&&speed<36){
                float reach=Mathf.Clamp(4-v.y*.57f,5,18);
                float gap=Altitude;
                if(Physics.Raycast(transform.position+Vector3.up*.5f,Vector3.down,out var hit,reach+.5f,1,QueryTriggerInteraction.Ignore))
                    gap=Mathf.Min(gap,hit.distance-.5f);
                landing=1-IK.S(1,reach,gap);
            }
            DiveK=Mathf.Lerp(DiveK,flying?dive:0,Ease(5));
            approach=Mathf.Lerp(approach,landing,Ease(11));
            airBrake=Mathf.Lerp(airBrake,flying?Mathf.Max(approach,IK.S(9,31,-acceleration)):0,Ease(6));
            // 俯衝拉起或張翼煞車，翼膜瞬間吃滿風
            snapT-=dt; if(flying&&snapT<0&&(pull>.45f||airBrake>.55f&&speed>14)){snapT=2.2f;if(ridden)G.sfx.Play(G.sfx.wingSnap,.55f+.4f*Mathf.Max(pull,airBrake));else G.sfx.At(G.sfx.wingSnap,transform.position,.7f,1,110);}
            if(!flying)pull=0;
            float descend=IK.S(3,13,-v.y)*(1-hover)*(1-DiveK);
            if(wasAir&&!flying)touchdown.v=-Mathf.Clamp(-prevLift*.23f,.55f,3.9f);
            float compression=Mathf.Clamp(-touchdown.To(0,2.7f,.65f,dt),-.028f,.125f);
            prevLift=v.y;wasAir=flying;
            fold=Mathf.MoveTowards(fold,flying?0:1,dt*(flying?1.65f:2.9f));
            float f=Mathf.SmoothStep(0,1,fold),air=1-f;
            q.tuck=air*(1-approach*.96f)*(1-.46f*rise-.26f*hover*(1-rise))*(1+.10f*DiveK);
            q.Tick(dt,flying?0:speed,heading,body.onTerrain&&!flying,.05f+compression*.42f);
            float walk=Mathf.Clamp01(speed/4)*f;
            float br=Mathf.Sin(t*1.25f);
            // Aim for an efficient coast on the level, beat harder against gravity.
            float coast=IK.S(.24f,.65f,Mathf.Sin(t*.82f))*IK.S(22,40,speed)*(1-IK.S(.16f,.57f,climb));
            float effort=Mathf.Clamp(.51f+climb*.38f+slow*.42f+.16f*airBrake-.34f*sink+.10f*rise,0,1.08f);
            glide=Mathf.Lerp(glide,Mathf.Max(Mathf.Max(dive,coast),descend*.92f)*(1-airBrake),Ease(2.8f));
            amp=Mathf.Lerp(amp,effort*(1-.94f*glide),Ease(3.8f));
            float old=flap;
            flap+=dt*(3.86f+climb*1.12f+slow*1.02f-glide*.85f+rise*.75f-sink*.95f);
            float angle=flap-.157f*Mathf.Sin(flap);
            float sh=Mathf.Cos(angle);
            float dnK=Mathf.Max(0,Mathf.Sin(angle)), upK=Mathf.Max(0,-Mathf.Sin(angle));
            float stroke=amp*air; Beat=(dnK-.35f*upK)*stroke;
            float tipClearance=flying?IK.S(.2f,5f,Altitude)*(1-approach):0;
            if(sh<0)sh*=Mathf.Lerp(.38f,1,tipClearance);
            if (air>.5f && amp>.25f && Mathf.Floor((old-1.35f)/6.2832f)!=Mathf.Floor((flap-1.35f)/6.2832f)){
                if(ridden)G.sfx.Play(G.sfx.flap,.75f*amp);
                else G.sfx.At(G.sfx.flap,transform.position,amp*.45f,1,120);
                if(Altitude<7)G.fx.Dust(new Vector3(transform.position.x,WorldMap.Height(transform.position.x,transform.position.z),transform.position.z),8);
            }
            float tw=twist.To((dnK*13-upK*15)*stroke+airBrake*7+sink*5+pull*6,3.6f,.78f,dt);
            float sweep=cruise*16+DiveK*31-11*airBrake+(.5f-sh)*2*glide+rise*(upK*8-dnK*15)*amp-pull*12-sink*5;
            float tucked=Mathf.Max(wingFold,.34f*DiveK*(1-pull));
            if(wl==null){wl=new WingMesh(rig,-1,wingCol);wr=new WingMesh(rig,1,wingCol);}
            wingFold=Mathf.MoveTowards(wingFold,flying?0:1,dt*(flying?2.35f:.94f));
            float flex=upK*stroke;
            springLoad=Mathf.Lerp(springLoad,(dnK*1.18f-upK*.42f)*stroke+.48f*glide*(1-.6f*DiveK)+.34f*airBrake+.55f*sink+1.1f*pull,Ease(9));
            for(int i=0;i<2;i++){
                int side=i==0?-1:1;
                float bankBias=Mathf.Clamp(bank*side*.16f,-8,8)*air;
                float gl=glide*(Mathf.Sin(t*1.7f+i*.33f)*1.25f+.65f*Mathf.Sin(t*3.2f));
                WingMesh.Pose(rig,side,9+sh*(43+12*rise-9*sink)*amp+gl+bankBias+airBrake*11+sink*9+pull*14+descend*5-DiveK*7,tw-bankBias*.49f,
                    sweep+(upK*11-dnK*6)*stroke-bankBias*.53f,tucked,flex,br*1.35f);
                var wing=i==0?wl:wr;
                wing.slack=Mathf.Clamp01(wingFold+flex*.32f);
                wing.billow=(springLoad+.19f)*(1-wingFold)*(1+bankBias*.025f);
            }
            float hv=heave.To((dnK*.285f-upK*.19f)*stroke*(1+.85f*rise),2.15f,.76f,dt);
            if(air>.001f){
                float pitch=(-dnK*2.7f+upK*2.1f)*stroke*(1+.7f*rise)-airBrake*5.6f-acceleration*.045f*air;
                rig.Off("body",.012f*br,hv+q.bobOut*f+br*.015f,0);
                rig.RotK("body",19,pitch,-yawRate*.026f*air,bank*-.06f*air);
                for(int i=0;i<4;i++){
                    bool rear=i>=2;int side=(i&1)==0?-1:1;
                    float swing=Mathf.Sin(angle-(rear?1.1f:.48f)+side*.12f)*stroke;
                    float press=(rear?10:6)*q.tuck*cruise;
                    float reach=approach*air;
                    rig.TrimJoint(Thigh[i],press+3*swing*(1+rise)+(rear?6*DiveK-4*rise:9*rise)-(rear?12:17)*reach,side*2*q.tuck,side*(4*reach-4*q.tuck));
                    rig.TrimJoint(Shin[i],-press*.72f+(rear?9*rise-6*DiveK:15*rise)-(rear?5:3)*swing+reach*(rear?7:11),0,0);
                    rig.TrimJoint(Paw[i],-press*.36f+(rear?10*rise:0)+3*swing-11*reach,side*3*reach,0);
                }
            }
            float look=ridden?Mathf.Clamp(Mathf.DeltaAngle(heading,G.cam.yaw),-69,69):Mathf.Sin(t*.33f)*24+Mathf.Sin(t*.19f)*14;
            headLow=Mathf.Lerp(headLow,ridden&&G.cam.firstPerson?1:0,Ease(7));
            float np=neckP.To(-hv*11-acceleration*.072f+compression*27,1.82f,.77f,dt);
            float nod=0;
            for(int i=0;i<Models.NeckN;i++){
                float j=i*.25f;
                float yawTarget=(look*(.55f+.45f*f)/Models.NeckN+yawRate*.032f*air)*(.74f+.46f*j);
                neckY[i]=Mathf.Lerp(neckY[i],yawTarget,Ease(5+i*.86f));
                float stance=Mathf.Lerp(highGround[i],lowGround[i],headLow)+walk*(8-i*3);
                float soar=Mathf.Lerp(Mathf.Lerp(highAir[i],lowAir[i],headLow),NeckDive[i],DiveK)+NeckLevel[i]*Mathf.Max(0,att)*Mathf.Lerp(.42f,.80f,hover)*(1-.35f*headLow);
                float ripple=Mathf.Sin(t*1.15f-i*.52f)*1.1f+Mathf.Sin(angle-i*.44f-.45f)*stroke*1.45f;
                float delta=ripple+np*(.51f-j*.7f)+q.Sin(2,-i*.5f)*1.8f*walk;
                neckPitch[i]=Mathf.Lerp(neckPitch[i],delta,Ease(8-i*.56f));
                nod+=neckPitch[i];
                rig.RotK(NeckNames[i],19,Mathf.Lerp(soar,stance,f)+neckPitch[i],neckY[i],-neckY[i]*.11f);
            }
            rig.RotK("head",20,Mathf.Lerp(6+pitchV*.20f+att*.10f*hover+7*sink-5*DiveK,20-walk*6,f)-jaw*.31f-.71f*nod,neckY[4]*1.08f,-bank*.38f*air);
            rig.RotK("jaw",21,1.6f+jaw+Mathf.Max(0,br)*1.85f+2.2f*climb*stroke);
            for(int i=0;i<Models.TailN;i++){
                float u=i/7f;
                float wave=Mathf.Sin(t*(.95f+air*.56f)-i*.62f)*(1.7f+3*f)*(.62f+.62f*u)*(1-.65f*DiveK)+q.Sin(1,-i*.5f)*3.5f*walk;
                float bend=-yawRate*.052f*(.96f-.46f*u);
                float x=Mathf.Lerp(-hv*6+Mathf.Sin(flap-.55f*i-.6f)*2.65f*amp-pitchV*.034f-airBrake*1.5f+TailRise[i]*rise+TailSink[i]*sink-pull*(3-3*u),i==0?-13:i<3?-3:4.5f,f);
                float y=wave+bend;
                if(i>0){x=Mathf.Lerp(x,tailX[i-1],.21f*air);y=Mathf.Lerp(y,tailY[i-1],.42f);}
                tailX[i]=Mathf.Lerp(tailX[i],x,Ease(9-u*4));
                tailY[i]=Mathf.Lerp(tailY[i],y,Ease(8-u*4));
                rig.RotK(TailNames[i],21,tailX[i],tailY[i],bank*air*(.05f-.07f*u));
            }
            rig.Flush(dt);
            float wk=Mathf.SmoothStep(0,1,wingFold);
            WingMesh.Walk(rig,-1,wk,1);WingMesh.Walk(rig,1,wk,1);
            if(ridden&&fireK>.01f){
                var hd=rig.t["head"];var lk=Quaternion.LookRotation(aimDir,Vector3.up);
                hd.rotation=Quaternion.Slerp(hd.rotation,lk,fireK*.8f);mouth.rotation=lk;
            }else mouth.localRotation=Quaternion.identity;
            if((transform.position-G.cam.focus).sqrMagnitude<420*420){wl.Update();wr.Update();}
        }


        public WingMesh wl, wr; public int wingCol; float wingFold = 1; float home;

        public override void Idle(float dt)
        {
            float far = (transform.position - G.cam.focus).sqrMagnitude; if (fireK > 0 || jaw > 0) Fire(false, dt);
            if (called)
            {
                callT += dt; var d = callTarget - transform.position; float h = new Vector2(d.x, d.z).magnitude; float gy = Mathf.Max(WorldMap.Height(callTarget.x, callTarget.z), callTarget.y);
                float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (!flying) { if (h < 15 || callT > 45) { called = false; speed = 0; } else TakeOff(); GroundMove(dt); return; }
                speed = Mathf.MoveTowards(speed, h > 60 ? 48 : h > 18 ? 24 : h > 4 ? 7 : 0, 24 * dt); float wantY = gy + Mathf.Clamp(h * 0.45f, h < 5 ? -3 : 3, 60); float lift = Mathf.Clamp((wantY - transform.position.y) * 1.1f, -14, 14); if (h < 6) lift = -7; var bp = transform.position;
                if (stuck > 0) lift = 15; FlyMove(dt, h > 4 ? a : heading, 0, lift, h < 8 && stuck <= 0); stuck = h > 10 && (transform.position - bp).magnitude / dt < speed * 0.35f && speed > 8 ? 1.2f : stuck - dt; if (callT > 40) { body.Teleport(callTarget + Vector3.up * 3); callT = 0; }
                return;
            }
            if (far > 420 * 420) return;
            if (flying) { speed = Mathf.MoveTowards(speed, 0, 16 * dt); FlyMove(dt, heading, 0, -9, true); return; }
            speed = Mathf.MoveTowards(speed, 0, 10 * dt); GroundMove(dt);
            roarT -= dt; if (roarT < 0) { roarT = Random.Range(25, 60); if (far < 200 * 200) { bool lo = Random.value < .6f; G.sfx.At(lo ? G.sfx.dragonGrowl : G.sfx.roar, transform.position + Vector3.up * 3, 1, 1, lo ? 80 : 220); jaw = lo ? 12 : 30; } }
        }
    }

    /// 在雪山與浮島之間盤旋的野生龍
    public class WildDragon : MonoBehaviour
    {
        Rig rig; Vector3 c; float r, a, sp, flap, h, roarT = 8;
        public static void Spawn(Vector3 center, float radius, float height, float speed, RigDef def, float scale, int wing)
        {
            var go = new GameObject("野生龍"); var w = go.AddComponent<WildDragon>(); w.rig = def.Spawn("野生龍", G.mat, go.transform); go.transform.localScale = Vector3.one * scale; w.c = center; w.r = radius; w.sp = speed; w.h = height; w.a = Random.value * 6.28f; w.wingCol = wing; foreach (var an in new[] { "armH", "armC", "armB", "armT", "armW", "armL", "armN0", "armN1", "armN2", "armN3", "armN4" }) w.rig.Active(an, false); G.SetLayer(go.transform, G.LayerActor);
            for (int i = 0; i < 4; i++) { string n = new[] { "FL", "FR", "BL", "BR" }[i]; w.rig.Rot("up" + n, i < 2 ? 40 : 58); w.rig.Rot("lo" + n, i < 2 ? 66 : 18); w.rig.Rot("ft" + n, 40); }
        }
        void Update()
        {
            if (!G.Ready) return; float dt = Time.deltaTime; a += sp / r * dt; float rr = r * (1 + 0.25f * Mathf.Sin(a * 1.7f)); var p = c + new Vector3(Mathf.Cos(a) * rr, h + Mathf.Sin(a * 2.3f) * 26, Mathf.Sin(a) * rr);
            var d = p - transform.position; if (d.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, sp > 0 ? 24 : -24), 1 - Mathf.Exp(-3 * dt)); transform.position = p;
            roarT -= dt; if (roarT < 0) { roarOpen=1; roarT = Random.Range(18f, 50f); G.sfx.At(G.sfx.roar, p, .9f, .95f, 520); }
            roarOpen=Mathf.MoveTowards(roarOpen,0,dt*1.2f);
            if ((p - G.cam.focus).sqrMagnitude > 1500 * 1500) return; flap += dt * 3.8f; float amp = Mathf.Clamp01(0.5f + 0.7f * Mathf.Sin(Time.time * 0.3f + r)); float q = Mathf.Repeat(flap / 6.2832f, 1), sh, dn = 0, up = 0; if (q < 0.56f) { sh = Mathf.Cos(q / 0.56f * Mathf.PI); dn = Mathf.Sin(q / 0.56f * Mathf.PI); } else { sh = -Mathf.Cos((q - 0.56f) / 0.44f * Mathf.PI); up = Mathf.Sin((q - 0.56f) / 0.44f * Mathf.PI); }
            if (wl == null) { rig.smooth = true; wl = new WingMesh(rig, -1, wingCol); wr = new WingMesh(rig, 1, wingCol); }
            for (int i = 0; i < 2; i++) WingMesh.Pose(rig, i == 0 ? -1 : 1, 9 + sh * 40 * amp, (dn * 12 - up * 14) * amp, 4, 0, up * amp, 0); wl.slack = wr.slack = up * amp * 0.4f; wl.billow = wr.billow = dn * amp * 1.4f + 0.4f;
            rig.Off("body", 0, (dn * 0.35f - up * 0.25f) * amp, 0);
            float drift=Mathf.Sin(flap-.65f)*amp;
            for(int i=0;i<Models.TailN;i++)
                rig.RotK(Dragon.TailNames[i],16-i,Mathf.Sin(flap-i*.57f)*(1.3f+2.3f*amp),Mathf.Sin(Time.time-i*.5f)*3+(sp>0?-1:1)*1.4f,0);
            for(int i=0;i<Models.NeckN;i++)
                rig.RotK(Dragon.NeckNames[i],17,i<2?-9+drift:5-drift*.6f,sp>0?-1.8f:1.8f,0);
            rig.Rot("head",4-drift,0,sp>0?-10:10);
            rig.Rot("jaw",2+roarOpen*25+Mathf.Max(0,drift)*2);
            rig.Rot("upBL",54+drift*5,-2,4); rig.Rot("upBR",54+drift*5,2,-4);
            rig.Rot("loBL",22-drift*4); rig.Rot("loBR",22-drift*4);
            rig.Rot("ftBL",35+drift*3); rig.Rot("ftBR",35+drift*3);
            rig.Flush(dt); if ((p - G.cam.focus).sqrMagnitude < 700 * 700) { wl.Update(); wr.Update(); }
        }
        float roarOpen;
        WingMesh wl, wr; public int wingCol;
    }
}