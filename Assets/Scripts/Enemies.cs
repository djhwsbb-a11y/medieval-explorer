using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 敵人：狼群、盜匪營地、骷髏、巨魔與骸骨王
    public class Enemies : MonoBehaviour
    {
        public enum K { Dummy, Wolf, SnowWolf, Bandit, Archer, Chief, Skeleton, SkeletonArcher, King, Troll, Beast }
        public class Foe
        {
            public int district=-1;
            public int BossIndex=>district>=0?10+district:b==null?-1:b.id=="lich"?0:1+System.Array.IndexOf(Beast.Lair,b.id);
            public K kind; public Beast b; public Move mv; public int phase = 1; public bool temp, hit2, whooshed, whooshed2, summoned; public string clip; public string name; public Vector3 pos, home, goal; public float hp, max, lag, show, height, radius, dmg, speed, sight, range, reach, dur, scale = 1, heading, cur, cd, atk = -1, stag, burn, burnTick, deadT, respawnT, wait, retreat, circ = 1, avoid, avoidT; public int coins, atkKind, group; public bool boss, aggro, beast, dummy, night, floor, ranged, struck, seen, asleep; public Vector3 push;
            public Rig rig; public Transform t; public HumanAnim ha; public QuadAnim qa; public RigDef def; public bool Dead { get { return hp <= 0; } }
            public void Hurt(float d, Vector3 kick, bool crit)
            {
                if (Dead || asleep) return; show = 5; if (kick != Vector3.zero) FlashOn(); if (dummy) { wob = 1; wobDir = kick.normalized; G.sfx.Play(G.sfx.dummy, 0.8f); G.fx.Chips(pos + Vector3.up * 1.15f + (G.player.transform.position - pos).normalized * 0.32f, new Color(0.62f, 0.44f, 0.24f), 14); G.player.combat.Popup(pos + Vector3.up * height, Mathf.RoundToInt(d).ToString(), Color.white); return; }
                if (!aggro) { d *= 1.35f; Alert(this); }
                hp -= d; bool big = boss || b != null && b.H > 2.4f; push += kick * (big ? 0.25f : 1); bool fire = kick == Vector3.zero; if (!big && !fire && (kind != K.Chief || d > 34) && (atk < .22f || atk > .55f || d > max * .28f)) { if (atk < 0.36f) atk = -1; stag = 0.34f; cd = Mathf.Max(cd, 0.45f); } if (fire) { } else if (ha != null) ha.flinch = big ? 0.4f : 1; else hitK = 1;
                if (!fire) {
                bool bone = kind == K.Skeleton || kind == K.SkeletonArcher || kind == K.King; G.sfx.At(HitSnd(), pos + Vector3.up, 1, 1, 40); if (Random.value < .6f) Voice(.8f, 1.12f); }
                G.player.combat.Popup(pos + Vector3.up * height, crit ? "要害 " + Mathf.RoundToInt(d) : Mathf.RoundToInt(d).ToString(), crit ? new Color(1, 0.8f, 0.3f) : Color.white, crit ? 32 : 26); if (hp <= 0) Die();
            }
            public void Voice(float v, float pitch = 1) { if (b != null) { b.Voice(pos + Vector3.up * height * .8f, v, pitch, boss || height > 2.6f ? 80 : 45); return; } var s = G.sfx; var c = beast ? (Random.value < .35f ? s.bark : s.growl) : kind == K.Troll ? s.troll : kind == K.Skeleton || kind == K.SkeletonArcher || kind == K.King ? s.zombie : s.hurt; s.At(c, pos + Vector3.up * height * .8f, v, pitch * (kind == K.King ? .62f : 1), boss || kind == K.Troll ? 80 : 45); }
            bool Mail { get { return kind == K.Chief || kind == K.Bandit && Mathf.Abs(Mathf.RoundToInt(home.x * 7 + home.z * 3)) % 3 == 2; } }
            /// 出血量：骷髏與假人沒有血，鎖子甲擋掉一部分
            public float Gore { get { return dummy || Mat == 1 ? 0 : b != null ? b.gore : Mail ? .7f : kind == K.Troll ? 1.35f : 1; } }
            Snd HitSnd() { var s = G.sfx; return Mat == 1 ? s.hitBone : beast || kind == K.Troll ? s.hitHide : Dead ? s.hitGore : Mail ? s.hitMail : Random.value < .45f ? s.hitLeather : s.hit; }
            public int Mat { get { return b != null ? b.mat : dummy ? 3 : kind == K.Skeleton || kind == K.SkeletonArcher || kind == K.King ? 1 : kind == K.Chief ? 2 : 0; } }
            static MaterialPropertyBlock mpb; float flash; bool lit; public void Flash(float dt) { if (flash <= 0 && !lit || !t) return; flash -= dt; mpb ??= new MaterialPropertyBlock(); lit = flash > 0; mpb.SetFloat("_Flash", Mathf.Clamp01(flash / .10f) * .05f); foreach (var r in rig.renderers) if (r) r.SetPropertyBlock(lit ? mpb : null); } public void FlashOn() { flash = .11f; }
            public float wob, hitK; public Vector3 wobDir;
            void Die()
            {
                hp = 0; deadT = 0; atk = -1; burn = Mathf.Min(burn, 1); respawnT = boss ? 900 : 170; Voice(1, .85f); G.sfx.At(G.sfx.thud, pos, 1, kind == K.Troll || boss ? 0.6f : 1, 40); int c = coins + Random.Range(0, coins / 2 + 1); if (c > 0 || boss) Magic.Spill(pos, c, boss ? 2 : Random.value < (height > 2.4f ? .5f : .16f) ? 1 : 0, b != null ? boss ? b.drop : -1 : kind == K.Chief ? 7 : -1); G.hud.save.kills++;
                if (boss) { foreach (var o in active) if (o.temp && o.group == group && !o.Dead) o.Hurt(9999, Vector3.up * .01f, false); Provinces.Bounty(this); G.sfx.Play(G.sfx.discover, 0.8f); }
            }
        }
        public static readonly List<Foe> all = new List<Foe>(), active = new List<Foe>(); public static bool Fight; static readonly PoiType[] Safe = { PoiType.City, PoiType.Village, PoiType.Port, PoiType.Plains, PoiType.Hamlet, PoiType.Mine, PoiType.Fort, PoiType.Lighthouse, PoiType.Willow, PoiType.Antler, PoiType.Resin, PoiType.Mirror, PoiType.Inn, PoiType.Observatory };
        int tick, groups; float trample; readonly bool[] campSeen = new bool[16]; readonly Dictionary<string, RigDef> defs = new Dictionary<string, RigDef>();

        static void Alert(Foe f) { foreach (var o in active) if (!o.Dead && !o.dummy && !o.asleep && (o == f || o.group == f.group && (o.pos - f.pos).sqrMagnitude < 34 * 34)) { o.aggro = true; if (!o.seen) { o.seen = true; } } }
        public static void Calm() { foreach (var f in all) { f.aggro = false; f.atk = -1; if (!f.Dead) f.hp = f.lag = f.max; } }
        public static bool InSafe(Vector3 p) { foreach (var q in WorldMap.Pois) if (System.Array.IndexOf(Safe, q.type) >= 0) { float r = q.r + 8; if ((q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z) < r * r) return true; } return false; }
        public static bool MeleeSight(Vector3 p, Foe f)
        {
            if (f.Dead || f.asleep) return false;
            float height = f.pos.y - p.y;
            if (height > 2.6f || height < -f.height - 1) return false;
            var chest = f.pos + Vector3.up * Mathf.Min(1.45f, f.height * .6f);
            return !Physics.Linecast(p + Vector3.up*1.22f, chest, 1 | (1 << TerrainView.TerrainLayer), QueryTriggerInteraction.Ignore);
        }

        public static Foe Near(Vector3 p, float yaw, float dist, float ang)
        {
            Foe best = null;
            float bestScore = float.MaxValue;
            foreach (var f in active)
            {
                var d = f.pos - p;
                d.y = 0;
                float gap = d.magnitude - f.radius;
                if (gap > dist) continue;
                float angle = Mathf.Abs(Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg));
                float score = gap + angle*.038f + (f.dummy ? 3 : 0);
                if (angle > ang || score >= bestScore || !MeleeSight(p,f)) continue;
                bestScore = score;
                best = f;
            }
            return best;
        }
        /// 龍火：錐形範圍持續傷害並點燃
        public static void Flame(Vector3 o, Vector3 dir, float dt)
        {
            foreach (var f in active) { if (f.Dead || f.dummy) continue; var d = f.pos + Vector3.up * f.height * 0.5f - o; float m = d.magnitude; if (m > 40 || Vector3.Angle(d, dir) > 11 + f.radius * 60 / Mathf.Max(3, m)) continue; f.burn = 3.2f; f.burnTick -= dt * 3.2f; if (!f.aggro) Alert(f); }
        }

        RigDef Def(K k, int v)
        {
            string key = k + "_" + v; if (defs.TryGetValue(key, out var d)) return d;
            switch (k)
            {
                case K.Wolf: d = Models.Animal(4); break;
                case K.SnowWolf: d = Models.Animal(5); break;
                case K.Bandit: d = Models.Human(v == 0 ? new Look { armor = 1, hat = 3, top = 0x5a4632, pants = 0x3a3430, cape = 0x4a3a30, weapon = Weapon.Sword, beard = 1, hair = 0x2e2420, metal = 0x9aa0a8, strap = true } : v == 1 ? new Look { armor = 1, hat = 2, top = 0x6a3a30, pants = 0x40382e, weapon = Weapon.Axe, beard = 2, hair = 0x6a4228, metal = 0x8a9098, shield = 0x5a4030, shield2 = 0x8a3a30, emblem = 2, bulk = 1.05f } : new Look { armor = 2, hat = 8, top = 0x4a4a3a, pants = 0x3a3028, weapon = Weapon.Sword, shield = 0x3a3a34, shield2 = 0x7a6a40, emblem = 1, hair = 0x201a18, beard = 1, metal = 0x8a9098 }); break;
                case K.Archer: d = Models.Human(new Look { armor = 1, hat = 3, top = 0x4e4a34, pants = 0x3a3430, weapon = Weapon.Bow, bag = true, hair = 0x3a2a20, cape = 0x3e3a2c }); break;
                case K.Chief: d = Models.Human(new Look { armor = 2, hat = 9, fur = 0x3a2c24, cape = 0x5a1c20, weapon = Weapon.Axe, beard = 2, hair = 0x2a2020, metal = 0x70757e, trim = 0xa83038, bulk = 1.14f, top = 0x3a2a28 }); break;
                case K.Skeleton: d = Models.Skeleton(v % 2 == 0 ? new Look { weapon = Weapon.Sword, shield = 1 } : new Look { weapon = Weapon.Axe }, false); break;
                case K.SkeletonArcher: d = Models.Skeleton(new Look { weapon = Weapon.Bow }, false); break;
                case K.King: d = Models.Skeleton(new Look { weapon = Weapon.Sword }, true); break;
                case K.Troll: d = Models.Troll(v == 0 ? 0x6a7a5a : 0x77808a); break;
            }
            defs[key] = d; return d;
        }

        Foe Add(K k, Vector3 p, int group, bool night = false, bool floor = false)
        {
            var f = new Foe { kind = k, group = group, night = night, floor = floor, home = p, goal = p, heading = Random.value * 360, wait = Random.value * 5, radius = 0.4f, height = 1.8f, dur = 1.0f, circ = Random.value < 0.5f ? -1 : 1 };
            switch (k)
            {
                case K.Wolf: S(f, "灰狼", 42, 11, 8.6f, 26, 2.0f, 2); f.beast = true; f.height = 0.95f; f.radius = 0.55f; f.dur = 0.8f; f.scale = 1.1f; break;
                case K.SnowWolf: S(f, "雪狼", 60, 14, 9.2f, 30, 2.1f, 4); f.beast = true; f.height = 1.1f; f.radius = 0.6f; f.dur = 0.8f; f.scale = 1.25f; break;
                case K.Bandit: S(f, "盜匪", 72, 15, 5.4f, 24, 1.9f, 9); break;
                case K.Archer: S(f, "盜匪弓手", 50, 13, 5.0f, 34, 1.9f, 9); f.ranged = true; f.dur = 1.5f; break;
                case K.Chief: S(f, "盜匪頭目", 210, 27, 5.2f, 26, 2.2f, 45); f.scale = 1.14f; f.height = 2.1f; f.radius = 0.5f; f.dur = 1.25f; break;
                case K.Skeleton: S(f, "骷髏戰士", 56, 14, 4.4f, 20, 1.9f, 6); break;
                case K.SkeletonArcher: S(f, "骷髏弓手", 42, 12, 4.0f, 30, 1.9f, 6); f.ranged = true; f.dur = 1.6f; break;
                case K.King: S(f, "骸骨王", 640, 34, 4.6f, 26, 3.4f, 260); f.boss = true; f.scale = 1.75f; f.height = 3.1f; f.radius = 0.8f; f.dur = 1.45f; break;
                case K.Troll: S(f, "巨魔", 330, 32, 4.8f, 24, 3.3f, 40); f.scale = 1.75f; f.height = 3.0f; f.radius = 0.95f; f.dur = 1.6f; break;
                case K.Dummy: S(f, "木人", 99999, 0, 0, 0, 0, 0); f.dummy = true; break;
            }
            f.pos = f.home; f.pos.y = f.home.y = floor ? p.y : WorldMap.Height(p.x, p.z); f.goal = f.pos; all.Add(f); return f;
        }
        Foe Add(string id, Vector3 p, int group, bool night = false, bool floor = false)
        {
            var b = Beast.All[id]; var f = Add(K.Beast, p, group, night, floor); f.b = b; S(f, b.name, b.hp, b.dmg, b.speed, b.sight, b.reach, b.coins); f.boss = b.boss; f.scale = b.Scale; f.height = b.H; f.radius = Mathf.Clamp(b.H * .21f, .36f, .95f); f.ranged = b.bow; f.dur = 1.5f; return f;
        }
        static void S(Foe f, string n, float hp, float dmg, float sp, float sight, float reach, int coins) { f.name = n; f.hp = f.max = f.lag = hp; f.dmg = dmg; f.speed = sp; f.sight = sight; f.reach = reach; f.coins = coins; }
        static float Far(float x, float z) { float m = 1e9f; foreach (var p in WorldMap.Pois) if (p.type != PoiType.Sky) m = Mathf.Min(m, Mathf.Sqrt((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z)) - p.r); return m; }

        public void Populate()
        {
            all.Clear(); active.Clear(); Fight = false; Arrows.Reset(); Magic.Reset(); var r = new Rng(4711); var v = WorldMap.Get(PoiType.Village);
            var dm = new Vector2(v.x + 13, v.z - 25); for (int i = 0; i < 300; i++) { float a = i * 2.39996f, q = 60 * Mathf.Sqrt(i / 300f), x = v.x + 13 + Mathf.Cos(a) * q, z = v.z - 25 + Mathf.Sin(a) * q; if (!Layout.Ok(new Layout.Lot { x = x + 2.6f, z = z + .7f, c = 1, s = 0, hx = 4.6f, hz = 2.6f }, 6.5f, .5f, .7f)) continue; dm = new Vector2(x, z); break; }
            for (int i = 0; i < 3; i++) { var q = new Vector3(dm.x + i * 2.6f, 0, dm.y + i * 0.7f); q.y = WorldMap.Height(q.x, q.z); var go = WorldBuilder.Place("dummy", Camps.Dummy, q, 200, 1, false); var f = Add(K.Dummy, q, -1); f.t = go.transform; f.heading = 200; }
            // 盜匪營地
            for (int c = 0; c < WorldMap.Camps.Count; c++) { var p = WorldMap.Camps[c]; int g = ++groups; int n = 3 + c % 2; for (int i = 0; i < n; i++) { float a = i * 6.28f / n + 0.5f; Add(K.Bandit, p + new Vector3(Mathf.Cos(a) * 6.5f, 0, Mathf.Sin(a) * 6.5f), g); } Add(K.Archer, p + new Vector3(-8, 0, 7), g); if (c > 1) Add(K.Archer, p + new Vector3(9, 0, -6), g); Add(K.Chief, p + new Vector3(0, 0, 5), g); }
            // 狼群
            int packs = 0; for (int i = 0; i < 6000 && packs < 24; i++) { float x = r.Range(-2700, 2700), z = r.Range(-2350, 1250); if (WorldMap.ForestAt(x, z) < 0.3f || WorldMap.Height(x, z) < 4 || WorldMap.Normal(x, z).y < 0.86f || Far(x, z) < 130 || Taken(x, z, 200)) continue; Pack(K.Wolf, x, z, 3 + r.Int(2), r); packs++; }
            packs = 0; for (int i = 0; i < 6000 && packs < 9; i++) { float x = r.Range(-2500, 2300), z = r.Range(1420, 2500); float h = WorldMap.Height(x, z); if (h < 8 || h > 330 || WorldMap.Normal(x, z).y < 0.84f || WorldMap.W0At(x, z).a < 60 || Far(x, z) < 110 || Taken(x, z, 220)) continue; Pack(K.SnowWolf, x, z, 3 + r.Int(2), r); packs++; }
            // 沉月湖遺跡：骷髏與巫妖王
            var ru = WorldMap.Get(PoiType.Ruins); int gr = ++groups; for (int i = 0, k = 0; i < 400 && k < 9; i++) { float a = r.Next() * 6.28f, q = r.Range(30, 72); var p = new Vector3(ru.x + Mathf.Cos(a) * q, 0, ru.z + Mathf.Sin(a) * q); if (WorldMap.Height(p.x, p.z) < 0.7f || Physics.CheckSphere(new Vector3(p.x, WorldMap.Height(p.x, p.z) + 1.2f, p.z), 0.7f, 1)) continue; Add(k == 8 ? "revenant" : k % 4 == 3 ? "bonesBow" : k % 2 == 0 ? "bones" : "bonesAxe", p, gr); k++; }
            var kp = ru.Pos + Vector3.up * 0.5f + Quaternion.Euler(0, 240, 0) * new Vector3(0, 0, -5); if (Physics.Raycast(kp + Vector3.up * 8, Vector3.down, out var hit, 14, 1)) kp = hit.point; Add("lich", kp, ++groups, false, true).heading = 240;
            // 夜裡才爬起來的骷髏
            foreach (var ty in new[] { PoiType.Abbey, PoiType.Circle, PoiType.DragonHill, PoiType.Graves, PoiType.Battle }) { var o = WorldMap.Get(ty); int g = ++groups; for (int i = 0, k = 0; i < 200 && k < (ty == PoiType.DragonHill ? 3 : 6); i++) { float a = r.Next() * 6.28f, q = o.r * r.Range(0.5f, 1.15f); var p = new Vector3(o.x + Mathf.Cos(a) * q, 0, o.z + Mathf.Sin(a) * q); p.y = WorldMap.Height(p.x, p.z); if (p.y < 1 || Physics.CheckSphere(p + Vector3.up * 1.2f, 0.7f, 1)) continue; Add(ty == PoiType.Graves ? (k % 3 == 2 ? "mutant" : "ghoul") : ty == PoiType.Battle && k == 0 ? "revenant" : k % 3 == 2 ? "bonesBow" : k % 2 == 0 ? "bones" : "bonesAxe", p, g, true); k++; } }
            // 荒野的怪物：依地形分布
            bool Spot(int n, float cx, float cz, float r0, float r1, float far, float gap, System.Func<float, float, bool> ok, System.Action<Vector3> put) { int c = 0; for (int i = 0; i < 5000 && c < n; i++) { float a = r.Next() * 6.28f, q = r.Range(r0, r1), x = cx + Mathf.Cos(a) * q, z = cz + Mathf.Sin(a) * q; if (Mathf.Abs(x) > 2650 || Mathf.Abs(z) > 2450 || WorldMap.Height(x, z) < 1.6f || WorldMap.Normal(x, z).y < .87f || Far(x, z) < far || Taken(x, z, gap) || WorldMap.RoadAt(x, z) > .05f || !ok(x, z)) continue; put(new Vector3(x, 0, z)); c++; } return c > 0; }
            bool wood(float x, float z) { return WorldMap.ForestAt(x, z) > .3f; } bool open(float x, float z) { return WorldMap.ForestAt(x, z) < .35f; } bool any(float x, float z) { return true; } Vector3 Rn(Vector3 p, float q) { return p + new Vector3(r.Range(-q, q), 0, r.Range(-q, q)); }
            Spot(13, 0, -500, 250, 2300, 120, 150, wood, p => { int g = ++groups, n = 3 + r.Int(3); for (int i = 0; i < n; i++) Add(i == 3 ? "goblinArcher" : i == 4 ? "goblinMace" : "goblin", Rn(p, 6), g); if (r.Next() < .5f) Add("shaman", Rn(p, 7), g); });
            Spot(7, 0, 0, 500, 2400, 140, 170, open, p => { int g = ++groups; Add("orc", Rn(p, 4), g); Add("orc", Rn(p, 4), g); Add("goblinMace", Rn(p, 6), g); if (r.Next() < .5f) Add("goblinArcher", Rn(p, 7), g); });
            Spot(7, 0, -300, 400, 2400, 130, 180, wood, p => Add("troll", p, ++groups)); Spot(6, -1300, 200, 0, 1500, 120, 170, wood, p => Add("treant", p, ++groups)); Spot(9, 0, -300, 300, 2300, 120, 170, wood, p => { int g = ++groups; Add("werewolf", p, g, true); if (r.Next() < .35f) Add("werewolf", Rn(p, 6), g, true); });
            Spot(6, 1960, -1390, 90, 700, 50, 90, any, p => { int g = ++groups; Add("ghoul", Rn(p, 4), g); Add("ghoul", Rn(p, 4), g); Add("mutant", Rn(p, 4), g); }); Spot(4, 783, -974, 120, 420, 40, 90, any, p => Add("revenant", p, ++groups, true));
            // 首領與隨從
            for (int i = 0; i < WorldMap.Lairs.Count && i < Beast.Lair.Length; i++) { var p = WorldMap.Lairs[i]; if (p.y < -900) continue; var f = Add(Beast.Lair[i], p, ++groups); f.heading = 180; if (Beast.Lair[i] == "warchief") for (int k = 0; k < 4; k++) Add(k == 3 ? "shaman" : k == 2 ? "goblinMace" : "orc", p + Quaternion.Euler(0, k * 90 + 45, 0) * Vector3.forward * 11, groups); }
            for(int i=0;i<3;i++){
                var q=WorldMap.Get((PoiType)((int)PoiType.Fang+i)); int g=++groups;
                var id=new[]{"werewolf","shaman","revenant"}[i];
                var f=Add(id,q.Pos+Vector3.back*4,g);
                var b=f.b=f.b.Champion(i);f.boss=true;f.district=i;
                S(f,b.name,b.hp,b.dmg,b.speed,b.sight,b.reach,b.coins);
                f.scale=b.Scale;f.height=b.H;f.radius=Mathf.Clamp(b.H*.21f,.36f,.95f);
                if(i==0){Add(K.Wolf,q.Pos+Vector3.left*10,g);Add(K.Wolf,q.Pos+Vector3.right*10,g);}
                if(i==1)Add("goblinMace",q.Pos+Vector3.right*5,g);
                if(i==2)Add("bonesBow",q.Pos+Vector3.left*4,g);
            }
            Debug.Log("[中世紀] 敵人 " + all.Count + "，營地 " + string.Join(" ", WorldMap.Camps));
        }
        bool Taken(float x, float z, float d) { foreach (var f in all) if ((f.home.x - x) * (f.home.x - x) + (f.home.z - z) * (f.home.z - z) < d * d) return true; return false; }
        void Pack(K k, float x, float z, int n, Rng r) { int g = ++groups; for (int i = 0; i < n; i++) Add(k, new Vector3(x + r.Range(-7, 7), 0, z + r.Range(-7, 7)), g); }

        void WakeBeast(Foe f)
        {
            var b = f.b; f.def = b.Def(); f.rig = f.def.Spawn(f.name, G.mat, transform); f.t = f.rig.root; f.t.localScale = Vector3.one * f.scale; G.SetLayer(f.t, G.LayerActor); foreach (var h in new[] { "stow", "shieldB", "arrow", "sheath" }) f.rig.Active(h, false); bool two = b.arm == "w_claymore" || b.arm == "w_doubleaxe" || b.arm == "w_hammer";
            f.ha = new HumanAnim(f.rig) { scale = f.scale, souls = b.souls && !b.undead, undead = b.undead, armed = b.arm != null || b.armL != null, twoHand = false }; f.ha.weapon = b.armL != null ? Weapon.Bow : b.arm == null ? b.heavy ? Weapon.Halberd : Weapon.None : two || b.heavy ? Weapon.Halberd : b.arm == "w_vikingaxe" ? Weapon.Axe : Weapon.Sword; if (b.idle != null) f.ha.idle = b.idle; if (b.model != null) f.ha.Fit(Mod.Get(b.model));
            var ff = f; bool bn = b.mat == 1; f.ha.onRoot = d => RootStep(ff, d); f.ha.onStep = rn => { if (b.H > 2.5f) { G.sfx.At(G.sfx.dragonStep, ff.pos, .32f + .06f * b.H, 1.7f - .16f * b.H, 40); float q = (ff.pos - G.player.transform.position).magnitude; if (q < 16 && b.H > 3) G.cam.shake = Mathf.Max(G.cam.shake, .16f * (1 - q / 16)); } else { G.sfx.Step(ff.pos, !ff.floor, .45f + .3f * rn, bn ? 1.12f : 1, false, 22); if (bn && Random.value < .4f) G.sfx.At(G.sfx.rattle, ff.pos + Vector3.up * .5f, .14f, 1.2f, 18); } };
        }
        /// 敵人攻擊時的位移由腳步決定：不穿牆、不穿過玩家
        static void RootStep(Foe f, Vector3 d)
        {
            var pp = G.player.transform.position; var q = pp - f.pos; if (Mathf.Abs(q.y) < 2.5f) { q.y = 0; float m = f.radius + (G.cam.firstPerson ? .95f : .55f), l = q.magnitude; if (l > 1e-3f) { var n = q / l; float into = Vector3.Dot(d, n), room = Mathf.Max(0, l - m); if (into > room) d -= n * (into - room); } }
            var np = f.pos + d; float gy = Ground(f, np); if (gy < .15f || Mathf.Abs(gy - f.pos.y) > 1.2f || Physics.CheckSphere(new Vector3(np.x, gy + 1.0f * Mathf.Min(1.4f, f.scale), np.z), f.radius * .8f, 1)) return; f.pos = new Vector3(np.x, Mathf.Lerp(f.pos.y, gy, .5f), np.z); f.t.position = f.pos;
        }
        void Wake(Foe f)
        {
            if (f.dummy) return; if (f.b != null) { WakeBeast(f); return; } int v = Mathf.Abs(Mathf.RoundToInt(f.home.x * 7 + f.home.z * 3)); f.def = Def(f.kind, f.kind == K.Bandit ? v % 3 : f.kind == K.Skeleton ? v % 2 : f.kind == K.Troll ? (f.home.z > 1000 ? 1 : 0) : 0); f.rig = f.def.Spawn(f.name, G.mat, transform); f.t = f.rig.root; f.t.localScale = Vector3.one * f.scale; G.SetLayer(f.t, G.LayerActor);
            if (f.beast) f.qa = new QuadAnim(f.rig, Models.FootH(f.kind == K.Wolf ? 4 : 5)) { scale = f.scale }; else { { f.ha = new HumanAnim(f.rig) { scale = f.scale, armed = true, souls = f.kind == K.Bandit || f.kind == K.Chief }; var ff = f; f.ha.onRoot = d => RootStep(ff, d); f.ha.onStep = rn => { bool bn = ff.kind == K.Skeleton || ff.kind == K.SkeletonArcher || ff.kind == K.King; if (ff.kind == K.Troll) G.sfx.At(G.sfx.dragonStep, ff.pos, .5f, 1.25f, 34); else { G.sfx.Step(ff.pos, !ff.floor, .45f + .3f * rn, bn ? 1.12f : 1, false, 22); if (bn && Random.value < .4f) G.sfx.At(G.sfx.rattle, ff.pos + Vector3.up * .5f, .14f, 1.2f, 18); } }; } foreach (var h in new[] { "stow", "shieldB", "arrow" }) f.rig.Active(h, false); f.ha.undead = f.kind == K.Skeleton || f.kind == K.SkeletonArcher || f.kind == K.King; f.ha.weapon = f.kind == K.Troll ? Weapon.Club : f.kind == K.Chief ? Weapon.Axe : f.rig.Has("heldL") ? Weapon.Bow : f.kind == K.Bandit && v % 3 == 1 || f.kind == K.Skeleton && v % 2 == 1 ? Weapon.Axe : Weapon.Sword; }
        }

        void Update()
        {
            if (!G.Ready || !G.player) return; float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0) return; tick++; var pp = G.player.transform.position; var foc = G.cam.focus; var pc = G.player.combat; bool title = G.hud.state == Hud.State.Title;
            // 啟用附近、停用遠處
            for (int i = tick % 10; i < all.Count; i += 10)
            {
                var f = all[i]; bool near = (f.pos - foc).sqrMagnitude < (f.dummy ? 90 * 90 : 175 * 175); bool on = active.Contains(f);
                if (f.temp && (f.Dead && f.deadT > 7 || !near)) { if (f.t) Destroy(f.t.gameObject); active.Remove(f); all.RemoveAt(i); break; } if (f.Dead) { f.respawnT -= dt * 10; if (f.respawnT < 0 && (f.home - foc).sqrMagnitude > 90 * 90) { f.hp = f.lag = f.max; f.pos = f.goal = f.home; f.aggro = false; f.deadT = 0; f.burn = 0; if (f.ha != null) f.ha.dead = 0; if (f.t) f.t.gameObject.SetActive(on); } }
                if (near && !on) { if (f.t == null) Wake(f); active.Add(f); if (f.t && !f.asleep && !(f.Dead && f.deadT > 7)) f.t.gameObject.SetActive(true); } else if (!near && on) { active.Remove(f); f.aggro = false; if (f.t && !f.dummy) f.t.gameObject.SetActive(false); if (!f.Dead) { f.pos = f.goal = f.home; f.hp = f.lag = f.max; } }
            }
            bool fly = G.player.mount is Dragon dr && dr.flying && dr.Altitude > 7, safe = InSafe(pp); int attackers = 0; foreach (var f in active) if (f.atk >= 0 && !f.ranged) attackers++; bool fight = false;
            // 騎馬衝撞
            trample -= dt; if (G.player.mount is Horse hs && new Vector2(hs.body.vel.x,hs.body.vel.z).sqrMagnitude > 81 && trample < 0) foreach (var f in active) if (!f.Dead && !f.boss && !f.dummy && (f.pos - hs.transform.position - hs.transform.forward * 0.8f).sqrMagnitude < 2.6f) { trample = 0.6f; f.Hurt(26, hs.transform.forward * 8, false); G.fx.Hit(f.pos + Vector3.up * f.height * .5f, hs.transform.forward, f.Mat, .8f, f.Gore, f.t, f.Dead); G.cam.shake = 0.5f; break; }
            for (int i = 0; i < active.Count; i++)
            {
                var f = active[i]; if (f.dummy) { if (f.wob > 0) { f.wob = Mathf.Max(0, f.wob - dt * 1.3f); var ax = Vector3.Cross(Vector3.up, f.wobDir); f.t.rotation = Quaternion.AngleAxis(Mathf.Sin(f.wob * 16) * 13 * f.wob, ax) * Quaternion.Euler(0, f.heading, 0); } continue; }
                if (f.night) { bool sl = G.sky.night < 0.45f; if (sl != f.asleep) { f.asleep = sl; if (f.t) { if (!sl || (f.pos - foc).sqrMagnitude < 80 * 80) G.fx.Sparkle(f.pos + Vector3.up, new Color(0.5f, 0.9f, 1), 14); f.t.gameObject.SetActive(!sl && !f.Dead); } f.aggro = false; } if (sl) continue; }
                if (f.Dead) { Corpse(f, dt); continue; }
                Think(f, dt, pp, fly || safe || title || pc.dead, ref attackers); if (f.aggro && (f.pos - pp).sqrMagnitude < 45 * 45) fight = true;
            }
            Fight = fight; if (tick % 30 == 0) for (int c = 0; c < WorldMap.Camps.Count; c++) if (!campSeen[c] && !fly && (WorldMap.Camps[c] - pp).sqrMagnitude < 75 * 75) { campSeen[c] = true; G.hud.Toast("前方有盜匪營地，小心"); }
        }

        void Corpse(Foe f, float dt)
        {
            if (f.deadT > 7) return; f.deadT += dt; float k = Mathf.Clamp01(f.deadT * 1.9f), e = k * k * (3 - 2 * k); f.push = Vector3.Lerp(f.push, Vector3.zero, 1 - Mathf.Exp(-4 * dt)); f.pos += f.push * dt; float g = Ground(f, f.pos); f.pos.y = g;
            var n = f.floor ? Vector3.up : WorldMap.Normal(f.pos.x, f.pos.z); var tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, n), e); float sink = Mathf.Clamp01((f.deadT - 5) / 2) * 0.9f * f.scale;
            if (f.beast) { f.t.SetPositionAndRotation(f.pos + Vector3.up * (0.18f * e * f.scale - sink), tilt * Quaternion.Euler(0, f.heading, 86 * e)); f.qa.air = 0.5f * e; f.qa.Tick(dt, 0, f.heading, false); f.rig.RotK("neck", 8, 20 * e); f.rig.Flush(dt); }
            else { f.t.SetPositionAndRotation(f.pos - Vector3.up * sink, tilt * Quaternion.Euler(0, f.heading, 0)); f.ha.dead = Mathf.Clamp01(f.deadT / 1.8f) + 0.001f; f.ha.Tick(dt, Vector3.zero, f.heading, HumanAnim.Mode.Ground, false); }
            if (f.deadT > 7) f.t.gameObject.SetActive(false);
        }
        static float Ground(Foe f, Vector3 p) { float g = WorldMap.Height(p.x, p.z); if (f.floor && Physics.Raycast(new Vector3(p.x, f.pos.y + 1.5f, p.z), Vector3.down, out var h, 5, 1)) g = Mathf.Max(g, h.point.y); return g; }

        static readonly string[] HuSword = { "M1", "M2", "M6", "M3", "M4", "M9" }, HuAxe = { "M5", "M2", "M1", "M3" }, HuChief = { "M5", "M3", "MJump", "M2", "M9", "MKick" };
        /// 依距離與階段挑一招
        static bool Pick(Foe f, float dist)
        {
            f.struck = f.hit2 = f.whooshed = f.whooshed2 = f.summoned = false; f.mv = null;
            if (f.b == null) { var set = f.kind == K.Chief ? HuChief : f.ha.weapon == Weapon.Axe ? HuAxe : HuSword; f.clip = set[Random.Range(0, set.Length)]; f.dur = Combat.ClipDur(f.clip) * 1.08f; return true; }
            float sum = 0; foreach (var m in f.b.moves) if (m.phase <= f.phase && dist >= m.min * .9f && dist <= m.max + .5f) sum += m.w; if (sum <= 0) return false; float r = Random.value * sum; foreach (var m in f.b.moves) { if (!(m.phase <= f.phase && dist >= m.min * .9f && dist <= m.max + .5f)) continue; r -= m.w; if (r <= 0) { f.mv = m; break; } } f.mv ??= f.b.moves[0];
            f.clip = Motion.All.ContainsKey(f.mv.clip) ? f.mv.clip : "M1"; f.dur = Combat.ClipDur(f.clip) * (f.b.H > 2.5f ? 1.25f : 1.06f) / (f.mv.speed * (f.phase > 1 ? 1.14f : 1)); return true;
        }
        /// 出手的瞬間
        void Act(Foe f, Vector3 pp, float dist, float yawTo, float dy, bool second)
        {
            var m = f.mv; var fw = Quaternion.Euler(0, f.heading, 0) * Vector3.forward; float dm = f.dmg * (m?.dmg ?? 1); var hand = f.rig.t["handR"].position; var chest = pp + Vector3.up * 1.1f;
            switch (m?.kind ?? Mv.Hit)
            {
                case Mv.Hit: Bite(f, pp, dist, yawTo, dy, m?.dmg ?? 1); if (f.height > 2.8f && !second) { G.fx.Dust(f.pos + fw * f.reach * .8f, 8); } break;
                case Mv.Charge: Bite(f, pp, dist, yawTo, dy, m.dmg); break;
                case Mv.Slam: Magic.Slam(f.pos + fw * Mathf.Min(f.reach * .75f, dist), m.R, dm, f.b.hasAura ? f.b.aura : (Color?)null); break;
                case Mv.Nova: Magic.Slam(f.pos, m.R, dm, m.col); f.Voice(1, .9f); break;
                case Mv.Bolt: for (int i = 0; i < m.n; i++) { float a = (i - (m.n - 1) * .5f) * 13; Magic.Bolt(hand + Vector3.up * .3f, Quaternion.Euler(0, a, 0) * (chest - hand).normalized, 12.5f, dm, m.col, .9f); } break;
                case Mv.Rock: for (int i = 0; i < m.n; i++) { var pv = G.player.body.vel; pv.y = 0; var to = pp + pv * .7f + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 5); to.y = pp.y; Magic.Rock(hand + Vector3.up * .6f, to, dm, m.R); } break;
                case Mv.Wave: { float yaw = yawTo; for (int i = 0; i < m.n; i++) Magic.Burst(f.pos + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (2.2f + i * m.R * 1.15f), .10f + i * .09f, m.R, dm * .8f, m.col); Magic.Slam(f.pos + fw * 1.6f, 1.8f, dm); break; }
                case Mv.Rain: for (int i = 0; i < m.n; i++) Magic.Burst(i == 0 ? pp + G.player.body.vel * .5f : pp + Quaternion.Euler(0, i * 360f / m.n, 0) * Vector3.forward * Random.Range(1.5f, 7f), .85f + i * .20f, m.R, dm * .8f, m.col); break;
                case Mv.Summon: { int live = 0; foreach (var o in all) if (o.temp && !o.Dead && o.group == f.group) live++; string id = f.b.undead || f.b.id == "lich" ? "bones" : f.b.id == "warchief" ? "goblinMace" : "goblin"; for (int i = 0; i < m.n && live < 5; i++, live++) { var p = f.pos + Quaternion.Euler(0, f.heading + 60 + i * 120, 0) * Vector3.forward * 4; var o = Add(id, f.floor ? new Vector3(p.x, f.pos.y, p.z) : p, f.group, false, f.floor); o.temp = true; o.aggro = o.seen = true; o.coins = 0; G.fx.Sparkle(o.pos + Vector3.up, m.col, 16); G.fx.Dust(o.pos, 8); } f.Voice(1, .9f); break; }
                case Mv.Blink: Bite(f, pp, dist, yawTo, dy, m.dmg); break;
            }
        }
        void Think(Foe f, float dt, Vector3 pp, bool off, ref int attackers)
        {
            f.Flash(Time.unscaledDeltaTime); f.lag = Mathf.MoveTowards(f.lag, f.hp, f.max * 0.4f * dt); f.show = f.aggro ? Mathf.Max(f.show, 0.5f) : f.show - dt; f.cd -= dt; f.stag -= dt; f.retreat -= dt; f.hitK = Mathf.MoveTowards(f.hitK, 0, dt * 4);
            if (f.burn > 0) { f.burn -= dt; f.burnTick -= dt; if (Random.value < dt * 14) G.fx.Ember(f.pos + Vector3.up * Random.Range(0.3f, f.height) + Random.insideUnitSphere * f.radius); if (f.burnTick <= 0) { f.burnTick += 0.5f; if (f.burnTick < 0) f.burnTick = 0.5f; f.Hurt(f.boss ? 9 : 13, Vector3.zero, false); if (f.Dead) return; } }
            var to = pp - f.pos; float dy = Mathf.Abs(to.y); to.y = 0; float dist = to.magnitude, yawTo = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, fromHome = new Vector2(f.pos.x - f.home.x, f.pos.z - f.home.z).magnitude, night = G.sky.night;
            float sight = f.sight * (f.beast ? 1 + 0.5f * night : 1) * (Mathf.Abs(Mathf.DeltaAngle(f.heading, yawTo)) < 80 ? 1 : 0.55f);
            if (!f.aggro && !off && dist < sight && dy < 14 && fromHome < 40) { Alert(f); f.Voice(1); if (f.kind == K.Skeleton || f.kind == K.SkeletonArcher) G.sfx.At(G.sfx.rattle, f.pos + Vector3.up, .8f, 1, 40); else if (!f.beast && f.kind != K.Troll && !f.boss) G.sfx.At(G.sfx.draw, f.pos + Vector3.up, .9f, 1, 40); if (f.boss) { G.hud.Big(f.name, f.b.title); f.cd = 1.6f; } }
            if (f.aggro && (off || dist > 75 || fromHome > (f.floor ? 34 : 68))) { f.aggro = false; f.atk = -1; f.goal = f.home; f.wait = 1; }
            if (!f.aggro && f.hp < f.max) f.hp = Mathf.Min(f.max, f.hp + f.max * 0.15f * dt);

            if (f.boss && f.phase == 1 && f.hp < f.max * .5f && f.atk < 0 && f.aggro) { f.phase = 2; f.mv = null; f.clip = Motion.All.ContainsKey("GRoar") ? "GRoar" : "M3"; f.dur = 2.4f; f.atk = 0; f.struck = f.hit2 = f.whooshed = true; f.Voice(1, .8f); G.cam.shake = Mathf.Max(G.cam.shake, .5f); G.hud.Toast(f.name + " 被激怒了"); } if (f.boss && !f.aggro) f.phase = 1;
            if (f.b != null && f.b.hasAura && f.aggro && Random.value < dt * (f.phase > 1 ? 16 : 5)) G.fx.Sparkle(f.pos + Vector3.up * Random.Range(.3f, f.height) + Random.insideUnitSphere * f.radius, f.b.aura, 1);
            float want = 0, face = f.heading, move = f.heading, rate = f.beast ? 300 : f.b != null ? f.b.turn : 260; bool strafing = false; float lunge = 0;
            if (f.stag > 0) { }
            else if (f.atk >= 0)
            {
                f.atk += dt / f.dur; if (f.atk < 0.34f) { face = yawTo; rate *= 0.8f; } else rate = 0;
                if (f.beast) lunge = f.atk > 0.30f && f.atk < 0.62f ? 10.5f : 0; else if (f.mv != null && f.mv.kind == Mv.Charge) { lunge = f.atk > .20f && f.atk < .66f ? 11.5f + f.scale : 0; if (lunge > 0) { if (f.atk < .32f) f.heading = Mathf.MoveTowardsAngle(f.heading, yawTo, 120 * dt); if (Random.value < dt * 12) G.fx.Dust(f.pos, 3); if (!f.hit2 && dist < f.radius + 1.5f && dy < 2.4f) { f.hit2 = true; G.player.combat.Hurt(f.dmg * f.mv.dmg, f.pos); G.cam.shake = .8f; } } }
                if (f.mv != null && f.mv.kind == Mv.Blink && f.atk > .20f && !f.hit2) { f.hit2 = true; G.fx.Sparkle(f.pos + Vector3.up * f.height * .5f, f.mv.col, 26); var back = f.mv.n > 0 && f.b.caster ? (f.pos - pp).normalized * 11 : Quaternion.Euler(0, G.player.heading + Random.Range(120, 240), 0) * Vector3.forward * (f.radius + 1.3f); var np1 = pp + back; float g1 = Ground(f, np1); if (g1 > .3f && Mathf.Abs(g1 - pp.y) < 2.5f && !Physics.CheckSphere(new Vector3(np1.x, g1 + 1.1f, np1.z), .4f, 1)) { f.pos = new Vector3(np1.x, g1, np1.z); f.heading = Mathf.Atan2(pp.x - np1.x, pp.z - np1.z) * Mathf.Rad2Deg; to = pp - f.pos; to.y = 0; dist = to.magnitude; yawTo = f.heading; } G.fx.Sparkle(f.pos + Vector3.up * f.height * .5f, f.mv.col, 26); G.sfx.At(G.sfx.Wh("whGreat"), f.pos, .9f, 1.4f, 40); }
                float hit = f.ranged ? 0.62f : 0.40f; if (!f.ranged && !f.beast && !f.whooshed && (hit - f.atk) * f.dur * (f.kind == K.Chief ? .85f : 1) <= Sfx.WhLead(f.b?.wh)) { f.whooshed = true; var wh = f.b != null ? f.b.Whoosh : G.sfx.Wh(f.ha.weapon == Weapon.Axe ? "whAxe" : "whSword"); G.sfx.At(wh, f.pos + Vector3.up * 1.2f * f.scale, 1, f.kind == K.Chief ? .85f : 1, f.height > 2.4f ? 44 : 30); if (Random.value < .35f) f.Voice(.7f, 1.05f); }
                if (!f.struck && f.atk >= hit && (!f.beast || !f.whooshed)) { f.struck = true; if (f.ranged) Loose(f, pp); else if (f.beast) { G.sfx.At(G.sfx.bark, f.pos + Vector3.up * 1.2f, .9f, 0.95f, 30); f.struck = false; f.whooshed = true; f.atk = Mathf.Max(f.atk, .421f); } else Act(f, pp, dist, yawTo, dy, false); }
                if (!f.beast && !f.ranged && !f.hit2 && f.mv?.kind != Mv.Charge && Motion.All.TryGetValue(f.clip ?? "", out var hm) && hm.Hit2 > 0)
                {
                    if (!f.whooshed2 && (hm.Hit2 - f.atk) * f.dur <= Sfx.WhLead(f.b?.wh))
                    {
                        f.whooshed2 = true;
                        G.sfx.At(f.b != null ? f.b.Whoosh : G.sfx.Wh(f.ha.weapon == Weapon.Axe ? "whAxe" : "whSword"), f.pos + Vector3.up, .6f, 1, 30);
                    }
                    if (f.atk >= hm.Hit2) { f.hit2 = true; Act(f, pp, dist, yawTo, dy, true); }
                }
                if (f.beast && !f.struck && f.atk > 0.42f && f.atk < 0.66f && dist < 1.55f * f.scale) Bite(f, pp, dist, yawTo, dy); if (f.atk >= 1) { f.atk = -1; f.mv = null; f.cd = Random.Range(0.7f, 1.7f) * (f.boss ? f.phase > 1 ? 0.35f : 0.6f : 1); if (f.beast) { f.retreat = Random.Range(0.8f, 1.6f); f.circ = Random.value < 0.5f ? -1 : 1; } }
            }
            else if (f.aggro)
            {
                face = move = yawTo; bool tok = attackers < (f.boss ? 9 : 2);
                if (f.ranged) { if (dist < 7) { want = f.speed * 0.6f; move = yawTo + 180; strafing = true; } else if (dist > 24) want = f.speed; else if (f.cd <= 0 && Mathf.Abs(Mathf.DeltaAngle(f.heading, yawTo)) < 12 && Clear(f, pp)) { f.atk = 0; f.struck = false; G.sfx.At(G.sfx.bowDraw, f.pos + Vector3.up * 1.4f, .8f, 1, 26); } }
                else if (f.b != null && f.b.moves != null && f.cd <= 0 && dist > f.reach && dist < 26 && dy < 4 && Mathf.Abs(Mathf.DeltaAngle(f.heading, yawTo)) < 26 && tok && Clear(f, pp) && Random.value < dt * (f.b.caster ? 4 : 1.5f) && Pick(f, dist - f.radius)) { f.atk = 0; attackers++; }
                else if (f.b != null && f.b.caster && dist < 5.5f && f.cd > .3f) { want = f.speed; move = yawTo + 180; strafing = true; }
                else if (f.beast && f.retreat > 0) { want = f.speed * 0.55f; move = yawTo + (dist < 5 ? 130 : 88) * f.circ; face = move; }
                else if (dist < f.reach + (f.beast ? 1.6f : 0.35f) && dy < 2.6f) { if (f.cd <= 0 && tok && Mathf.Abs(Mathf.DeltaAngle(f.heading, yawTo)) < 30) { if (f.beast || Pick(f, Mathf.Max(0, dist - f.radius))) { f.atk = 0; f.struck = f.whooshed = false; attackers++; } else f.cd = .3f; } else if (dist < f.reach * (f.b != null && f.b.caster ? .2f : .62f)) { want = 1.4f; move = yawTo + 180; strafing = true; } else if (!f.beast) { want = 1.1f; move = yawTo + 90 * f.circ; strafing = true; } }
                else if (!tok && dist < f.reach + 3.2f) { want = f.beast ? f.speed * 0.4f : 1.5f; move = yawTo + 86 * f.circ; if (f.beast) face = move; else strafing = true; if (Random.value < dt * 0.3f) f.circ = -f.circ; }
                else want = dist > 9 || f.beast ? f.speed : f.speed * 0.72f;
            }
            else
            {
                var d = f.goal - f.pos; d.y = 0; if (d.magnitude < 0.8f) { f.wait -= dt; if (f.wait < 0) { f.wait = Random.Range(3f, 10f); var o = Random.insideUnitCircle * (f.floor ? 5 : f.beast ? 16 : 7); f.goal = f.home + new Vector3(o.x, 0, o.y); if (WorldMap.Height(f.goal.x, f.goal.z) < 0.5f && !f.floor) f.goal = f.home; } }
                else { face = move = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; want = d.magnitude > 22 ? f.speed * 0.6f : f.beast ? 1.3f : 1.2f; }
            }
            // 避開牆壁
            f.avoidT -= dt; if (want > 0.5f && (tick + f.GetHashCode()) % 6 == 0) { var o = f.pos + Vector3.up * 0.9f * f.scale; float look = 1.0f + f.radius + f.cur * 0.15f; if (Physics.Raycast(o, Quaternion.Euler(0, move, 0) * Vector3.forward, look, 1)) { bool l = Physics.Raycast(o, Quaternion.Euler(0, move - 55, 0) * Vector3.forward, look, 1); f.avoid = l ? 70 : -70; f.avoidT = 0.5f; } } if (f.avoidT > 0 && want > 0.5f) { move += f.avoid; if (!strafing) face = move; }
            f.heading = Mathf.MoveTowardsAngle(f.heading, face, rate * dt); if (!strafing && want > 0 && !(f.beast && f.retreat > 0)) { want *= Mathf.Clamp01(Mathf.Cos(Mathf.DeltaAngle(f.heading, move) * Mathf.Deg2Rad) + 0.15f); move = f.heading; }
            f.cur = Mathf.MoveTowards(f.cur, want, (f.beast ? 22 : 12) * dt); var vel = Quaternion.Euler(0, move, 0) * Vector3.forward * (f.atk >= 0 && f.ha != null ? 0 : f.cur); if (lunge > 0 && dist > f.radius + 0.75f) vel = Quaternion.Euler(0, f.heading, 0) * Vector3.forward * lunge; f.push = Vector3.Lerp(f.push, Vector3.zero, 1 - Mathf.Exp(-6 * dt)); var np = f.pos + (vel + new Vector3(f.push.x, 0, f.push.z)) * dt;
            foreach (var o in active) if (o != f && !o.Dead && !o.asleep) { var s = np - o.pos; if (Mathf.Abs(s.y) > 2) continue; s.y = 0; float m = f.radius + o.radius + 0.15f; if (s.sqrMagnitude < m * m && s.sqrMagnitude > 1e-4f) np += s.normalized * (m - s.magnitude) * 0.5f; } { var s = np - pp; s.y = 0; float m = f.radius + (G.cam.firstPerson ? f.beast ? .75f : 1.0f : .52f); if (dy < 2 && s.sqrMagnitude < m * m && s.sqrMagnitude > 1e-4f) np += s.normalized * (m - s.magnitude); }
            if (!f.floor) { np = G.veg.Push(np, f.radius); } float gy = Ground(f, np); if (gy < 0.15f || Mathf.Abs(gy - f.pos.y) > 1.5f || Physics.CheckSphere(new Vector3(np.x, gy + 1.0f * f.scale, np.z), f.radius * 0.8f, 1)) { np = f.pos; gy = Ground(f, np); if (!f.aggro) f.goal = f.home; f.avoidT = 0.6f; f.avoid = 80 * f.circ; } np.y = Mathf.Lerp(f.pos.y, gy, 1 - Mathf.Exp(-18 * dt)); var real = (np - f.pos) / dt; real.y = 0; f.pos = np;
            // 動作
            if (f.beast)
            {
                float a = f.atk; f.qa.air = Mathf.MoveTowards(f.qa.air, a > 0.30f && a < 0.62f ? 1 : 0, dt * 7); f.qa.Tick(dt, a >= 0 ? 0 : f.cur, f.heading, true, a >= 0 && a < 0.3f ? 0.22f : 0.04f); float hop = a > 0.30f && a < 0.66f ? Mathf.Sin((a - 0.30f) / 0.36f * Mathf.PI) * 0.6f : 0, w = Mathf.Clamp01(f.cur / 2); bool low = f.aggro; float t = Time.time + f.home.x;
                var q = f.qa; f.rig.RotK("neck", 24, (low ? 12 : -4) + q.Sin(2, 0.5f) * 3 * w * (1 - q.galK) + q.Sin(1, 2.2f) * 8 * q.galK + (a > 0.3f && a < 0.6f ? -18 : 0) - f.hitK * 26, f.hitK * 24 + (low ? 0 : Mathf.Sin(t * 0.5f) * 24)); f.rig.RotK("head", 24, low ? -8 : 0); f.rig.RotK("jaw", 30, a > 0.2f && a < 0.5f ? 34 : low ? 9 + Mathf.Sin(t * 7) * 4 : 2); f.rig.RotK("tail", 24, low ? 8 : 30, 0, Mathf.Sin(t * 3) * 10); f.rig.RotK("tail2", 24, 10 * w, 0, Mathf.Sin(t * 3 - 0.8f) * 10); f.rig.Flush(dt);
                f.t.SetPositionAndRotation(f.pos + Vector3.up * hop, Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, WorldMap.Normal(np.x, np.z)), 0.55f) * Quaternion.Euler(0, f.heading, 0));
            }
            else
            {
                f.t.SetPositionAndRotation(f.pos, Quaternion.Euler(0, f.heading, 0)); var h = f.ha; h.atkKind = f.atkKind; h.atkClip = f.atk >= 0 && !f.ranged ? f.clip : null; if (f.ranged) { h.atk = -1; h.aim = f.atk >= 0 ? (f.struck?0:Mathf.Clamp01((f.atk-.105f)/.435f)*.98f) + 0.02f : 0; h.lookPitch = Mathf.Clamp(-Mathf.Atan2(pp.y+1.15f-f.pos.y-1.42f*f.scale,Mathf.Max(1,Vector2.Distance(new Vector2(pp.x,pp.z),new Vector2(f.pos.x,f.pos.z))))*Mathf.Rad2Deg,-45,45); f.rig.Active("arrow", f.atk >= 0 && !f.struck); } else h.atk = f.atk; if (f.rig.face) { f.rig.face.angry = f.aggro; f.rig.face.lookAt = f.aggro ? pp + Vector3.up * 1.55f : (Vector3?)null; } h.lookYaw = f.aggro && f.atk < 0 ? Mathf.Clamp(Mathf.DeltaAngle(f.heading, yawTo), -50, 50) : 0; h.Tick(dt, f.stag > 0 ? Vector3.zero : f.atk >= 0 ? (lunge > 0 ? vel * .4f : Vector3.zero) : real, f.heading, HumanAnim.Mode.Ground, !f.floor);
            }
        }
        static bool Clear(Foe f, Vector3 pp) { var a = f.pos + Vector3.up * 1.4f * f.scale; var d = pp + Vector3.up * 1.2f - a; return !Physics.Raycast(a, d.normalized, d.magnitude, 1); }
        static void Loose(Foe f, Vector3 pp)
        {
            var a = f.pos + Vector3.up * 1.42f * f.scale; var aim = pp + Vector3.up * 1.15f; var pv = G.player.mount ? G.player.mount.body.vel : G.player.body.vel; pv.y = 0; float v = 34, d = (aim - a).magnitude; aim += pv * (d / v) * 0.55f + Random.insideUnitSphere * d * 0.028f; var dir = (aim - a).normalized; dir = (dir + Vector3.up * (d / v * 9 * 0.5f / v)).normalized; Arrows.Fire(a + dir * 0.7f, dir * v, f.dmg, false); G.sfx.At(G.sfx.bow, a, 1, .95f, 60);
        }
        static void Bite(Foe f, Vector3 pp, float dist, float yawTo, float dy, float k = 1)
        {
            if (dist > f.reach + 0.75f || dy > 2.8f || Mathf.Abs(Mathf.DeltaAngle(f.heading, yawTo)) > (f.height > 2.4f ? 66 : 52) || !Clear(f, pp)) return; f.struck = true; if (f.beast) f.atk = Mathf.Max(f.atk, 0.66f); G.player.combat.Hurt(f.dmg * k * Random.Range(0.9f, 1.1f) * (f.beast ? 1 + 0.25f * G.sky.night : 1), f.pos);
        }
        /// 小地圖上的紅點
        public static void Dots(Hud h, float mx, float my, float S, float u, float v, float span) { foreach (var f in active) { if (f.Dead || f.asleep || f.dummy || !f.aggro && (f.pos - G.cam.focus).sqrMagnitude > 60 * 60) continue; float ix = ((f.pos.x + WorldMap.Half) / WorldMap.Size - u) / span + 0.5f, iy = 0.5f - ((f.pos.z + WorldMap.Half) / WorldMap.Size - v) / span; if (ix < 0.02f || ix > 0.98f || iy < 0.02f || iy > 0.98f) continue; h.Rect(mx + ix * S - 4, my + iy * S - 4, 8, 8, new Color(0.13f, 0.10f, 0.12f)); h.Rect(mx + ix * S - 3, my + iy * S - 3, 6, 6, new Color(0.9f, 0.18f, 0.18f)); } }
    }

    /// 盜匪營地與訓練木人
    public static class Camps
    {
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        public static SB Dummy()
        {
            var b = new SB(); b.Tint(0x8a6644); b.BoxB(0, -0.4f, 0, 0.16f, 1.7f, 0.16f, L.Plank); b.Box(0, 1.28f, 0, 1.25f, 0.12f, 0.12f, L.Plank); b.Tint(0xd8b870); b.Cyl(0, 0.75f, 0, 0.21f, 0.25f, 0.68f, 9, L.Thatch, L.Thatch); b.Cyl(0, 1.5f, 0, 0.15f, 0.13f, 0.32f, 8, L.Thatch, L.Thatch); b.Tint(0x6a4a30); b.Cyl(0, 0.95f, 0, 0.25f, 0.25f, 0.06f, 9, L.Leather); b.Cyl(0, 1.25f, 0, 0.26f, 0.26f, 0.06f, 9, L.Leather); b.Tint(0xa83038); b.Box(0, 1.1f, 0.245f, 0.18f, 0.18f, 0.02f, L.Flat); return b;
        }
        public static SB Tent(int c)
        {
            var b = new SB(); b.Tint(0x7a5a3c); for (int s = -1; s <= 1; s += 2) { b.Limb(V(-1.55f, -0.1f, s * 1.9f), V(0.12f, 2.35f, s * 1.9f), 0.08f, 0.08f, 0.07f, 0.07f, L.Plank); b.Limb(V(1.55f, -0.1f, s * 1.9f), V(-0.12f, 2.35f, s * 1.9f), 0.08f, 0.08f, 0.07f, 0.07f, L.Plank); } b.Limb(V(0, 2.2f, -2.1f), V(0, 2.2f, 2.1f), 0.08f, 0.08f, 0.08f, 0.08f, L.Plank);
            b.Tint(c); for (int s = -1; s <= 1; s += 2) { b.Double(V(s * 1.6f, 0, -1.9f), V(0, 2.25f, -1.9f), V(0, 2.25f, 0), V(s * 1.45f, 0, 0), L.Cloth); b.Double(V(s * 1.45f, 0, 0), V(0, 2.25f, 0), V(0, 2.25f, 1.9f), V(s * 1.6f, 0, 1.9f), L.Cloth); } b.Double(V(-1.5f, 0, -1.85f), V(-0.02f, 2.2f, -1.85f), V(0.02f, 2.2f, -1.85f), V(1.5f, 0, -1.85f), L.Cloth); b.solid = false; b.Tint(0x8a7458); b.Box(0.2f, 0.08f, -0.4f, 0.9f, 0.14f, 1.9f, L.Fur); b.solid = true; return b;
        }
        public static SB Fire()
        {
            var b = new SB(); b.solid = false; for (int i = 0; i < 9; i++) { float a = i * 0.698f; b.Tint(0x8a8680); b.Blob(Mathf.Cos(a) * 0.72f, 0.08f, Mathf.Sin(a) * 0.72f, 0.17f, 0.14f, 0.16f, 1, 0.15f, i, L.Rock); } b.Tint(0x5a4030); for (int i = 0; i < 5; i++) { float a = i * 1.257f; b.Limb(V(Mathf.Cos(a) * 0.55f, 0.02f, Mathf.Sin(a) * 0.55f), V(0, 0.42f, 0), 0.12f, 0.12f, 0.09f, 0.09f, L.Bark); } b.White(); b.Fire(0, 0.12f, 0, 0.75f, 15); b.Tint(0x6a4a32); for (int i = 0; i < 3; i++) { float a = i * 2.1f + 0.4f; b.Push(Mat.T(Mathf.Cos(a) * 2.4f, 0.22f, Mathf.Sin(a) * 2.4f) * Mat.RY(-a * 57.3f) * Mat.RX(90)); b.Cyl(0, -0.8f, 0, 0.22f, 0.2f, 1.6f, 7, L.Bark, L.Plank); b.Pop(); } return b;
        }
        public static SB Stakes()
        {
            var b = new SB(); b.Tint(0x7a5a3c); for (int i = 0; i < 7; i++) { float x = -2.1f + i * 0.7f, h = 1.9f + (i * 37 % 5) * 0.1f; b.BoxB(x, -0.5f, 0, 0.3f, h, 0.3f, L.Bark); b.Taper(V(x, h - 0.5f, 0), V(x, h - 0.05f, 0), 0.3f, 0.3f, 0.02f, 0.02f, L.Plank); } b.Box(0, 0.9f, 0.18f, 4.7f, 0.14f, 0.1f, L.Plank); return b;
        }
        public static SB Banner()
        {
            var b = new SB(); b.Tint(0x6a4a32); b.BoxB(0, -0.4f, 0, 0.12f, 4.6f, 0.12f, L.Plank); b.Box(0.5f, 3.95f, 0, 1.15f, 0.08f, 0.08f, L.Plank); b.solid = false; b.Tint(0x7a1c22); b.sway = 40; b.Double(V(0.1f, 2.2f, 0), V(0.1f, 3.9f, 0), V(1.0f, 3.9f, 0), V(1.0f, 2.5f, 0), L.Cloth); b.sway = 0; b.Tint(0xd8d0bc); b.Box(0.55f, 3.25f, 0, 0.3f, 0.3f, 0.05f, L.Flat); b.Box(0.55f, 3.02f, 0, 0.18f, 0.16f, 0.05f, L.Flat); return b;
        }
        public static SB Loot()
        {
            var b = new SB(); b.Tint(0x9a7248); b.BoxB(0, 0, 0, 1, 0.9f, 0.9f, L.Plank); b.BoxB(1.05f, 0, 0.2f, 0.8f, 0.7f, 0.8f, L.Plank); b.BoxB(0.2f, 0.9f, 0, 0.7f, 0.6f, 0.7f, L.Plank); b.Tint(0x7a5a3c); b.Cyl(-1.0f, 0, 0.1f, 0.38f, 0.38f, 0.95f, 9, L.Plank, L.Plank); return b;
        }
        public static void Build(List<Vector3> chests)
        {
            for (int c = 0; c < WorldMap.Camps.Count; c++)
            {
                var p = WorldMap.Camps[c]; Vector3 At(float a, float q) { float x = p.x + Mathf.Sin(a) * q, z = p.z + Mathf.Cos(a) * q; return V(x, WorldMap.Height(x, z), z); } float o = c * 1.3f; int[] col = { 0x9a8a68, 0x7a6a52, 0x8a5a48 }; WorldBuilder.Place("campfire", Fire, p);
                for (int i = 0; i < 4; i++) { float a = o + i * 1.35f; int k = i % 3; WorldBuilder.Place("tent" + k, () => Tent(col[k]), At(a, 9.5f), a * 57.3f + 180); } WorldBuilder.Place("loot", Loot, At(o + 0.68f, 9), o * 57); WorldBuilder.Place("cart", Structures.Cart, At(o + 5.5f, 11), o * 57 + 40); WorldBuilder.Place("bandflag", Banner, At(o + 5.1f, 8)); WorldBuilder.Place("bandflag", Banner, At(o + 5.9f, 13));
                for (int i = 0; i < 7; i++) { float a = o + i * 0.84f; WorldBuilder.Place("stakes", Stakes, At(a, 15.5f) - Vector3.up * 0.1f, a * 57.3f); } chests.Add(At(o + 2.02f, 9.5f));
            }
        }
    }
}
