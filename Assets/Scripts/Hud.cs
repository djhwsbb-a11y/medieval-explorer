using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    [System.Serializable]
    public class SaveData { public float x, y, z, hour = 8.2f, yaw; public long found; public long chests; public int coins; public float sens = 1, vol = 0.8f, mus = 0.6f; public int quality = 1, shadowMode, grassMode, crowdMode, hairRange, envMode, fpsLimit, videoPreset, lightMode, ambientMode, textureDrop, filtering, filter; public float filterK = 1, filterV, filterG; public bool has; public bool refl = true; public bool fp; public bool highIslands; public int parts,claimed,track,routes,destination; public int outfit = 1, weapon = -1, shieldMode, shieldM = -1; public long arms = 0x34B3F; /* 已取得的武器 */ public bool noHat, noCape; public bool female; public float build = .20f, tall = .5f; public int face, hairS, hairC, beardS, skinC = 1; public int kills; public bool dragH = true, dragN = true, dragC = true, dragB = true, dragT = true, dragW = true, dragL = true, hbH = true, hbN = true, hbC = true, hbF = true, hbR = true; public long lore, bosses; public int potions = 3; }

    /// 介面：標題、提示、小地圖、世界地圖、選單
    public partial class Hud : MonoBehaviour
    {
        public enum State { Loading, Title, Play, Pause, Map, Gear }
        public State state = State.Loading; public float load; public string loadText = ""; public Texture2D map; public SaveData save = new SaveData(); public bool hidden;
        Font font; GUIStyle st; Texture2D px, arrow, parch;
        public Texture2D uiPanel, uiBtn, uiBtnHover, uiDivider, uiCrest, uiBarBack, uiBarFill, uiBarFrame, uiSlot; // Cinder UI 真素材
        float scale; string toast, say, hint, big, bigSub; float toastT, sayT, hintT, bigT; string region = ""; float regionCheck, saveT; Vector2 mapPan; float mapZoom = 1; bool help;
        static readonly Color Ink = new Color(0.13f, 0.10f, 0.12f), Paper = new Color(0.96f, 0.91f, 0.78f), Gold = new Color(0.95f, 0.76f, 0.32f), Wood = new Color(0.30f, 0.21f, 0.17f), WoodL = new Color(0.47f, 0.33f, 0.23f);

        public void Init()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "PMingLiU", "MingLiU", "Noto Serif CJK TC", "Songti TC", "Microsoft JhengHei UI", "Microsoft JhengHei", "Arial" }, 32);
            px = new Texture2D(1, 1); px.SetPixel(0, 0, Color.white); px.Apply();
            // 程序羊皮紙/皮革材質：噪點纖維+暗角（原創生成，無外部素材）
            parch = new Texture2D(256, 256) { wrapMode = TextureWrapMode.Repeat };
            var rng = new System.Random(77);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                float n = (float)rng.NextDouble() * 0.10f + Mathf.Sin(x * 0.35f + Mathf.Sin(y * 0.11f) * 3f) * 0.02f + Mathf.Sin(y * 0.9f) * 0.015f;
                float v = 1f - 0.35f * Mathf.Pow(Mathf.Abs(x / 255f - 0.5f) * 2f, 2f) * Mathf.Pow(Mathf.Abs(y / 255f - 0.5f) * 2f, 2f);
                parch.SetPixel(x, y, new Color((0.16f + n) * v, (0.12f + n * 0.8f) * v, (0.09f + n * 0.55f) * v, 1f));
            }
            parch.Apply();
            // Cinder UI (Ashbloom Games, free personal/commercial, no resell) 真素材
            uiPanel = Resources.Load<Texture2D>("UI/window"); uiBtn = Resources.Load<Texture2D>("UI/btn_iron_l_normal");
            uiBtnHover = Resources.Load<Texture2D>("UI/btn_ember_l_hover"); uiDivider = Resources.Load<Texture2D>("UI/divider_ornate");
            uiCrest = Resources.Load<Texture2D>("UI/crest_ember"); uiBarBack = Resources.Load<Texture2D>("UI/bar_l_back");
            uiBarFill = Resources.Load<Texture2D>("UI/bar_l_fill_health"); uiBarFrame = Resources.Load<Texture2D>("UI/bar_l_frame");
            uiSlot = Resources.Load<Texture2D>("UI/slot_empty");
            string[] a = { "....#....", "...###...", "...###...", "..#####..", "..#####..", ".#######.", ".###.###.", "###...###", "#.......#" };
            arrow = new Texture2D(9, 9) { filterMode = FilterMode.Point }; for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++) arrow.SetPixel(x, 8 - y, a[y][x] == '#' ? Color.white : Color.clear); arrow.Apply();
            string s = PlayerPrefs.GetString("medieval_save", "");
            if (s.Length > 5)
            {
                try { save = JsonUtility.FromJson<SaveData>(s); }
                catch { save = new SaveData(); }
            }
            else save.quality=3;
            save.quality=Mathf.Clamp(save.quality,0,CameraRig.Heights.Length-1);
        }
        public void ApplySettings() { G.cam.sens = save.sens; G.cam.quality = Mathf.Clamp(save.quality, 0, CameraRig.Heights.Length - 1); G.sfx.volume = save.vol; G.sfx.music = save.mus; G.cam.reflection = save.refl; G.cam.firstPerson = save.fp; ApplyVideo(); }
        public void ToggleView() { save.fp = !save.fp; G.cam.firstPerson = save.fp; G.cam.Snap(); Toast(save.fp ? "第一人稱視角" : "第三人稱視角"); }
        public void Save()
        {
            if (!G.Ready || !G.player || state == State.Title) return; var p = G.player.transform.position; save.x = p.x; save.y = p.y; save.z = p.z; save.hour = G.sky.hour; save.yaw = G.cam.yaw; save.has = true; Store();
        }
        void Store() { PlayerPrefs.SetString("medieval_save", JsonUtility.ToJson(save)); PlayerPrefs.Save(); }
        void OnApplicationQuit() { Save(); }

        public void Toast(string s) { toast = s; toastT = 3; }
        public void Say(string s) { say = s; sayT = 5.5f; }
        string rTitle, rBody, rSub; float readT; public void Read(string t, string b, string s) { rTitle = t; rBody = b; rSub = s; readT = 14; readAt = G.player.transform.position; } Vector3 readAt;
        public void Hint(string s) { hint = s; hintT = 9; }
        public void Big(string a, string b) { big = a; bigSub = b; bigT = 5.5f; }

        static int Bits(long v) { int n = 0; for (; v != 0; v &= v - 1) n++; return n; }
        public void SetState(State s)
        {
            state = s; G.Playing = s == State.Play; bool play = s == State.Play; Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !play; Time.timeScale = s == State.Pause || s == State.Map ? 0 : 1; if (s == State.Pause || s == State.Map) Save(); if (s == State.Map) { mapZoom = 1; mapPan = Vector2.zero; }
        }
        public void Begin(bool cont)
        {
            if(cont&&save.has&&!save.highIslands && save.y>282 && save.y<419) {
                var sky=WorldMap.Get(PoiType.Sky).Pos;
                var test=new Vector3(save.x,sky.y+94,save.z);
                if((test-sky).sqrMagnitude<260*260 && Physics.Raycast(test,Vector3.down,out var ground,173,1)
                    && ground.transform.name.StartsWith("island"))save.y=ground.point.y+.3f;
            }
            save.highIslands=true;
            if (cont && save.has) { G.sky.hour = save.hour; G.player.Teleport(new Vector3(save.x, save.y, save.z)); G.cam.yaw = save.yaw; for (int i = 0; i < WorldBuilder.Chests.Count; i++) if ((save.chests >> i & 1) == 1) Opened(WorldBuilder.Chests[i]); }
            else { save.found = 0; save.chests = 0; save.coins = 0; save.kills = 0; save.lore = save.bosses = 0; save.routes=save.destination=save.claimed = save.track = 0; save.has = false; G.sky.hour = 8.2f; }
            Provinces.Beacon();
            SetState(State.Play); G.cam.Snap(); Hint("WASD 移動　Ctrl 切換走路／跑步　Shift 衝刺　空白鍵 跳躍　E 互動　左鍵 攻擊　右鍵 格擋　Q 閃避　1 馬　2 龍　V 視角　G 裝備　M 地圖　Esc 選單");
        }
        void Opened(Chest c) { c.open = true; c.lid.localRotation = Quaternion.Euler(-105, 0, 0); c.lamp.power = 0; }
        static readonly string[] Loot = { "一袋古金幣", "褪色的王國地圖", "刻著龍紋的銀戒", "水手的羅盤", "會發光的種子", "騎士的舊徽章", "琥珀裡的小羽毛", "寫滿詩句的羊皮紙" };
        public void OpenChest(Chest c)
        {
            if (c.open) return; Opened(c); save.chests |= 1L << c.id; int g = 20 + (c.id * 37) % 80; save.coins += g; G.sfx.Play(G.sfx.chestOpen, 0.9f); G.sfx.Play(G.sfx.chest, 0.35f); G.fx.Sparkle(c.pos + Vector3.up * 0.8f, new Color(1, 0.84f, 0.35f), 30); Toast("找到「" + Loot[c.id % Loot.Length] + "」，金幣 +" + g); Save();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; toastT -= dt; sayT -= dt; hintT -= dt; bigT -= dt; if (!G.Ready || !G.player) return;
            NetworkTick(dt);
            if (state == State.Play)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) SetState(State.Pause); else if (Input.GetKeyDown(KeyCode.M)) SetState(State.Map); else if (Input.GetKeyDown(KeyCode.G)) { if (G.player.mount || G.player.body.water) Toast("先回到地面，再換裝備"); else SetState(State.Gear); } if (Input.GetKeyDown(KeyCode.H)) help = !help; if (Input.GetKeyDown(KeyCode.F1)) hidden = !hidden;
                if (Input.GetKeyDown(KeyCode.P)) { save.videoPreset=3; save.quality = (save.quality + 1) % CameraRig.Heights.Length; CommitVideo(); Toast("渲染高度：" + QName()); }
                regionCheck -= dt; if (regionCheck < 0) { regionCheck = 0.5f; CheckPlaces(); Progress(); } saveT += dt; if (saveT > 20) { saveT = 0; Save(); }
            }
            else if (state == State.Map) { if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape)) SetState(State.Play); mapZoom = Mathf.Clamp(mapZoom * (1 + Input.mouseScrollDelta.y * 0.12f), 1, 5); if (Input.GetMouseButton(1) || Input.GetMouseButton(2)) mapPan += new Vector2(Input.GetAxis("Mouse X"), -Input.GetAxis("Mouse Y")) * 22; }
            else if (state == State.Gear) { if (Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.Escape)) SetState(State.Play); if (Input.GetMouseButton(1)) gearYaw += Input.GetAxis("Mouse X") * 4; }
            else if (state == State.Pause && Input.GetKeyDown(KeyCode.Escape)) { if(filterMenu){filterMenu=false;Store();}else if(videoMenu){videoMenu=false;Store();}else if(networkMenu || credits) networkMenu=credits=false; else SetState(State.Play); }
        }
        void CheckPlaces()
        {
            var p = G.cam.focus; for (int i = 0; i < WorldMap.Pois.Count; i++) { var q = WorldMap.Pois[i]; if ((save.found >> i & 1) == 1) continue; float d = new Vector2(p.x - q.x, p.z - q.z).magnitude; bool ok = q.type == PoiType.Sky ? d < 150 && p.y > WorldMap.SkyHeight-49 : q.type == PoiType.Nest ? d < 90 && p.y > 340 : d < q.r + 18 && p.y < q.y + 90; if (ok) { save.found |= 1L << i; if(q.type>=PoiType.Post){save.coins+=35; Big(q.name, q.desc+"　探索 +35 金幣");Save();}else Big(q.name,q.desc); G.sfx.Play(G.sfx.discover, 0.6f); region = WorldMap.RegionName(p.x, p.z); return; } }
            var r = WorldMap.RegionName(p.x, p.z); if (r != region && bigT < 0) { region = r; Big(r, ""); }
        }
        string QName() { return Pixels[Mathf.Clamp(save.quality,0,Pixels.Length-1)]; }

        // ---------- 繪製 ----------
        public void Rect(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), px); GUI.color = Color.white; }
        void Panel(float x, float y, float w, float h, float a = 0.94f)
        {
            // 中世紀材質面板：深色羊皮紙底＋金色細線邊框＋四角鉚釘（半透明深底）
            if (uiPanel) { GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(x, y, w, h), uiPanel, ScaleMode.StretchToFill, true); GUI.color = Color.white; return; }
            GUI.color = new Color(1, 1, 1, a * 0.92f); GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), parch, new Rect(0, 0, w / 256f, h / 256f)); GUI.color = Color.white;
            var gold = new Color(0.72f, 0.58f, 0.32f, a * 0.9f); var dim = new Color(0.45f, 0.36f, 0.20f, a * 0.8f);
            Rect(x, y, w, 1.5f, gold); Rect(x, y + h - 1.5f, w, 1.5f, gold); Rect(x, y, 1.5f, h, gold); Rect(x + w - 1.5f, y, 1.5f, h, gold);
            Rect(x + 5, y + 5, w - 10, 1f, dim); Rect(x + 5, y + h - 6, w - 10, 1f, dim); Rect(x + 5, y + 5, 1f, h - 10, dim); Rect(x + w - 6, y + 5, 1f, h - 10, dim);
            var rivet = new Color(0.62f, 0.50f, 0.28f, a);
            Rect(x + 3, y + 3, 4, 4, rivet); Rect(x + w - 7, y + 3, 4, 4, rivet); Rect(x + 3, y + h - 7, 4, 4, rivet); Rect(x + w - 7, y + h - 7, 4, 4, rivet);
        }
        void GoldRule(float cx, float y, float half)
        {
            var gold = new Color(0.72f, 0.58f, 0.32f, 0.85f);
            Rect(cx - half, y, half * 2, 1.5f, gold); Rect(cx - 4, y - 3.5f, 8, 8, gold);
        }
        public void Text(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool shadow = true, bool bold = true)
        {
            if (st == null) st = new GUIStyle(); st.font = font; st.fontSize = size; st.alignment = a; st.wordWrap = true; st.richText = false; st.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; st.clipping = TextClipping.Overflow;
            if (shadow) { st.normal.textColor = new Color(0, 0, 0, 0.75f * c.a); float o = Mathf.Max(2, size / 14); GUI.Label(new Rect(x + o, y + o, w, h), s, st); } st.normal.textColor = c; GUI.Label(new Rect(x, y, w, h), s, st);
        }
        bool Button(float x, float y, float w, float h, string s, int fontSize=26)
        {
            var r = new Rect(x, y, w, h); bool hov = r.Contains(Event.current.mousePosition); if (uiBtn) GUI.DrawTexture(r, hov && uiBtnHover ? uiBtnHover : uiBtn, ScaleMode.StretchToFill, true); else Panel(x, y, w, h); Text(x, y, w, h, s, fontSize, hov ? Gold : Paper);
            if (hov && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); G.sfx.Play(G.sfx.leather, 0.5f); return true; } return false;
        }
        float Slider(float x, float y, float w, string name, float v, float lo, float hi, string shown)
        {
            Text(x, y, 190, 40, name, 22, Paper, TextAnchor.MiddleLeft); var r = new Rect(x + 200, y + 8, w - 300, 24); Rect(r.x, r.y + 8, r.width, 8, Ink); float k = Mathf.InverseLerp(lo, hi, v); Rect(r.x, r.y + 8, r.width * k, 8, Gold); Rect(r.x + r.width * k - 8, r.y, 16, 24, Paper); Text(r.xMax + 14, y, 90, 40, shown, 20, Paper, TextAnchor.MiddleLeft);
            var e = Event.current; var hit = new Rect(r.x - 12, r.y - 6, r.width + 24, r.height + 12); if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && hit.Contains(e.mousePosition)) { v = Mathf.Lerp(lo, hi, Mathf.Clamp01((e.mousePosition.x - r.x) / r.width)); e.Use(); } return v;
        }

        void OnGUI()
        {
            if (!Application.isPlaying || font == null || Event.current.type == EventType.Layout) return; scale = Screen.height / 1080f; GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)); float W = Screen.width / scale, H = 1080;
            switch (state)
            {
                case State.Loading:
                    Rect(0, 0, W, H, Color.black);
                    if (uiCrest) GUI.DrawTexture(new Rect(W / 2 - 70, 150, 140, 140), uiCrest, ScaleMode.ScaleToFit, true); Text(0, 340, W, 80, "艾登堡紀行", 64, Paper); if (uiDivider) GUI.DrawTexture(new Rect(W / 2 - 260, 428, 520, 24), uiDivider, ScaleMode.StretchToFill, true); else GoldRule(W / 2, 440, 220);
                    Text(0, 460, W, 36, loadText, 24, new Color(0.78f, 0.72f, 0.60f));
                    Rect(W / 2 - 260, 540, 520, 2, new Color(0.30f, 0.26f, 0.18f));
                    Rect(W / 2 - 260, 540, 520 * Mathf.Clamp01(load), 2, Gold);
                    string[] tips = { "火把與營火的火光，會照亮附近的牆面與霧氣。", "城牆上的垛口之後，守衛的視線少有死角。", "夜裡窗戶透出的暖光，是村莊還醒著的證明。", "陡峭的屋頂讓積雪與雨水無處停留。", "旗串的兩端，總該繫在柱子或屋簷上。", "霧起時，遠山只剩下輪廓。" };
                    Text(W / 2 - 420, H - 190, 840, 60, tips[(int)(Time.realtimeSinceStartup / 4f) % tips.Length], 23, new Color(0.82f, 0.76f, 0.62f));
                    GoldRule(W / 2, H - 130, 160);
                    break;
                case State.Title:
                    if (hidden) break; Text(0, 150, W, 130, "艾登堡紀行", 112, Paper); Text(0, 285, W, 50, "騎上馬，駕著龍，去看遍這片大陸", 30, Gold); float y = 640; if (save.has) { if (Button(W / 2 - 170, y, 340, 70, "繼續旅程")) Begin(true); y += 86; } if (Button(W / 2 - 170, y, 340, 70, save.has ? "重新開始" : "開始旅程")) Begin(false); y += 86; if (Button(W / 2 - 170, y, 340, 70, "離開")) Quit(); break;
                case State.Play: if (!hidden) DrawPlay(W, H); break;
                case State.Pause: if (!filterMenu) Rect(0, 0, W, H, new Color(0.05f, 0.04f, 0.08f, 0.55f)); DrawPause(W, H); break;
                case State.Gear: DrawGear(W, H); break;
                case State.Map: Rect(0, 0, W, H, new Color(0.05f, 0.04f, 0.08f, 0.75f)); DrawMap(W, H); break;
            }
        }
        void Quit() { Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void DrawPlay(float W, float H)
        {
            if (G.cam == null || G.player == null) return;
            Track(W); if(link.HasRemote){var r=link.Remote;var peerGap=new Vector3(r.X,r.Y,r.Z)-G.player.transform.position;Text(W-440,315,410,38,"同行者　"+Mathf.RoundToInt(peerGap.magnitude)+" 公尺",20,Paper,TextAnchor.MiddleRight);}
            var p = G.cam.focus; float S = 230, mx = W - S - 28, my = 28; Panel(mx - 8, my - 8, S + 16, S + 16); float span = G.player.mount is Dragon ? 0.26f : 0.13f; float u = (p.x + WorldMap.Half) / WorldMap.Size, v = (p.z + WorldMap.Half) / WorldMap.Size; Rect(mx, my, S, S, new Color(0.15f, 0.33f, 0.55f)); GUI.DrawTextureWithTexCoords(new Rect(mx, my, S, S), map, new Rect(u - span / 2, v - span / 2, span, span));
            for (int i = 0; i < WorldMap.Pois.Count; i++) { var q = WorldMap.Pois[i]; float ix = ((q.x + WorldMap.Half) / WorldMap.Size - u) / span + 0.5f, iy = 0.5f - ((q.z + WorldMap.Half) / WorldMap.Size - v) / span; if (ix < 0.03f || ix > 0.97f || iy < 0.03f || iy > 0.97f) continue; Icon(mx + ix * S, my + iy * S, 7, (save.found >> i & 1) == 1); }
            foreach (var m in G.mounts) { if (m.ridden) continue; float ix = ((m.transform.position.x + WorldMap.Half) / WorldMap.Size - u) / span + 0.5f, iy = 0.5f - ((m.transform.position.z + WorldMap.Half) / WorldMap.Size - v) / span; if (ix < 0.02f || ix > 0.98f || iy < 0.02f || iy > 0.98f) continue; Rect(mx + ix * S - 4, my + iy * S - 4, 8, 8, Ink); Rect(mx + ix * S - 3, my + iy * S - 3, 6, 6, m is Dragon ? new Color(1, 0.35f, 0.25f) : new Color(0.85f, 0.58f, 0.3f)); }
            Enemies.Dots(this, mx, my, S, u, v, span); Arrow(mx + S / 2, my + S / 2, 26, G.player.mount ? G.player.mount.heading : G.player.heading); Text(mx, my + S + 10, S, 34, region + "　" + G.sky.Clock(), 21, Paper);
            int fc = 0; for (int i = 0; i < WorldMap.Pois.Count; i++) if ((save.found >> i & 1) == 1) fc++; int cc = 0; foreach (var c in WorldBuilder.Chests) if (c.open) cc++; Text(28, 22, 700, 34, "地標 " + fc + "/" + WorldMap.Pois.Count + "　寶箱 " + cc + "/" + WorldBuilder.Chests.Count + "　金幣 " + save.coins + "　石碑 " + Bits(save.lore) + "/12　擊敗 " + save.kills, 22, Paper, TextAnchor.MiddleLeft);
            G.player.combat.Draw(this, W, H);
            if (G.player.mount is Dragon d && d.flying) { Panel(28, H - 118, 250, 90, 0.8f); Text(48, H - 110, 220, 36, "高度 " + Mathf.RoundToInt(d.Altitude) + " 公尺", 23, Paper, TextAnchor.MiddleLeft); Text(48, H - 74, 220, 36, "時速 " + Mathf.RoundToInt(d.body.vel.magnitude * 3.6f) + " 公里", 23, Paper, TextAnchor.MiddleLeft); }
            if (G.player.current != null) { var s = G.player.current.label(); if (s != null) { float w = 110 + s.Length * 28; Panel(W / 2 - w / 2, H - 300, w, 58); Rect(W / 2 - w / 2 + 16, H - 289, 36, 36, Paper); Text(W / 2 - w / 2 + 16, H - 289, 36, 36, "E", 24, Ink, TextAnchor.MiddleCenter, false); Text(W / 2 - w / 2 + 60, H - 300, w - 70, 58, s, 25, Paper); } }
            if (sayT > 0) { Panel(W / 2 - 430, H - 218, 860, 86); Text(W / 2 - 400, H - 218, 800, 86, say, 26, Paper); }
            if (readT > 0) { readT -= Event.current.type == EventType.Repaint ? Time.unscaledDeltaTime : 0; if ((G.player.transform.position - readAt).magnitude > 6) readT = 0; float h = rSub.Length > 0 ? 270 : 190, y0 = H - 130 - h; Panel(W / 2 - 470, y0, 940, h); Text(W / 2 - 440, y0 + 16, 880, 46, rTitle, 30, Gold); Text(W / 2 - 420, y0 + 66, 840, rSub.Length > 0 ? 140 : 100, rBody, 26, Paper, TextAnchor.MiddleLeft); if (rSub.Length > 0) Text(W / 2 - 440, y0 + h - 52, 880, 36, rSub, 22, Gold); }
            if (toastT > 0) { float a = Mathf.Clamp01(toastT * 2); Text(0, 120, W, 40, toast, 27, new Color(Gold.r, Gold.g, Gold.b, a)); }
            if (bigT > 0) { float a = Mathf.Clamp01(bigT) * Mathf.Clamp01((5.5f - bigT) * 1.6f); Text(0, 205, W, 90, big, 70, new Color(Paper.r, Paper.g, Paper.b, a)); if (bigSub.Length > 0) { Rect(W / 2 - 160, 302, 320, 3, new Color(Gold.r, Gold.g, Gold.b, a)); Text(0, 312, W, 44, bigSub, 27, new Color(Gold.r, Gold.g, Gold.b, a)); } }
            if (hintT > 0) { float a = Mathf.Clamp01(hintT); Text(0, H - 62, W, 40, hint, 22, new Color(1, 1, 1, a)); } else Text(28, H - 48, 500, 34, G.player.mount is Dragon ? "" : "H 操作說明", 19, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft);
            if (help) DrawHelp(W / 2 - 420, 250);
        }
        public float gearYaw; int gearTab; public bool portrait; bool lookDirty;
        void DrawGear(float W, float H)
        {
            float x = 60, y = 70; Panel(x, y, 560, 940, 0.92f); bool ch = false; int shown = 0; for (int t = 0; t < 4; t++) { if (Button(x + 28 + t * 128, y + 16, 120, 52, "")) {gearTab=t;portrait=t==2;} Text(x + 28 + t * 128, y + 16, 120, 52, t == 0 ? "盔甲" : t == 1 ? "武器" : t == 2 ? "角色" : "混搭", 30, gearTab == t ? Gold : new Color(.7f, .65f, .55f)); if (gearTab == t) Rect(x + 39 + t * 128, y + 66, 98, 4, Gold); }
            if(gearTab==3){ DrawParts(x,y,W); return; }
            if (gearTab == 1) { DrawArms(x, y + 84); if (Button(x + 28, y + 872, 504, 52, "完成")) SetState(State.Play); MountGear(W); Text(x + 620, H - 70, W - 740, 40, "按住右鍵拖曳可以旋轉角色　G 關閉", 21, Paper); return; } if (gearTab == 2) { DrawLook(x, y + 90); if (Button(x + 28, y + 872, 504, 52, "完成")) SetState(State.Play); MountGear(W); Text(x + 620, H - 70, W - 740, 40, "按住右鍵拖曳可以旋轉角色　G 關閉", 21, Paper); return; }
            for (int i = 0; i < Gear.Names.Length; i++) { float by = y + 82 + i * 50; bool on = save.outfit == i; if (Button(x + 28, by, 504, 46, "")) { save.outfit = i; save.parts=0; save.weapon = -1; save.shieldMode = 0; save.noHat = save.noCape = false; ch = true; } if (on) { Rect(x + 40, by + 16, 16, 16, Gold); shown = i; } Text(x + 72, by, 180, 46, Gear.Names[i], 24, on ? Gold : Paper, TextAnchor.MiddleLeft); Text(x + 222, by, 304, 46, Gear.Notes[i], 17, new Color(0.8f, 0.75f, 0.65f), TextAnchor.MiddleLeft, true, false); }
            float z = y + 688; Text(x + 28, z, 200, 36, "單獨調整", 23, Gold, TextAnchor.MiddleLeft); z += 40; var k = Gear.Build(save);
            if (Button(x + 28, z, 246, 54, save.noHat ? "頭盔：不戴" : "頭盔：戴上")) { save.noHat = !save.noHat; save.parts=Wardrobe.Set(save.parts,0,0); ch = true; } if (Button(x + 286, z, 246, 54, save.noCape ? "披風：不穿" : "披風：穿上")) { save.noCape = !save.noCape; save.parts=Wardrobe.Set(save.parts,6,0); ch = true; } z += 64;
            Text(x + 28, z, 504, 40, "武器和盾牌請到「武器」分頁更換", 19, new Color(.8f, .75f, .65f), TextAnchor.MiddleLeft, true, false); z = y + 872;
            if (Button(x + 28, z, 504, 52, "完成")) SetState(State.Play); MountGear(W); Text(x + 620, H - 70, W - 740, 40, "按住右鍵拖曳可以旋轉角色　G 關閉", 21, Paper); if (ch) { G.player.Equip(); Store(); }
        }
        /// 武器與盾牌：取得過的才能換，沒取得的寫出誰會掉落
        void DrawArms(float x, float y)
        {
            var k = Gear.Build(save); bool ch = false; int n = Gear.Arms.Length; const float RH = 34.5f; for (int i = 0; i < n; i++)
            {
                var a = Gear.Arms[i]; float by = y + i * RH; bool own = (save.arms >> i & 1) != 0, on = k.arm == i; if (own && Button(x + 28, by, 504, RH - 3, "") && !on) { save.weapon = i; ch = true; } else if (!own) Rect(x + 28, by, 504, RH - 3, new Color(0, 0, 0, .35f)); if (on) Rect(x + 38, by + 10, 12, 12, Gold);
                Text(x + 60, by, 150, RH - 3, a.name, 20, on ? Gold : own ? Paper : new Color(.45f, .42f, .38f), TextAnchor.MiddleLeft); Text(x + 206, by, 322, RH - 3, own ? a.note : "未取得" + (a.from != null ? "：擊敗" + a.from + "掉落" : ""), 16, new Color(.78f, .73f, .63f, own ? 1 : .6f), TextAnchor.MiddleLeft, true, false);
            }
            float z = y + n * RH + 10; var c = Gear.Arms[Mathf.Clamp(k.arm, 0, n - 1)]; Text(x + 28, z, 504, 30, "傷害 " + Mathf.RoundToInt(c.dmg * 100) + "　速度 " + Mathf.RoundToInt(c.speed * 100) + "　距離 " + Mathf.RoundToInt(c.reach * 100), 19, Gold, TextAnchor.MiddleLeft); z += 38;
            bool can = k.weapon != Weapon.Bow && k.weapon != Weapon.Halberd && k.weapon != Weapon.None; Text(x + 28, z, 90, 48, "盾牌", 23, can ? Gold : new Color(.5f, .47f, .42f), TextAnchor.MiddleLeft); if (!can) { Text(x + 118, z, 414, 48, "雙手武器不能拿盾", 20, new Color(.7f, .65f, .55f), TextAnchor.MiddleLeft); }
            else { int cur = k.shield < 0 ? -1 : k.sm != null ? System.Array.IndexOf(Gear.ShieldMods, k.sm) : k.emblem == 2 ? 2 : k.emblem == 0 ? 1 : 0; if (Button(x + 118, z, 52, 48, "◀")) { cur = cur <= -1 ? 4 : cur - 1; Set(cur); } if (Button(x + 480, z, 52, 48, "▶")) { cur = cur >= 4 ? -1 : cur + 1; Set(cur); } Rect(x + 176, z, 298, 48, new Color(0, 0, 0, .30f)); Text(x + 176, z, 298, 48, cur < 0 ? "不帶" : Gear.ShieldNames[cur], 22, Paper); void Set(int v) { if (v < 0) save.shieldMode = 1; else { save.shieldMode = 2; save.shieldM = v; } ch = true; } }
            if (ch) { G.player.Equip(); Store(); }
        }
        /// 自訂角色：性別、身型、身高、髮型、髮色、鬍子、膚色
        void DrawLook(float x, float y)
        {
            var s = save; bool ch = false; float z = y;
            for (int i = 0; i < 2; i++) { bool on = s.female == (i == 1); if (Button(x + 28 + i * 258, z, 246, 54, i == 0 ? "男" : "女") && !on) { s.female = i == 1; if(s.female && s.hairS==0){s.hairS=12;s.hairC=2;} ch = true; } if (on) Rect(x + 44 + i * 258, z + 20, 14, 14, Gold); } z += 74;
            float b = Slider(x + 28, z, 504, "身型", s.build, 0, 1, s.build < .25f ? "精瘦" : s.build < .55f ? "勻稱" : s.build < .8f ? "結實" : "壯碩"); z += 56; float t = Slider(x + 28, z, 504, "身高", s.tall, 0, 1, Mathf.RoundToInt((s.female ? 172 : 181) * (1 + (s.tall * 2 - 1) * .05f)) + " cm"); z += 66; if (Mathf.Abs(b - s.build) > 1e-4f || Mathf.Abs(t - s.tall) > 1e-4f) { s.build = b; s.tall = t; lookDirty = true; }
            void Pick(string n, string[] names, ref int v, int[] cols) { Text(x + 28, z, 110, 54, n, 25, Gold, TextAnchor.MiddleLeft); if (Button(x + 150, z, 60, 54, "◀")) { v = (v + names.Length - 1) % names.Length; ch = true; } if (Button(x + 472, z, 60, 54, "▶")) { v = (v + 1) % names.Length; ch = true; } v = Mathf.Clamp(v, 0, names.Length - 1); Rect(x + 218, z, 246, 54, new Color(0, 0, 0, .30f)); if (cols != null) { int c = cols[v]; Rect(x + 230, z + 13, 28, 28, new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f)); } Text(x + 218, z, 246, 54, names[v] + "　" + (v + 1) + "/" + names.Length, names.Length>16?20:24, Paper); z += 59; }
            Pick("臉型", Gear.Faces, ref s.face, null); Pick("髮型", Gear.Hairs, ref s.hairS, null); Pick("髮色", Gear.HairNames, ref s.hairC, Gear.HairC); if (!s.female) Pick("鬍子", Gear.Beards, ref s.beardS, null); Pick("膚色", Gear.SkinNames, ref s.skinC, Gear.SkinC);
            if (Button(x + 28, z + 6, 246, 54, s.noHat ? "頭盔：不戴" : "頭盔：戴上")) { s.noHat = !s.noHat; ch = true; } if (Button(x + 286, z + 6, 246, 54, "隨機")) { s.female = Random.value < .5f; s.build = Random.value; s.tall = Random.value; s.face = Random.Range(0, 5); s.hairS = Random.Range(0, Gear.Hairs.Length); s.hairC = Random.Range(0, Gear.HairC.Length); s.beardS = Random.Range(0, Gear.Beards.Length); s.skinC = Random.Range(0, Gear.SkinC.Length); ch = true; } z += 70;
            if(Button(x+28,z+2,246,51,portrait?"查看全身":"臉部特寫"))portrait=!portrait;
            if(Button(x+286,z+2,246,51,s.female?"清雅劍士":"邊境騎士")){
                s.build=.20f;s.tall=.5f;s.noHat=true;s.face=0;
                s.hairS=s.female?12:22;s.hairC=s.female?2:1;s.beardS=s.female?0:1;
                s.skinC=s.female?0:2;portrait=true;gearYaw=28;ch=true;
            }
            if (lookDirty && !Input.GetMouseButton(0)) ch = true; if (ch) { lookDirty = false; G.player.Equip(); Store(); }
        }
        /// 坐騎鎧甲：龍七件、馬五件，可以分開穿脫
        void MountGear(float W)
        {
            float x = W - 500, y = 70; Panel(x, y, 440, 700, 0.92f); Text(x, y + 16, 440, 50, "坐騎鎧甲", 34, Gold); bool ch = false; float z = y + 80;
            void Row(string n, ref bool v, int i) { float bx = x + 24 + i % 2 * 200, by = z + i / 2 * 58; if (Button(bx, by, 192, 52, n + (v ? "：穿" : "：脫"))) { v = !v; ch = true; } if (v) Rect(bx + 10, by + 20, 12, 12, Gold); }
            var s = save; Text(x + 24, z, 200, 40, "龍", 26, Gold, TextAnchor.MiddleLeft); bool all = s.dragH && s.dragN && s.dragC && s.dragB && s.dragT && s.dragW && s.dragL; if (Button(x + 224, z - 2, 192, 44, all ? "全部脫下" : "全部穿上")) { s.dragH = s.dragN = s.dragC = s.dragB = s.dragT = s.dragW = s.dragL = !all; ch = true; } z += 50;
            Row("頭甲", ref s.dragH, 0); Row("頸甲", ref s.dragN, 1); Row("胸甲", ref s.dragC, 2); Row("身甲", ref s.dragB, 3); Row("尾甲", ref s.dragT, 4); Row("翼甲", ref s.dragW, 5); Row("腿甲", ref s.dragL, 6); z += 58 * 4 + 14;
            Text(x + 24, z, 200, 40, "馬", 26, Gold, TextAnchor.MiddleLeft); all = s.hbH && s.hbN && s.hbC && s.hbF && s.hbR; if (Button(x + 224, z - 2, 192, 44, all ? "全部脫下" : "全部穿上")) { s.hbH = s.hbN = s.hbC = s.hbF = s.hbR = !all; ch = true; } z += 50;
            Row("面甲", ref s.hbH, 0); Row("頸甲", ref s.hbN, 1); Row("胸甲", ref s.hbC, 2); Row("側甲", ref s.hbF, 3); Row("臀甲", ref s.hbR, 4); Text(x + 224, z + 116, 200, 52, "穿在你最近騎的馬", 17, new Color(0.8f, 0.75f, 0.65f), TextAnchor.MiddleLeft);
            if (ch) { MountArmor(); Store(); }
        }
        public void MountArmor() { foreach (var m in G.mounts) if (m is Dragon dg) dg.Armor(); else if (m is Horse hs) hs.Armor(); }
        void DrawHelp(float x, float y)
        {
            Panel(x, y, 840, 640); Text(x, y + 14, 840, 50, "操作說明", 32, Gold); string[] l = { "WASD｜移動", "滑鼠｜轉動視角，滾輪拉近拉遠", "Ctrl｜按一下切換走路和跑步　　Shift｜衝刺、奔馳", "空白鍵｜跳躍；騎龍時起飛與上升", "C｜騎龍時下降", "E｜互動、上下坐騎、交談、開寶箱", "1 / 2｜呼喚馬 / 呼喚龍", "滑鼠左鍵｜攻擊，連點有連段；弓按住拉滿再放；騎龍時噴火", "滑鼠右鍵｜格擋；用弓時瞄準", "Q｜翻滾閃避　　R｜拔刀、收刀　　F｜檢視武器（第一人稱）", "G｜換裝備　　M｜世界地圖與傳送", "V｜切換第一人稱 / 第三人稱　　T｜快轉時間", "P｜切換像素大小　　F1｜隱藏介面拍照" };
            for (int i = 0; i < l.Length; i++) { var s = l[i].Split(new[] { '｜' }, 2); Text(x + 50, y + 74 + i * 38, 190, 36, s[0], 23, Gold, TextAnchor.MiddleLeft); Text(x + 230, y + 74 + i * 38, 580, 36, s[1].Replace("｜", " "), 23, Paper, TextAnchor.MiddleLeft, true, false); }
        }
        void Icon(float x, float y, float s, bool on) { Rect(x - s - 2, y - s - 2, s * 2 + 4, s * 2 + 4, Ink); Rect(x - s, y - s, s * 2, s * 2, on ? Gold : new Color(0.62f, 0.62f, 0.66f)); if (on) Rect(x - s * 0.4f, y - s * 0.4f, s * 0.8f, s * 0.8f, new Color(0.72f, 0.2f, 0.2f)); }
        void Arrow(float x, float y, float s, float deg)
        {
            var o = GUI.matrix; GUI.matrix = o * Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.Euler(0, 0, deg), Vector3.one); GUI.color = Ink; GUI.DrawTexture(new Rect(-s / 2 - 3, -s / 2 - 3, s + 6, s + 6), arrow); GUI.color = Color.white; GUI.DrawTexture(new Rect(-s / 2, -s / 2, s, s), arrow); GUI.matrix = o;
        }
        void DrawMap(float W, float H)
        {
            float S = Mathf.Min(940,W-345), x = Mathf.Max(312, W / 2 - S / 2), y = 62; Panel(x - 12, y - 12, S + 24, S + 24); float sp = 1 / mapZoom; mapPan.x = Mathf.Clamp(mapPan.x, -S * (mapZoom - 1) / 2, S * (mapZoom - 1) / 2); mapPan.y = Mathf.Clamp(mapPan.y, -S * (mapZoom - 1) / 2, S * (mapZoom - 1) / 2); float cu = 0.5f - mapPan.x / (S * mapZoom), cv = 0.5f + mapPan.y / (S * mapZoom);
            GUI.DrawTextureWithTexCoords(new Rect(x, y, S, S), map, new Rect(cu - sp / 2, cv - sp / 2, sp, sp)); Vector2 M(float wx, float wz) { return new Vector2(x + ((wx + WorldMap.Half) / WorldMap.Size - cu) * mapZoom * S + S / 2, y + S / 2 - ((wz + WorldMap.Half) / WorldMap.Size - cv) * mapZoom * S); }
            bool In(Vector2 q) { return q.x > x + 8 && q.x < x + S - 8 && q.y > y + 8 && q.y < y + S - 8; }
            DrawJournal(W,x,y,S,M);
            if(link.HasRemote){var r=link.Remote;var loc=M(r.X,r.Z);if(In(loc)){Arrow(loc.x,loc.y,26,r.Yaw); Text(loc.x-70,loc.y-42,140,28,"同行者",18,Paper);}}
            var mp = Event.current.mousePosition; for (int i = 0; i < WorldMap.Pois.Count; i++) { var q = WorldMap.Pois[i]; var c = M(q.x, q.z); if (!In(c)) continue; bool f = (save.found >> i & 1) == 1; bool hov = (mp - c).magnitude < 22; Icon(c.x, c.y, hov ? 12 : 9, f); Text(c.x - 150, c.y + 11, 300, 30, f ? q.name : "？", hov ? 23 : 19, hov ? Gold : Paper); if (f && hov && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); Travel(q); return; } }
            foreach (var m in G.mounts) { var c = M(m.transform.position.x, m.transform.position.z); if (m.ridden || !In(c)) continue; Rect(c.x - 6, c.y - 6, 12, 12, Ink); Rect(c.x - 4, c.y - 4, 8, 8, m is Dragon ? new Color(1, 0.35f, 0.25f) : new Color(0.85f, 0.58f, 0.3f)); }
            var pp = M(G.cam.focus.x, G.cam.focus.z); if (In(pp)) Arrow(pp.x, pp.y, 34, G.player.mount ? G.player.mount.heading : G.player.heading); Text(0, H - 58, W, 40, "點選去過的地標可以傳送　滾輪縮放　按住右鍵拖曳　M 關閉", 21, Paper);
        }
        void Travel(Poi q)
        {
            var p = q.Pos; float yaw = 0;
            switch (q.type) { case PoiType.Fang: case PoiType.Cinder: case PoiType.Hollow: p+=Vector3.back*32; break; case PoiType.City: p += new Vector3(0, 0, -292); break; case PoiType.Sky: Toast("天空遺跡在雲層之上，請騎龍前往"); return; case PoiType.GreatTree: p += new Vector3(0, 0, 34); yaw = 180; break; case PoiType.Colossus: p += new Vector3(-46, 0, 0); yaw = 90; break; case PoiType.Battle: case PoiType.Observatory: p += new Vector3(0, 0, -30); break; case PoiType.Inn: p += new Vector3(0, 0, -34); break; case PoiType.Lighthouse: case PoiType.Swamp: p += new Vector3(0, 0, 22); yaw = 180; break; case PoiType.Mine: p += new Vector3(0, 0, -6); break; case PoiType.Ruins: p += new Vector3(40, 0, -4); yaw = -90; break; case PoiType.Abbey: p += new Vector3(-4, 0, -32); break; case PoiType.Fort: p += new Vector3(0, 0, -62); break; case PoiType.Nest: p += new Vector3(-6, 0, -30); break; default: p += new Vector3(0, 0, -12); break; }
            SetState(State.Play); G.player.Teleport(p); G.cam.yaw = yaw; G.cam.pitch = 8; Toast("抵達" + q.name);
        }
        void Credits(float W)
        {
            float x=W/2-430,y=108;
            Panel(x,y,860,855);
            Text(x,y+32,860,66,"艾登堡紀行",46,Gold);
            Text(x,y+100,860,46,"製作名單與素材致謝",24,Paper);
            void Row(int i,string title,string detail)
            {
                float z=y+173+i*91;
                Text(x+45,z,770,31,title,21,Gold);
                Text(x+45,z+32,770,43,detail,22,Paper);
            }
            Row(0,"動作與角色","Mixamo　／　MoCapOnline");
            Row(1,"角色與臉部素材","MakeHuman");
            Row(2,"城鎮建材與陳設","Quaternius　／　Medieval Village MegaKit、Fantasy Props MegaKit");
            Row(3,"場景、道具與武器","Poly Haven　／　mint.gg");
            Row(4,"角色模型","Jhon Panesso　／　Pack_warrior_free");
            Row(5,"盔甲素材","INKXO　／　CC BY　／　已調整比例、網格、材質與骨架");
            if(Button(x+180,y+745,500,65,"返回選單"))credits=false;
        }
        void DrawPause(float W, float H)
        {
            if(filterMenu){FilterPanel();return;}
            if(videoMenu){VideoPanel(W);return;}
            if(networkMenu){NetworkPanel(W);return;}
            if(credits){Credits(W);return;}
            float x = W / 2 - 360, y = 170; Panel(x, y, 720, 740); Text(x, y + 20, 720, 56, "休息一下", 42, Gold); if (Button(x + 170, y + 100, 380, 64, "繼續旅程")) SetState(State.Play); if (Button(x + 170, y + 176, 380, 64, "世界地圖")) SetState(State.Map);
            save.sens = Slider(x + 50, y + 272, 620, "滑鼠靈敏度", save.sens, 0.2f, 3, save.sens.ToString("0.0")); save.vol = Slider(x + 50, y + 322, 620, "音效音量", save.vol, 0, 1, Mathf.RoundToInt(save.vol * 100) + "%"); save.mus = Slider(x + 50, y + 372, 620, "音樂音量", save.mus, 0, 1, Mathf.RoundToInt(save.mus * 100) + "%");
            if (Button(x+50,y+436,620,60,"畫面設定　·　"+PresetName()))videoMenu=true;
            if (Button(x+50,y+506,300,60,"水面倒影　"+(save.refl?"開":"關"))){save.refl=!save.refl;save.videoPreset=3;CommitVideo();}
            if (Button(x+370,y+506,300,60,save.fp?"視角：第一人稱":"視角：第三人稱"))save.fp=!save.fp;
            ApplySettings();
            if (Button(x + 50, y + 590, 300, 64, "卡住了？回到地面")) { var p = G.player.transform.position; p.x += 3; p.y = WorldMap.Height(p.x, p.z); if (p.y < 0) p = WorldMap.Get(PoiType.Village).Pos; G.player.Teleport(p); SetState(State.Play); } if (Button(x + 370, y + 590, 300, 64, "儲存並離開")) { Time.timeScale = 1; Quit(); }
            if(Button(x+50,y+668,300,53,link.State==LanLink.Stage.Request?"收到同行邀請":"同行連線")){networkMenu=true;Networks();}
            if(Button(x+370,y+668,300,53,"製作名單"))credits=true;
        }
    }
}

// urp build trigger
