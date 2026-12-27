using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    public struct Site { public Vector3 p; public float yaw, r; public int kind; }

    /// 路邊小景、傳說石碑，讓野外不再空曠
    public static class Wayside
    {
        public static readonly string[] Title = { "第一章　北山之石", "第二章　龍與少年", "第三章　銀帶河的誓約", "第四章　亡者甦醒", "第五章　斷劍之戰", "第六章　紅葉", "第七章　石之騎士", "第八章　古樹的夢", "第九章　巨石的歌", "第十章　霜牙守夜", "第十一章　無名者", "第十二章　王座之上" };
        public static readonly string[] Text = {
            "艾登還是牧羊人的時候，在北山迷了路。他聽見石頭說話，便把其中一塊揹下山。那塊石頭，如今壓在王城廣場的正中央。",
            "赤焰龍受傷墜落在這座山丘。沒有人敢靠近，只有艾登每天送水來。第三十天，龍低下了頭，讓他騎上去。",
            "守橋的家族發誓：只要銀帶河還在流，王城就不會陷落。燈塔的火，是他們點給出海的孩子看的。",
            "沉月湖原本是一座城。它的國王害怕死亡，向湖底許了願。願望成真了，於是整座城的人都再也死不了。",
            "亡者大軍渡河那一夜，石之騎士揮下巨劍，大地裂開。亡者退回湖裡，巨劍也斷成兩截，再也沒有人舉得動。",
            "戰後三天，修士在林子裡掩埋死者，血滲進了樹根。從那年起，這裡的楓葉一年四季都是紅的。",
            "他沒有名字，也不是人類造出來的。王國得救之後，他面向海跪下來，說要睡一會兒。那是三百年前的事。",
            "這棵樹記得每一個在樹下說過願望的人。據說把手放在樹幹上，會聽見自己小時候的聲音。",
            "每隔十九年，石頭會同時響起。觀星塔的學者算過日子：下一次，就是明年的冬至。",
            "北方的雪會走路。霜牙堡的士兵每晚數一次牆外的腳印，如果腳印朝著城裡來，就點燃烽火。",
            "這裡埋著沒有人認得的人。艾登每年都來，替每一塊石碑擦一次灰。他說：名字會消失，但有人記得就好。",
            "艾登晚年把劍留在天上的浮島，獨自騎龍往北飛去。他說，等石頭再響起的那一天，他會回來。" };
        static readonly PoiType[] Where = { PoiType.City, PoiType.DragonHill, PoiType.Lighthouse, PoiType.Ruins, PoiType.Battle, PoiType.Abbey, PoiType.Colossus, PoiType.GreatTree, PoiType.Circle, PoiType.Fort, PoiType.Graves, PoiType.Sky };
        static readonly string[] Small = { "「往王城的旅人：日落前進城，夜裡的骨頭不會讓路。」", "「這條路是麥溪村和金穗村一起鋪的，花了七個夏天。」", "「紀念送信人哈登。他送到了最後一封信。」", "「聽見長哨聲請抬頭，那是有人在叫龍。」", "「迷路的人請沿著燈走。點燈人每晚都會來。」", "「請不要拿走供品。狼群記得氣味。」", "「前方有巨魔。牠怕火，也怕被繞到背後。」", "「此地曾有村莊，名叫晨露。」" };

        static Vector3 At(float x, float z, float up = 0) { return new Vector3(x, WorldMap.Height(x, z) + up, z); }
        static Vector3 O(Site s, float x, float z) { var q = s.p + Quaternion.Euler(0, s.yaw, 0) * new Vector3(x, 0, z); return At(q.x, q.z); }

        /// 新增的村莊與地標
        public static bool Poi(Poi p, Vector3 c)
        {
            var r = new Rng((int)(p.x + p.z * 3)); float RoadYaw() { float best = 9, yw = 180; for (int i = 0; i < 24; i++) for (int k = 2; k < 9; k++) { float a = i * .2618f; if (WorldMap.RoadAt(p.x + Mathf.Sin(a) * k * 5, p.z + Mathf.Cos(a) * k * 5) > .6f && k < best) { best = k; yw = a * Mathf.Rad2Deg; } } return yw; }
            switch (p.type)
            {
                case PoiType.Willow: WorldBuilder.PlaceNear("well", Structures.Well, At(p.x + 8, p.z + 3), 0); WorldBuilder.Village(p, 17, 0, 21, 16, 72, 14); WorldBuilder.Pen(At(p.x - 74, p.z + 50)); return true;
                case PoiType.Mirror: WorldBuilder.PlaceNear("well", Structures.Well, At(p.x + 8, p.z + 3), 0); WorldBuilder.Village(p, 14, 0, 22, 16, 64, 14); Dock(p); return true;
                case PoiType.Antler: WorldBuilder.PlaceNear("well", Structures.Well, At(p.x + 8, p.z + 3), 0); WorldBuilder.Village(p, 14, 2, 23, 16, 66, 14); for (int i = 0; i < 5; i++) { float a = i * 1.257f; WorldBuilder.PlaceNear("drying", Drying, At(p.x + Mathf.Cos(a) * 14, p.z + Mathf.Sin(a) * 14), i * 72); } return true;
                case PoiType.Resin: WorldBuilder.PlaceNear("well", Structures.Well, At(p.x + 8, p.z + 3), 0); WorldBuilder.Village(p, 13, 2, 24, 16, 60, 13); for (int i = 0; i < 7; i++) WorldBuilder.PlaceNear("logs", WorldBuilder.Logs, At(p.x + 34 + i % 2 * 7, p.z - 28 + i * 8), i * 30); return true;
                case PoiType.Inn:
                    { float y = RoadYaw(); var q = Quaternion.Euler(0, y, 0); Vector3 I(float x, float z) { var v = c + q * new Vector3(x, 0, z); return At(v.x, v.z); } WorldBuilder.Place("c_tavern", Structures.Tavern, I(0, -12), y); WorldBuilder.PlaceNear("c_stable", Structures.Stable, I(-28, -6), y); WorldBuilder.PlaceNear("cart", Structures.Cart, I(20, 2), y + 60); WorldBuilder.PlaceNear("cart", Structures.Cart, I(-12, 8), y + 200); WorldBuilder.PlaceNear("lantern", Structures.Lantern, I(8, 9), y); WorldBuilder.PlaceNear("lantern", Structures.Lantern, I(-18, 9), y); WorldBuilder.PlaceNear("c_garden", Structures.Garden, I(24, -18), y); WorldBuilder.Place("house0_3", () => Structures.House(4, 0), I(27, -4), y - 30); return true; }
                case PoiType.Graves:
                    { float y = RoadYaw(); var q = Quaternion.Euler(0, y, 0); Vector3 I(float x, float z) { var v = c + q * new Vector3(x, 0, z); return At(v.x, v.z); } WorldBuilder.Place("mausoleum", Structures.Mausoleum, I(0, -26), y); for (int j = 0; j < 7; j++) for (int i = 0; i < 10; i++) { if (i == 4 || i == 5 || r.Chance(.16f)) continue; int k = r.Int(4); WorldBuilder.Place("grave" + k, () => Structures.Grave(k), I(-20 + i * 4.4f + r.Range(-.4f, .4f), -14 + j * 5.2f), y + r.Range(-6, 6)); } for (int i = 0; i < 8; i++) { float a = i * .785f + .3f; WorldBuilder.Place("deadtree", Structures.DeadTree, At(p.x + Mathf.Cos(a) * 34, p.z + Mathf.Sin(a) * 34), i * 70, r.Range(.9f, 1.5f)); } for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) WorldBuilder.PlaceNear("lantern", Structures.Lantern, I(s * 2.6f, -8 + k * 14), y + (s > 0 ? 180 : 0)); return true; }
                case PoiType.Battle:
                    WorldBuilder.Place("giantsword", Structures.GiantSword, c, 20); WorldBuilder.Place("swordtip", Structures.SwordTip, At(p.x + 46, p.z - 38), 130); for (int i = 0; i < 54; i++) { float a = r.Next() * 6.28f, q = r.Range(12, 92); int k = i < 26 ? 0 : i < 32 ? 1 : i < 42 ? 2 : 3; var v = At(p.x + Mathf.Cos(a) * q, p.z + Mathf.Sin(a) * q); WorldBuilder.PlaceIf("debris" + k, () => Structures.Debris(k), v, r.Next() * 360, 6.2f, .4f, 1.2f, r.Range(.9f, 1.25f)); } return true;
                case PoiType.Observatory: WorldBuilder.Place("observatory", Structures.Observatory, c, RoadYaw()); WorldBuilder.Place("house2_2", () => Structures.House(103, 2), At(p.x + 24, p.z - 10), 290); WorldBuilder.Place("c_garden", Structures.Garden, At(p.x - 20, p.z - 14), 40); return true;
            }
            return false;
        }
        static SB Drying() { var b = new SB(); b.Tint(0x7a5638); for (int s = -1; s <= 1; s += 2) { b.BoxB(s * 1.5f, -.3f, 0, .12f, 2.4f, .12f, L.Plank); } b.Box(0, 2.0f, 0, 3.3f, .1f, .1f, L.Plank); b.Box(0, .5f, 0, 3.3f, .1f, .1f, L.Plank); b.solid = false; b.Tint(0xa8845c); b.Double(new Vector3(-1.2f, .6f, 0), new Vector3(-1.0f, 1.95f, 0), new Vector3(1.0f, 1.95f, 0), new Vector3(1.2f, .6f, 0), L.Fur); b.White(); return b; }
        static void Dock(Poi p) { for (int i = 0; i < 48; i++) for (int s = 0; s < 2; s++) { float a = (s == 0 ? i : -i) * .131f + Mathf.PI; for (float q = 10; q < 150; q += 2) { float x = p.x + Mathf.Cos(a) * q, z = p.z + Mathf.Sin(a) * q; if (WorldMap.Height(x, z) > 1.1f) continue; bool deep = WorldMap.Height(x + Mathf.Cos(a) * 14, z + Mathf.Sin(a) * 14) < -1; if (!deep) break; WorldBuilder.Place("pier20", () => Structures.Pier(20), new Vector3(x - Mathf.Cos(a) * 4, .75f, z - Mathf.Sin(a) * 4), 90 - a * Mathf.Rad2Deg); return; } } }

        public static void Build()
        {
            int sm = 0; var r = new Rng(515);
            foreach (var s in WorldMap.Sites)
            {
                void L1(string key, System.Func<SB> f, float x, float z, float yaw, float sc = 1) { WorldBuilder.Place(key, f, O(s, x, z), s.yaw + yaw, sc); }
                switch (s.kind)
                {
                    case 0: L1("shrine", Structures.Shrine, 0, 0, 0); { var q = s.p; G.interacts.Add(new Interact { pos = () => q + Vector3.up, radius = 3, label = () => "祈禱", act = () => { if (G.player.combat.hp < Combat.MaxHp) G.player.combat.hp = Combat.MaxHp; G.hud.Say("你在神龕前靜靜站了一會兒，身上的傷口不再疼了。"); G.sfx.Play(G.sfx.chest, .25f, .8f); } }); } break;
                    case 1: FirePit.Spawn(O(s,0,0), s.yaw); L1("tent3", () => Camps.Tent(0x6a7a8a), -4.4f, -4.4f, 40); L1("tent4", () => Camps.Tent(0xa89a70), 4.4f, -4.6f, -36); L1("cart", Structures.Cart, 6.8f, 1.4f, 70); break;
                    case 2: { int v = r.Int(6); L1("house0_" + v, () => Structures.House(v + 1, 0), 0, -5, 0); L1("c_shed", Structures.Shed, 10, -5, -20); L1("c_garden", Structures.Garden, -9.5f, -2, 0); L1("c_garden", Structures.Garden, -9.5f, -8.5f, 0); L1("fieldfence", Structures.FieldFence, 0, 8.5f, 0); L1("fieldfence", Structures.FieldFence, -14, 0, 90); L1("hay", Structures.Hay, 8, 2.5f, 30); L1("scarecrow", Structures.Scarecrow, -9.5f, 3.5f, 10); L1("lantern", Structures.Lantern, 4.5f, 1.5f, 200); break; }
                    case 3: L1("ruintower", Structures.RuinTower, 0, 0, r.Next() * 360); break;
                    case 4: L1("brokencart", Structures.BrokenCart, 0, 0, r.Range(-40, 40)); break;
                    case 5: { L1("stele0", () => Structures.Stele(false), 0, 0, 0); string t = Small[sm++ % Small.Length]; var q = s.p; G.interacts.Add(new Interact { pos = () => q + Vector3.up, radius = 2.8f, label = () => "閱讀路碑", act = () => { G.hud.Read("路碑", t, ""); G.sfx.Play(G.sfx.page, .5f); } }); break; }
                    default: WorldBuilder.PlaceNear("reststop",Structures.RestStop,s.p,s.yaw,4.6f,.55f,.27f,34); break;
                }
            }
            // 艾登編年史：十二塊會發光的石碑
            Physics.SyncTransforms();
            for (int i = 0; i < 12; i++)
            {
                var p = WorldMap.Get(Where[i]); Vector3 at = default; float yaw = 0; bool ok = false;
                if (p.type == PoiType.City) { at = At(p.x - 8.5f, p.z - 27); yaw = 196; ok = true; }
                else if (p.type == PoiType.Sky) { for (int k = 0; k < 40 && !ok; k++) { float a = k * .7f, q = 12 + k; var v = p.Pos + new Vector3(Mathf.Cos(a) * q, 30, Mathf.Sin(a) * q); if (Physics.Raycast(v, Vector3.down, out var hit, 60, 1) && hit.normal.y > .93f && Mathf.Abs(hit.point.y - p.y) < 3) { at = hit.point; ok = true; yaw = 200; } } }
                else for (int k = 0; k < 160 && !ok; k++) { float a = k * 2.4f, q = p.r * (.34f + .93f * (k / 160f)); at = At(p.x + Mathf.Cos(a) * q, p.z + Mathf.Sin(a) * q); var bounds = new Layout.Lot {x=at.x,z=at.z,hx=1.65f,hz=1.65f,c=1};
                    bool blocked=Layout.Hit(bounds,1)>=0;
                    if(!blocked) foreach(var other in Layout.Lots)
                        if((other.key=="circle" || other.key=="fort") && Layout.Clash(bounds,other,1)){blocked=true;break;}
                    if(blocked || at.y < 1.5f || WorldMap.RoadAt(at.x, at.z) > .1f || WorldMap.Normal(at.x, at.z).y < .95f || Physics.CheckSphere(at + Vector3.up * 2.4f, 2, 1)) continue; ok = true; yaw = Mathf.Atan2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Rad2Deg; }
                if (!ok) { Debug.LogWarning("[中世紀] 石碑沒有位置 " + p.name); continue; }
                WorldBuilder.Place("stele1", () => Structures.Stele(true), at, yaw); int id = i; var w = at; Steles[i] = at;
                G.interacts.Add(new Interact { pos = () => w + Vector3.up, radius = 3.4f, label = () => "閱讀石碑", act = () => { bool first = (G.hud.save.lore >> id & 1) == 0; G.hud.save.lore |= 1L << id; int n = 0; for (int k = 0; k < 12; k++) if ((G.hud.save.lore >> k & 1) == 1) n++; G.hud.Read("艾登編年史　" + Title[id], Text[id], "已找到 " + n + " / 12"); G.sfx.Play(G.sfx.stone, .5f, .8f); if (first) G.sfx.Play(G.sfx.discover, .5f); if (first) { G.hud.save.coins += 25; if (n == 12) G.hud.Toast("你讀完了整部艾登編年史"); } } });
            }
        }
        public static readonly Vector3[] Steles = new Vector3[12];
    }

    /// 在道路上往來的旅人、商隊與騎士
    public class Travelers : MonoBehaviour
    {
        class Unit { public Transform t; public Rig rig, horse; public HumanAnim ha; public QuadAnim qa; public Transform seat; public float side, back, speed; public Vector3 pos; public float heading; }
        class Party { public List<Unit> u = new List<Unit>(); public int road; public float at, dir = 1, speed, talk; public bool on, armed; public string[] lines; }
        readonly List<Party> all = new List<Party>(); int tick;
        static readonly string[] Mer = { "我從銀鷗港一路走來，鞋底都磨平了。", "聽說十字路旅店的燉肉是全王國最好的。", "這馱馬比我還聰明，牠知道哪裡有水。", "路邊的神龕很靈，受傷了就去站一會兒。", "鏡湖村的魚、鹿角村的皮、松脂村的木頭，我什麼都賣。", "你去過斷劍原嗎？那把劍比教堂還高。" };
        static readonly string[] Kni = { "讓路，騎士團巡邏。", "東南邊有盜匪的營火，小心點。", "霜牙堡缺人手，會用劍的都歡迎。", "看見骸骨站起來就別猶豫，直接砍。" };
        static readonly string[] Pil = { "我要走去看十二塊石碑，這是第三塊。", "觀星塔的老人說，明年冬至石頭會唱歌。", "走路很慢，但是看得清楚。", "無名墓園晚上有藍色的火，我看見了。" };

        public void Populate()
        {
            var r = new Rng(909); int[] tops = { 0xa85a48, 0x5a7aa8, 0x6a8a52, 0xb89048 }, coat = { 0x9a5a38, 0x5a4a44, 0xb8a898, 0x6a4028 }; var folk = new RigDef[6]; for (int i = 0; i < 6; i++) folk[i] = Models.Human(new Look { female = i % 3 == 1, dress = i % 3 == 1, top = tops[i % 4], pants = 0x5a4a3c, bag = true, hat = i % 2 == 0 ? 1 : 3, beard = i % 3 == 0 ? 2 : 0, cape = i % 3 == 2 ? 0x5a5a48 : -1, hair = 0x5a3a24, trim = 0xb89a60 });
            var knight = Models.Human(new Look { armor = 3, hat = 2, tabard = 0x3f5c90, trim = 0xe8dcb0, weapon = Weapon.Sword, emblem = 1, shield = 0x3f5c90, shield2 = 0xe8dcb0 }); var horse = new RigDef[4]; for (int i = 0; i < 4; i++) horse[i] = Models.Horse(coat[i], 0x2e2220, true);
            for (int i = 0; i < 11; i++)
            {
                int k = i % 4; var p = new Party { road = -1, speed = k == 2 ? 3.4f : k == 3 ? 1.6f : 1.35f, lines = k == 3 ? Kni : k == 0 ? Pil : Mer, armed = k == 3 };
                if (k == 0) { p.u.Add(Walker(folk[r.Int(6)], .4f, 0)); if (r.Chance(.6f)) p.u.Add(Walker(folk[r.Int(6)], -.7f, -.5f)); } else if (k == 1) { p.u.Add(Walker(folk[r.Int(6)], .7f, 0)); p.u.Add(Rider(horse[r.Int(4)], null, -.5f, -1.2f, true)); } else if (k == 2) p.u.Add(Rider(horse[r.Int(4)], folk[r.Int(6)], 0, 0, false)); else for (int j = 0; j < 2 + i % 3; j++) p.u.Add(Rider(horse[(i + j) % 4], knight, j % 2 == 0 ? -1.0f : 1.0f, -(j / 2) * 3.4f, false));
                var ld = p.u[0]; foreach (var u in p.u) u.t.gameObject.SetActive(false); all.Add(p);
                G.interacts.Add(new Interact { pos = () => ld.t.position, radius = 3f, label = () => p.on && p.talk <= 0 ? "交談" : null, act = () => { p.talk = 4.5f; if (ld.rig != null && ld.rig.face) ld.rig.face.talk = 3.8f; G.hud.Say(p.lines[Random.Range(0, p.lines.Length)]); G.sfx.Play(G.sfx.talk, .45f, Random.Range(.9f, 1.2f)); } });
            }
        }
        /// 測試用：把一隊騎士放到指定的路上
        Unit Walker(RigDef d, float side, float back) { var u = new Unit { rig = d.Spawn("旅人", G.mat, transform), side = side, back = back }; u.t = u.rig.root; u.ha = new HumanAnim(u.rig); foreach (var h in new[] { "heldR", "shieldH" }) u.rig.Active(h, false); G.SetLayer(u.t, G.LayerActor); return u; }
        Unit Rider(RigDef hd, RigDef d, float side, float back, bool pack)
        {
            var u = new Unit { horse = hd.Spawn("馬", G.mat, transform), side = side, back = back }; u.t = u.horse.root; bool kn = d != null && d.Id("shieldH") >= 0; Models.Barding(u.horse, kn, false, kn, false, kn); u.qa = new QuadAnim(u.horse, .17f); if (pack) { var b = new SB(); b.ts = 1; for (int s = -1; s <= 1; s += 2) { b.Tint(0xa88058); b.Box(s * .48f, .22f, -.1f, .34f, .5f, .8f, L.Plank); } b.Tint(0x8a6a50); b.Blob(0, .62f, -.1f, .42f, .26f, .55f, 1, .12f, 2, L.Cloth); var g = new GameObject("貨物"); g.transform.SetParent(u.horse.t["body"], false); g.AddComponent<MeshFilter>().sharedMesh = b.Build("貨物"); g.AddComponent<MeshRenderer>().sharedMaterial = G.mat; }
            if (d != null) { var s = new GameObject("seat").transform; s.SetParent(u.horse.t["body"], false); s.localPosition = new Vector3(0, .46f, -.04f); u.rig = d.Spawn("騎士", G.mat, s); u.rig.root.localPosition = new Vector3(0, -.94f, 0); u.ha = new HumanAnim(u.rig); foreach (var h in new[] { "heldR", "shieldH" }) u.rig.Active(h, false); }
            G.SetLayer(u.t, G.LayerActor); return u;
        }
        static Vector3 P(int road, float at, out Vector3 dir) { var l = WorldMap.RoadLines[road]; int i = Mathf.Clamp((int)at, 0, l.Count - 2); float f = Mathf.Clamp01(at - i); dir = (l[i + 1] - l[i]); return Vector3.Lerp(l[i], l[i + 1], f); }

        void Update()
        {
            if (!G.Ready) return; float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; tick++; var f = G.cam.focus; var cam = G.cam.cam.transform; bool night = G.sky.night > .5f;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i]; if (p.talk > 0) p.talk -= dt;
                if ((tick + i * 5) % 30 == 0)
                {
                    float d = p.on ? (p.u[0].pos - f).magnitude : 1e9f; bool stay = d < 230 && !(night && !p.armed && d > 90);
                    if (!stay)
                    {
                        bool was = p.on; p.on = false; if (!night || p.armed) for (int t = 0; t < 24; t++) { int rd = Random.Range(0, WorldMap.RoadLines.Count); var l = WorldMap.RoadLines[rd]; int k = Random.Range(2, l.Count - 3); var q = l[k]; float e = (q - f).magnitude; if (e < 70 || e > 205 || e < 150 && Vector3.Dot((q - cam.position).normalized, cam.forward) > .4f) continue; bool clash = false; foreach (var o in all) if (o != p && o.on && (o.u[0].pos - q).sqrMagnitude < 45 * 45) clash = true; if (clash) continue; p.on = true; p.road = rd; p.at = k; p.dir = Random.value < .5f ? 1 : -1; foreach (var u in p.u) u.pos = Vector3.zero; break; }
                        if (p.on != was) foreach (var u in p.u) u.t.gameObject.SetActive(p.on);
                    }
                }
                if (p.on) Move(p, dt);
            }
        }
        void Move(Party p, float dt)
        {
            var toP = G.player.transform.position - p.u[0].pos; bool block = toP.magnitude < 3.2f && Vector3.Dot(toP.normalized, Quaternion.Euler(0, p.u[0].heading, 0) * Vector3.forward) > .5f; float sp = p.talk > 0 || block ? 0 : p.speed; P(p.road, p.at, out var seg); p.at += p.dir * sp * dt / Mathf.Max(.5f, seg.magnitude); int n = WorldMap.RoadLines[p.road].Count; if (p.at < 1.5f || p.at > n - 2.5f) { p.dir = -p.dir; p.at = Mathf.Clamp(p.at, 1.6f, n - 2.6f); }
            float i0 = p.road * 3.7f;
            foreach (var u in p.u)
            {
                var c = P(p.road, p.at + p.dir * u.back / Mathf.Max(.5f, seg.magnitude), out var d); d *= p.dir; d.y = 0; d.Normalize(); var right = new Vector3(d.z, 0, -d.x); var q = c + right * (1.7f + u.side); q.y = Mathf.Max(WorldMap.Height(q.x, q.z), WorldMap.Height(c.x, c.z) < c.y - .7f ? c.y : -99); if (u.pos == Vector3.zero || (q - u.pos).sqrMagnitude > 100) { u.pos = q; u.heading = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
                var prev = u.pos; u.pos = Vector3.Lerp(u.pos, q, 1 - Mathf.Exp(-3 * dt)); u.pos.y = Mathf.Lerp(prev.y, q.y, 1 - Mathf.Exp(-9 * dt)); var mv = u.pos - prev; mv.y = 0; float v = mv.magnitude / dt; u.speed = Mathf.Lerp(u.speed, v, 1 - Mathf.Exp(-8 * dt)); u.heading = Mathf.MoveTowardsAngle(u.heading, p.talk > 0 && u.horse == null ? Mathf.Atan2(toP.x, toP.z) * Mathf.Rad2Deg : mv.magnitude > .002f ? Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg : u.heading, 160 * dt); var rot = Quaternion.Euler(0, u.heading, 0);
                u.t.SetPositionAndRotation(u.pos, rot); if (u.qa != null) { u.qa.Tick(dt, u.speed, u.heading, true); Horse.Life(u.horse, u.qa, dt, u.speed, u.heading, i0 + u.back); if (u.ha != null) { u.ha.Tick(dt, rot * Vector3.forward * u.speed, u.heading, HumanAnim.Mode.Ride, false); } } else { u.ha.idle = p.talk > 0 ? "Talk" : "Idle"; u.ha.Tick(dt, rot * Vector3.forward * u.speed, u.heading, HumanAnim.Mode.Ground, true); }
            }
        }
    }
}
