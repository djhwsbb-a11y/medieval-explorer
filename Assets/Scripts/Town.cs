using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 王城居民：各自有工作與作息，沿著街道走動
    public class Town : MonoBehaviour
    {
        enum Role { Walk, Seller, Talk, Smith, Train, Patrol, Guard, Sit, Pray, Dance, Kid, Work, Pickpocket }
        class Cit
        {
            public GateWatch watch; public Rig rig; public Transform t; public HumanAnim ha; public Role role; public int node = -1, prev = -1, seed; public Vector3 pos, goal, home; public float yaw, heading, speed = 1.3f, cur, wait, talk, lat, h0 = 6, h1 = 21, next, busy = -1, acc; public float rank; public bool selected, active, hit; public string idle = "Idle"; public string[] lines; public Lamps.Lamp lamp; public GameObject torch; public Cit lead; public bool here = true, shadow = true, hid;
        }
        readonly List<Cit> all = new List<Cit>(); Vector3 c; int tick; static Mesh crate, barrow, torchM;

        static readonly string[] CityT = { "歡迎來到艾登堡。這裡的每一塊石頭，都是初代國王艾登帶人從北山拖下來的。", "你從外地來的吧？先去廣場看看噴泉上的銅騎士，那就是艾登王。", "國王很久沒有上城牆了。有人說他在等北方的消息。", "我爺爺說，城堡底下還有一座更老的城。", "夜裡十點鐵閘就落下了，記得提早回城。骨頭會自己站起來。", "西邊那條河叫銀帶河，當年擋住了亡者大軍。", "聽說有人在天上的浮島看過艾登王的劍。", "東岸那尊跪著的石巨人，傳說是替王國守門守到睡著的騎士。", "修道院的楓葉一年四季都是紅的。修士說那是紀念斷劍之戰的血。", "想找工作就去公會大廳，屋頂掛藍旗和紅旗那間。", "赤焰龍？牠以前是艾登王的坐騎，現在只讓牠看得上的人騎。" };
        static readonly string[] SellT = { "來看看！今天早上才從金穗村運來的！", "銀鷗港的魚，再不買就要臭了……我是說，要賣完了！", "這塊布是霜牙堡的羊毛織的，冬天不怕冷。", "三枚銅幣，不能再少了。好吧，兩枚。", "蘋果！又脆又甜！龍都愛吃！", "你身上的盔甲該補了，去東邊找鐵匠布蘭。" };
        static readonly string[] SmithT = { "讓開一點，火星會燙到你。", "鐵砧礦鎮的鐵，敲起來聲音就是不一樣。", "好劍要折十二次，再淬一次火。急不來。", "上個月我替龍打了一副頸甲。你沒聽錯，替龍。" };
        static readonly string[] GuardT = { "保持秩序，旅人。", "城裡可以帶劍，但請別對著人揮。", "北邊的哨站三天沒有回報了，隊長很擔心。", "亡者之王在沉月湖醒來那年，我還是新兵。", "城堡大門白天開放，見到國王記得行禮。" };
        static readonly string[] TrainT = { "腳步！先練腳步再練劍！", "教官說，盾牌要舉到眼睛下面，才看得見敵人。", "我想加入霜牙堡的守軍，那裡才有真正的仗。" };
        static readonly string[] KidT = { "抓不到我！", "你有龍嗎？可以給我摸嗎？", "媽媽說晚上不可以出城。", "我長大要當騎士！" };
        static readonly string[] TavT = { "敬艾登王！敬今天的酒！", "我在霧沼看過綠色的火。它會跟著你走。", "巨石陣每隔十九年會響一次，明年就是了。", "再來一杯！算他的！", "唱一首《斷劍》吧，唱到最後一段我就會哭。" };
        static readonly string[] PrayT = { "願光照亮你的路。", "鐘塔的鐘是用敵人的劍熔成的。", "……", "請小聲一點，孩子。" };
        static readonly string[] FarmT = { "今年的麥子長得好，風車日夜都在轉。", "王城的人一天要吃掉三車麵粉呢。", "別踩到麥子啊！", "看天色，晚點可能會下雨。" };

        public void Populate()
        {
            all.Clear(); c = WorldMap.Get(PoiType.City).Pos; var r = new Rng(4242); Meshes(); int[] tops = { 0xa85a48, 0x5a7aa8, 0x6a8a52, 0xb89048, 0x86649a, 0x4a7a7a, 0xc0b090, 0x7a3848, 0x38506a, 0x8a7a5a }, hair = { 0x5a3a24, 0x2e2420, 0xb06a30, 0xd8b060, 0x8a8a8a, 0x3a2a20 }, skin = { 0xf0c8a0, 0xe0b088, 0xb8845c, 0x8a5c40, 0xecc09a };
            var folk = new RigDef[20]; for (int i = 0; i < folk.Length; i++) { bool f = i % 2 == 0; folk[i] = Models.Human(new Look { dress = f && i % 6 != 4, female = f, apron = f && i % 4 == 0, top = tops[(i * 3) % 10], pants = i % 4 == 1 ? 0x4a5058 : 0x5a4a3c, hair = hair[(i * 5 + 1) % 6], skin = skin[(i * 3) % 5], hat = f ? (i % 8 == 6 ? 3 : 0) : i % 10 == 1 ? 1 : i % 10 == 5 ? 7 : i % 10 == 9 ? 3 : 0, trim = i % 3 == 0 ? 0xd8c8a0 : 0xb89a60, beard = f ? 0 : i % 3 == 0 ? 2 : i % 4 == 1 ? 1 : 0, hairStyle = f ? 1 : i % 7 == 3 ? 1 : 0, bag = i % 5 == 2, armor = i % 9 == 5 ? 1 : 0, bulk = f ? 0.94f : 0.98f + i % 4 * 0.03f, cape = i % 7 == 3 ? 0x6a5a48 : -1 }); }
            var noble = new[] { Models.Human(new Look { dress = true, female = true, top = 0x7a2048, trim = 0xe8c860, hair = 0xd8b060, hairStyle = 1, cape = 0x4a1430 }), Models.Human(new Look { top = 0x24406a, trim = 0xe8c860, hat = 7, cape = 0x24304a, beard = 1, hair = 0x3a2a20, boots = 0x2a2020 }), Models.Human(new Look { dress = true, female = true, top = 0x2f6a5a, trim = 0xe8dcb0, hair = 0x2e2420, hairStyle = 1 }) };
            var priest = Models.Human(new Look { top = 0xe8e0cc, tabard = 0xf4ecdc, trim = 0xd8a840, emblem = 0, beard = 2, hair = 0xb8b8b8, hat = 3, cape = 0xd8ccb0 }); var guard = Models.Human(Gear.Outfit(7)); var soldier = Models.Human(new Look { armor = 2, hat = 2, tabard = 0x3f5c90, trim = 0xe8dcb0, weapon = Weapon.Sword, emblem = 1, hair = 0x4a3020 }); var smith = Models.Human(new Look { armor = 1, top = 0x6a5a4a, weapon = Weapon.Hammer, beard = 2, hair = 0x3a2a20, bulk = 1.08f, skin = 0xd8a880 }); var kid = new[] { Models.Human(new Look { top = 0x5a7aa8, hair = 0x6a4228 }), Models.Human(new Look { dress = true, female = true, top = 0xc87a50, hair = 0xb06a30 }), Models.Human(new Look { top = 0x8a9a4a, hair = 0x2e2420, skin = 0xb8845c }) };
            // 路人
            for (int i = 0; i < 60; i++) { bool n = i % 9 == 4; var k = Spawn(n ? noble[i / 9 % 3] : folk[r.Int(20)], Role.Walk, r); k.node = r.Int(CityPlan.Nodes.Count); k.lat = r.Range(-1, 1); k.speed = n ? 1.05f : r.Range(1.15f, 1.55f); if (n) k.ha.walk = "WalkF"; k.pos = Node(k.node, k.lat); k.goal = k.pos; k.lines = CityT; k.h0 = r.Range(5.5f, 8.5f); k.h1 = r.Range(19.5f, 23.5f); if (!n && i % 6 == 1) { k.ha.walk = "Carry"; k.speed = 1.15f; Prop(k.rig.t["torso"], crate, new Vector3(0, -0.05f, 0.40f), Quaternion.identity); } else if (!n && i % 11 == 3) { k.ha.walk = "Push"; k.speed = 1.0f; Prop(k.t, barrow, new Vector3(0, 0, 0.95f), Quaternion.identity); } }
            // 攤販
            int m = 0; for (int i = 0; i < 20; i++) { float a = i * 18 + 9, mm = a % 90; if (mm < 22 || mm > 68) continue; Seller(a, 29, m++, folk, r); } for (int i = 0; i < 4; i++) Seller(i * 90 + 45, 20, m++, folk, r);
            // 三五成群聊天
            for (int g = 0, t = 0; g < 13 && t < 400; t++) { int nd = r.Int(CityPlan.Nodes.Count); var N = CityPlan.Nodes[nd]; if (N.p.magnitude < 14) continue; float lat = N.half > 6 ? r.Range(.55f, .8f) * (r.Chance(.5f) ? 1 : -1) : r.Range(-.3f, .3f); var q = Node(nd, lat); if (Physics.CheckSphere(q + Vector3.up * 1.1f, 1.1f, 1)) continue; g++; int n = 2 + r.Int(3); float a0 = r.Next() * 6.28f; for (int i = 0; i < n; i++) { float a = a0 + i * 6.283f / n; var k = Spawn(r.Chance(.12f) ? noble[r.Int(3)] : folk[r.Int(20)], Role.Talk, r); var o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (0.55f + n * .10f); k.pos = Gnd(q + o); k.yaw = k.heading = Mathf.Atan2(-o.x, -o.z) * Mathf.Rad2Deg + r.Range(-14, 14); k.idle = i == 0 ? "Talk" : r.Chance(.5f) ? "FoldArms" : "Idle"; k.lines = CityT; k.h0 = 7; k.h1 = 21.5f; } }
            // 長椅
            for (int i = 0; i < 8; i++) { if (i % 3 == 2) continue; float a = i * 45 + 22.5f; var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad)); for (int j = 0; j < 1 + i % 2; j++) Seat(folk[r.Int(20)], c + dir * 11.5f + new Vector3(-dir.z, 0, dir.x) * (j * 1.0f - (i % 2) * .5f), Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, .454f, i % 2 == 0 ? "Sit" : "SitTalk", CityT, 8, 20, r); }
            // 酒館：傍晚最熱鬧
            { var o = c + new Vector3(60, 0, -218); var rot = Quaternion.Euler(0, -90, 0); for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) for (int j = -1; j <= 1; j += 2) { if (r.Chance(.22f)) continue; var l = new Vector3(-6 + i * 4.4f + j * .55f, 0, 9 + i % 2 * 2.4f + s * .95f); Seat(r.Chance(.2f) ? soldier : folk[r.Int(20)], o + rot * l, -90 + (s > 0 ? 180 : 0), .46f, r.Chance(.6f) ? "SitTalk" : "Sit", TavT, r.Range(10, 17), 26.5f, r); } for (int i = 0; i < 4; i++) { var k = Spawn(folk[r.Int(20)], Role.Dance, r); k.pos = Gnd(o + rot * new Vector3(-3 + i * 2.2f, 0, 15 + i % 2)); k.yaw = k.heading = r.Next() * 360; k.idle = "Dance"; k.lines = TavT; k.h0 = 18; k.h1 = 25.5f; } }
            // 鐵匠
            { var o = c + new Vector3(172, 0, -62); var rot = Quaternion.Euler(0, 200, 0); var k = Spawn(smith, Role.Smith, r); k.pos = Gnd(o + rot * new Vector3(1.45f, 0, -1.2f)); k.yaw = k.heading = 200 - 90; k.lines = SmithT; k.h0 = 6.5f; k.h1 = 21; k = Spawn(folk[1], Role.Talk, r); k.pos = Gnd(o + rot * new Vector3(2.2f, 0, 1.8f)); k.yaw = k.heading = 200 + 90; k.idle = "Interact"; k.lines = SmithT; k.h1 = 20; }
            // 訓練場
            { var o = c + new Vector3(168, 0, 112); for (int i = 0; i < 4; i++) { var k = Spawn(soldier, Role.Train, r); k.pos = Gnd(o + new Vector3(-12 + i * 5, 0, 4 - 1.25f)); k.yaw = k.heading = 0; k.lines = TrainT; k.h0 = 7; k.h1 = 18; k.next = r.Next() * 2; } for (int p = 0; p < 2; p++) for (int s = -1; s <= 1; s += 2) { var k = Spawn(soldier, Role.Train, r); k.pos = Gnd(o + new Vector3(-6 + p * 11, 0, -9 + s * 1.05f)); k.yaw = k.heading = s > 0 ? 180 : 0; k.lines = TrainT; k.h0 = 7; k.h1 = 18; k.next = s > 0 ? 0 : 1.1f; } var cap = Spawn(guard, Role.Guard, r); cap.pos = Gnd(o + new Vector3(1, 0, -3)); cap.yaw = cap.heading = 0; cap.lines = TrainT; cap.h0 = 7; cap.h1 = 18; }
            // 衛兵：城門、城堡、城牆、王座廳
            foreach (var g in new[] { new Vector4(-7.5f, 0, -276, 180), new Vector4(7.5f, 0, -276, 180), new Vector4(276, 0, 7.5f, 90), new Vector4(276, 0, -7.5f, 90), new Vector4(-6.5f, 20, 77, 180), new Vector4(6.5f, 20, 77, 180), new Vector4(-4.5f, 24, 134, 180), new Vector4(4.5f, 24, 134, 180), new Vector4(-7, 26, 176, 180), new Vector4(7, 26, 176, 180), new Vector4(-4.5f, 1, 30, 180), new Vector4(4.5f, 1, 30, 180), new Vector4(-4.5f, 8, 47, 180), new Vector4(4.5f, 8, 47, 180), new Vector4(-4.5f, 15, 64.5f, 180), new Vector4(4.5f, 15, 64.5f, 180) }) { var k = Spawn(guard, Role.Guard, r); k.pos = Gnd(c + new Vector3(g.x, g.y, g.z), 5); k.yaw = k.heading = g.w; k.lines = GuardT; k.h0 = 0; k.h1 = 30; }
            foreach(var watch in GateWatch.posts)
            {
                var keeper=Spawn(guard,Role.Guard,r,1);
                keeper.watch=watch;keeper.pos=watch.post;
                keeper.heading=keeper.yaw=Quaternion.LookRotation(-watch.normal).eulerAngles.y;
                keeper.h0=0;keeper.h1=25;keeper.lines=GateWatch.Lines;
                keeper.rig.Active("heldR",false);keeper.rig.Active("shieldH",false);
                keeper.rig.Active("shieldB",true);
            }
            // 巡邏隊
            for (int i = 0; i < 7; i++) { Cit ld = null; int nd = r.Int(CityPlan.Nodes.Count); for (int j = 0; j < 2; j++) { var k = Spawn(guard, Role.Patrol, r); k.node = nd; k.lat = .35f - j * .7f; k.pos = Node(nd, k.lat); k.goal = k.pos; k.lines = GuardT; k.h0 = 0; k.h1 = 30; k.speed = 1.3f; if (j == 0) { ld = k; k.torch = Prop(k.rig.t["handL"], torchM, BodyMesh.GripL, Quaternion.Euler(94, 0, 0)); k.lamp = G.lamps.Add(k.pos, 15, new Color(1.4f, 0.82f, 0.38f), false); k.lamp.follow = k.torch.transform; k.lamp.power = 0; k.torch.SetActive(false); } else k.lead = ld; } }
            // 小孩
            for (int i = 0; i < 9; i++) { var k = Spawn(kid[i % 3], Role.Kid, r, .64f); k.node = r.Int(CityPlan.Nodes.Count); if (CityPlan.Nodes[k.node].p.magnitude > 150) k.node = CityPlan.Nodes.Count - 1 - r.Int(12); k.pos = Node(k.node, 0); k.goal = k.pos; k.speed = 3.4f; k.lines = KidT; k.h0 = 8; k.h1 = 19; }
            // 教堂
            { var o = c + new Vector3(-176, 0, 0); var rot = Quaternion.Euler(0, 90, 0); var k = Spawn(priest, Role.Pray, r); k.pos = Gnd(o + rot * new Vector3(0, 2, -21.2f), 3); k.yaw = k.heading = 90; k.idle = "Talk"; k.lines = PrayT; k.h0 = 6; k.h1 = 22; for (int i = 0; i < 9; i++) { k = Spawn(folk[r.Int(20)], Role.Pray, r); k.pos = Gnd(o + rot * new Vector3((i % 2 * 2 - 1) * (2.6f + i % 3 * 1.1f), 2, -14.6f + i / 2 * 7.6f - 2.2f), 3); k.yaw = k.heading = 90 + 180; k.idle = i % 3 == 0 ? "Kneel" : "Idle"; k.lines = PrayT; k.h0 = r.Range(6, 11); k.h1 = r.Range(17, 21); } }
            // 園丁與後院
            int gd = 0; foreach (var it in CityPlan.Built) { if (it.key != "c_garden" || gd >= 9) continue; if (r.Chance(.55f)) continue; gd++; var k = Spawn(folk[r.Int(20)], Role.Work, r); var f = Quaternion.Euler(0, it.yaw, 0); k.pos = Gnd(c + new Vector3(it.x, it.y, it.z) + f * new Vector3(r.Range(-1.4f, 1.4f), 0, 1.25f)); k.yaw = k.heading = it.yaw + (r.Chance(.5f) ? 0 : 180); k.idle = new[] { "Water", "Seed", "Harvest" }[gd % 3]; k.lines = FarmT; k.h1 = 18; }
            // 田裡的農夫
            foreach (var pt in new[] { PoiType.Plains, PoiType.Village }) { var p = WorldMap.Get(pt); int need = pt == PoiType.Plains ? 14 : 8; for (int t = 0; t < 900 && need > 0; t++) { float a = r.Next() * 6.28f, q = r.Range(p.r * .95f, p.r * 1.9f), x = p.x + Mathf.Cos(a) * q, z = p.z + Mathf.Sin(a) * q; if (WorldMap.W1At(x, z).b < 100 || WorldMap.RoadAt(x, z) > .05f) continue; need--; var k = Spawn(folk[1 + 2 * r.Int(10)], Role.Work, r); k.pos = new Vector3(x, WorldMap.Height(x, z), z); k.yaw = k.heading = r.Next() * 360; k.idle = need % 3 == 0 ? "Seed" : "Harvest"; k.lines = FarmT; k.h0 = 6; k.h1 = 18.5f; } }
            foreach (var k in all) { k.home = k.pos; k.t.position = k.pos; k.t.rotation = Quaternion.Euler(0, k.heading, 0); k.ha.idle = k.idle; k.t.gameObject.SetActive(false); }
        }
        void Seller(float a, float rr, int i, RigDef[] folk, Rng r) { float q = a * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)); var k = Spawn(folk[r.Int(20)], Role.Seller, r); k.pos = Gnd(c + dir * (rr + 1.45f)); k.yaw = k.heading = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg; k.idle = i % 3 == 0 ? "Talk" : i % 3 == 1 ? "Rail" : "FoldArms"; k.lines = SellT; k.h0 = r.Range(6, 8); k.h1 = r.Range(18.5f, 21); }
        void Seat(RigDef d, Vector3 p, float yaw, float h, string idle, string[] lines, float h0, float h1, Rng r) { var k = Spawn(d, Role.Sit, r); k.pos = p; k.pos.y = WorldMap.Height(p.x, p.z); k.pos-=Quaternion.Euler(0,yaw,0)*Vector3.forward*.038f; k.ha.seatHeight=h; k.ha.seatBlend=1; k.yaw = k.heading = yaw; k.idle = idle; k.lines = lines; k.h0 = h0; k.h1 = h1; }

        Cit Spawn(RigDef d, Role role, Rng r, float sc = 0)
        {
            bool arm = role == Role.Guard || role == Role.Patrol, tool = role == Role.Smith || role == Role.Train; var k = new Cit { rig = d.Spawn("居民", G.mat, transform), role = role, seed = r.Int(1000), lines = CityT }; k.t = k.rig.root; k.ha = new HumanAnim(k.rig) { guard = arm }; k.ha.onStep = rn => { G.sfx.Step(k.pos, true, .30f + .25f * rn, role == Role.Kid ? 1.25f : 1, false, 13); if (arm) G.sfx.At(G.sfx.mail, k.pos + Vector3.up, .10f, 1, 12); }; foreach (var h in new[] { "stow", "shieldB" }) k.rig.Active(h, !arm && !tool); foreach (var h in new[] { "heldR", "shieldH" }) k.rig.Active(h, arm || tool); if (role == Role.Train) k.ha.armed = true; k.ha.weapon = tool ? role == Role.Smith ? Weapon.Hammer : Weapon.Sword : Weapon.None; float s = sc > 0 ? sc * r.Range(.92f, 1.08f) : r.Range(.94f, 1.05f); k.ha.scale = s; k.t.localScale = Vector3.one * s; G.SetLayer(k.t, G.LayerActor); all.Add(k);
            G.interacts.Add(new Interact { pos = () => k.pos, radius = 2.4f, label = () => k.active && k.here && k.talk <= 0 ? role == Role.Seller ? "跟攤販聊聊" : "交談" : null, act = () => { k.talk = 5; if (k.rig.face) { k.rig.face.talk = 4; if (Random.value < .5f) k.rig.face.Cheer(2.5f); } G.hud.Say(k.lines[Random.Range(0, k.lines.Length)]); G.sfx.Play(G.sfx.talk, 0.45f, role == Role.Kid ? 1.5f : Random.Range(0.9f, 1.2f)); } }); return k;
        }
        static void Shadow(Cit k, bool on) { if (k.shadow == on) return; k.shadow = on; foreach (var r in k.t.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; }
        static GameObject Prop(Transform p, Mesh m, Vector3 at, Quaternion q) { var g = new GameObject("道具"); g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localRotation = q; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = G.mat; g.layer = G.LayerActor; return g; }
        static void Meshes()
        {
            var b = new SB(); b.ts = 1; b.Tint(0xc09a6a); b.Box(0, 0, 0, .46f, .34f, .36f, L.Plank); b.Tint(0x7a5638); b.Box(0, .13f, 0, .49f, .05f, .39f, L.Plank); b.Box(0, -.13f, 0, .49f, .05f, .39f, L.Plank); crate = b.Build("木箱");
            b = new SB(); b.ts = 1; b.Tint(0xb08a64); b.Box(0, .55f, .1f, .7f, .08f, 1.0f, L.Plank); for (int s = -1; s <= 1; s += 2) { b.Box(s * .36f, .72f, .1f, .06f, .34f, 1.0f, L.Plank); b.Limb(new Vector3(s * .30f, .58f, -.35f), new Vector3(s * .28f, .98f, -.62f), .06f, .06f, .06f, .06f, L.Plank); b.Box(s * .3f, .26f, -.3f, .07f, .5f, .07f, L.Plank); } b.Box(0, .72f, .6f, .7f, .34f, .06f, L.Plank); b.Push(Mat.T(0, .30f, .62f) * Mat.RZ(90)); b.Cyl(0, -.05f, 0, .30f, .30f, .1f, 10, L.Plank, L.Plank); b.Pop(); b.Tint(0xd8b878); b.Blob(0, .82f, .1f, .34f, .22f, .46f, 1, .15f, 3, L.Thatch); barrow = b.Build("推車");
            b=new SB();b.White();b.Put("wld_lamp_hand",0,-.28f,0,0,.46f);torchM=b.Build("巡夜提燈");
        }
        Vector3 Node(int i, float lat) { var n = CityPlan.Nodes[i]; var d = Vector2.right; if (n.link.Count > 0) { var o = CityPlan.Nodes[n.link[0]].p - n.p; if (o.sqrMagnitude > .01f) d = o.normalized; } var q = n.p + new Vector2(-d.y, d.x) * lat * Mathf.Min(5.6f, n.half - 1.5f); var w = new Vector3(c.x + q.x, 0, c.z + q.y); w.y = Foot(w); return w; }
        float Foot(Vector3 p) { float x = p.x - c.x, z = p.z - c.z; return z > CityPlan.Stair0 - 1 && z < CityPlan.Stair1 + 1 && Mathf.Abs(x) < 20 ? c.y + CityPlan.Walk(x, z) : WorldMap.Height(p.x, p.z); }
        static Vector3 Gnd(Vector3 p, float up = 0) { float h = WorldMap.Height(p.x, p.z); if (p.y > h && up > 0) h = p.y; p.y = WorldMap.Height(p.x, p.z); if (Physics.Raycast(new Vector3(p.x, h + 3.2f, p.z), Vector3.down, out var hit, 9, 1, QueryTriggerInteraction.Ignore)) p.y = Mathf.Max(p.y, hit.point.y); return p; }

        // Keep residents on their original routes. Prefer continuity within view and retain conversations.
        readonly List<Cit> candidates = new List<Cit>(128);
        readonly List<Cit> awake = new List<Cit>(32);
        static readonly System.Comparison<Cit> ByRank = (a,b) => a.rank.CompareTo(b.rank);
        Vector3 lastFocus; float renew;
        static int MaxResidents => G.hud.save.crowdMode==4?10:G.hud.save.crowdMode==2?16:G.hud.save.crowdMode==1?24:G.hud.save.crowdMode==3?40:32;
        void Choose(Vector3 f)
        {
            candidates.Clear();
            float hr=G.sky.hour;
            bool rain=G.sky.rain>.55f;
            var cp=G.cam.cam.transform;
            var forward=cp.forward;
            foreach(var k in all)
            {
                k.selected=false;
                Vector3 delta=k.pos-f;
                float d2=delta.sqrMagnitude;
                if(d2>104*104) { k.talk=0; continue; }
                bool visible=Vector3.Dot(delta,forward)>.30f*Mathf.Sqrt(d2);
                bool duty=(hr>=k.h0 && hr<k.h1 || hr+24<k.h1)
                    && !(rain && (k.role==Role.Kid || k.role==Role.Dance || k.role==Role.Sit || k.role==Role.Walk && k.seed%100<45));
                k.here=duty || k.talk>0 || (k.active && visible && d2<42*42);
                if(!k.here || (!k.active && d2>86*86)) continue;
                float bias=k.active ? .56f : 1;
                if(visible) bias*=.65f;
                if(k.role==Role.Guard || k.role==Role.Seller || k.role==Role.Smith) bias*=.72f;
                k.rank=k.watch!=null ? -2 : k.talk>0 ? -1 : d2<100 ? .1f*d2 : d2*bias;
                candidates.Add(k);
            }
            candidates.Sort(ByRank);
            int limit=Mathf.Min(candidates.Count,MaxResidents);
            for(int i=0;i<limit;i++) candidates[i].selected=true;
            for(int i=awake.Count-1;i>=0;i--)
            {
                var k=awake[i]; if(k.selected) continue;
                k.t.gameObject.SetActive(false); k.active=false; k.acc=0;
                if(k.lamp!=null) k.lamp.power=0;
                awake.RemoveAt(i);
            }
            for(int i=0;i<limit;i++)
            {
                var k=candidates[i]; float d2=(k.pos-f).sqrMagnitude;
                if(!k.active)
                {
                    k.active=true; k.t.SetPositionAndRotation(k.pos,Quaternion.Euler(0,k.heading,0));
                    k.t.gameObject.SetActive(true); awake.Add(k);
                    Tick(k,.016f,d2);
                }
                Shadow(k,d2<(k.shadow?31*31:27*27));
                if(k.lamp!=null){
                    bool night=k.torch && G.sky.night>.3f;
                    if(k.torch && k.torch.activeSelf!=night) k.torch.SetActive(night);
                    k.lamp.power=night && k.torch.activeInHierarchy ? 1f : 0f;
                }
            }
        }
        void Update()
        {
            if(!G.Ready || Time.deltaTime<=0)return;
            var f=G.cam.focus; ++tick;
            foreach(var post in GateWatch.posts)
            {
                if((post.center-f).sqrMagnitude<110*110)
                    foreach(var k in awake)if(k.watch==null && post.Contains(k.pos,.36f)){post.occupied=true;break;}
                post.Duty(Time.deltaTime);
            }
            renew-=Time.deltaTime;
            if(renew<=0 || (f-lastFocus).sqrMagnitude>6*6) { Choose(f); lastFocus=f; renew=.27f; }
            foreach(var k in awake)
            {
                float d2=(k.pos-f).sqrMagnitude;
                k.acc+=Mathf.Min(.08f,Time.deltaTime);
                int skip=d2<15*15 || k.talk>0 ? 1 : d2<32*32 ? 2 : d2<56*56 ? 3 : 5;
                if((tick+k.seed)%skip!=0 && k.acc<.14f)continue;
                Tick(k,k.acc,d2); k.acc=0;
            }
        }
        int Next(Cit k) { var n = CityPlan.Nodes[k.node]; if (n.link.Count == 0) return k.node; for (int t = 0; t < 5; t++) { int q = n.link[Random.Range(0, n.link.Count)]; if (q != k.prev || n.link.Count == 1) { if (k.role == Role.Kid && CityPlan.Nodes[q].p.magnitude > 170) continue; k.prev = k.node; return q; } } int l = n.link[0]; k.prev = k.node; return l; }

        void Tick(Cit k, float dt, float d2)
        {
            var toP = G.player.transform.position - k.pos; toP.y = 0; float dp = toP.magnitude; if (k.talk > 0) k.talk -= dt; float want = 0; bool talk = k.talk > 0; float lookY = Mathf.Atan2(toP.x, toP.z) * Mathf.Rad2Deg;
            if (k.node >= 0)
            {
                if (talk) k.heading = Mathf.LerpAngle(k.heading, lookY, 1 - Mathf.Exp(-5 * dt));
                else if (k.lead != null) { var g = k.lead.pos + Quaternion.Euler(0,k.lead.heading,0)*new Vector3(-1.05f, 0, -.15f); var d = g - k.pos; d.y = 0; float l = d.magnitude; if (l > 14) k.pos = g; if (l > .12f) k.heading = Mathf.MoveTowardsAngle(k.heading, l > .7f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : k.lead.heading, 240 * dt); want = k.lead.cur * .9f + Mathf.Clamp(l - .1f, 0, 1.2f); if (k.lead.cur < .1f && l < .4f) want = 0; }
                else if (k.wait > 0) k.wait -= dt;
                else
                {
                    var d = k.goal - k.pos; d.y = 0; if (d.magnitude < .9f) { k.node = Next(k); if (Random.value < .02f) k.lat = Random.Range(-1f, 1f); k.goal = Node(k.node, k.lat); if (k.role == Role.Walk && Random.value < .035f) k.wait = Random.Range(2f, 7f); if (k.role == Role.Kid && Random.value < .12f) k.wait = Random.Range(1f, 4f); d = k.goal - k.pos; d.y = 0; }
                    float h = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; k.heading = Mathf.MoveTowardsAngle(k.heading, h, (k.role == Role.Kid ? 320 : 170) * dt); want = k.speed * Mathf.Clamp01(Mathf.Cos(Mathf.DeltaAngle(k.heading, h) * Mathf.Deg2Rad) + .15f); if (dp < 1.5f && Mathf.Abs(Mathf.DeltaAngle(k.heading, lookY)) < 60) want = 0; // 不會撞到玩家
                }
                k.cur = Mathf.MoveTowards(k.cur, want, 5 * dt); k.pos += Quaternion.Euler(0, k.heading, 0) * Vector3.forward * (k.cur * dt); k.pos.y = Mathf.Lerp(k.pos.y, Foot(k.pos), 1 - Mathf.Exp(-14 * dt));
            }
            else if (k.role == Role.Smith || k.role == Role.Train) Swing(k, dt, dp, talk, lookY);
            else if (k.role != Role.Sit && k.role != Role.Work && k.idle != "Kneel") { float g = talk || (k.role == Role.Guard || k.role == Role.Seller) && dp < 4.5f ? lookY : k.yaw; k.heading = Mathf.LerpAngle(k.heading, g, 1 - Mathf.Exp(-4 * dt)); }
            var a = k.ha; string id = talk && k.role != Role.Sit && k.role != Role.Work && k.idle != "Kneel" ? "Talk" : k.idle; if (k.lamp != null && G.sky.night > .3f && k.cur < .1f && !talk) id = "Torch"; a.idle = id; float lk = dp < 6 ? Mathf.Clamp(Mathf.DeltaAngle(k.heading, lookY), -65, 65) : 0; if (Mathf.Abs(lk) > 64) lk = 0; a.lookYaw = Mathf.Lerp(a.lookYaw, k.role == Role.Work ? 0 : lk, 1 - Mathf.Exp(-4 * dt));
            { var cv = G.cam.cam.transform.position - k.pos; cv.y -= 1.3f; bool hide = !G.cam.firstPerson && cv.sqrMagnitude < 1.5f * 1.5f; if (hide != k.hid) { k.hid = hide; foreach (var r in k.t.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hide; } }
            if(k.watch!=null && k.watch.working>0) k.heading=k.yaw;
            k.t.SetPositionAndRotation(k.pos, Quaternion.Euler(0, k.heading, 0)); a.Tick(dt, Quaternion.Euler(0, k.heading, 0) * Vector3.forward * k.cur, k.heading, HumanAnim.Mode.Ground, k.node >= 0 && d2 < 40 * 40);
            if(k.watch!=null)a.Crank(k.watch);
        }
        void Swing(Cit k, float dt, float dp, bool talk, float lookY)
        {
            k.heading = Mathf.LerpAngle(k.heading, talk ? lookY : k.yaw, 1 - Mathf.Exp(-6 * dt)); bool sm = k.role == Role.Smith; if (talk) { k.busy = -1; k.ha.atk = -1; return; }
            if (k.busy < 0) { k.next -= dt; k.ha.atk = -1; if (k.next < 0) { k.busy = 0; k.hit = false; k.ha.atkKind = sm ? 0 : Random.Range(0, 3); } return; }
            k.busy += dt / (sm ? 1.0f : .85f); if (!k.hit && k.busy > .40f) { k.hit = true; float vol = Mathf.Clamp01(1 - dp / 42); if (vol > .01f) G.sfx.At(sm ? G.sfx.hammer : G.sfx.dummy, k.pos + Vector3.up, sm ? .9f : .7f, 1, sm ? 60 : 34); if (sm && dp < 45) { var p = k.pos + Quaternion.Euler(0, k.yaw, 0) * new Vector3(0, 1.08f, .82f); for (int i = 0; i < 5; i++) G.fx.Ember(p); } }
            k.ha.atk = Mathf.Min(k.busy, .999f); if (k.busy >= 1) { k.busy = -1; k.ha.atk = -1; k.next = sm ? (Random.value < .16f ? 2.2f : .05f) : Random.Range(.4f, 1.8f); }
        }
    }
}
