using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace Medieval
{
    /// 遊戲入口：不論開啟哪個場景，按下播放都會建立整個世界。
    public class Game : MonoBehaviour
    {
        public static Transform waterT;
        public static string Error;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Game>()) return;
            new GameObject("遊戲").AddComponent<Game>();
        }

        IEnumerator Start()
        {
            Error = null; G.Ready = false; G.Playing = false; G.interacts.Clear(); Resting.Reset(); Doors.Reset(); Provinces.Reset(); G.mounts.Clear(); G.player = null; Time.timeScale = 1;
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1;
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 166; QualitySettings.shadowCascades = 2; QualitySettings.shadowCascade2Split = .22f; QualitySettings.shadowCascade4Split = new Vector3(0.05f, 0.16f, 0.42f); QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowProjection = ShadowProjection.StableFit; QualitySettings.antiAliasing = 0; QualitySettings.pixelLightCount = 0;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);

            G.hud = gameObject.AddComponent<Hud>(); G.hud.Init(); PixelTextures.Drop=Mathf.Clamp(G.hud.save.textureDrop,0,3); G.hud.loadText = "喚醒沉睡的大陸……"; yield return null;
            G.world = new GameObject("世界").transform;
            Structures.LoadCrest(Resources.Load<TextAsset>("WyrmCrest").bytes);
            Shader.SetGlobalTexture("_KingOil",Resources.Load<Texture2D>("RoyalKing"));
            Shader.SetGlobalTexture("_CourtOil",Resources.Load<Texture2D>("RoyalCourt"));
            var lit = Shader.Find("Medieval/PixelLit");
            G.mat = new Material(lit) { enableInstancing = true, name = "像素材質" }; G.mat.SetFloat("_Vary", 1); G.mat.SetFloat("_Near", 1); G.matView = new Material(G.mat) { name = "第一人稱" }; Face.Reset(); G.matView.SetFloat("_Near", 0.35f);
            G.matGrass = new Material(lit) { enableInstancing = true, name = "草" }; G.matGrass.SetFloat("_FadeEnd", 80); G.matGrass.SetFloat("_Cull", 0); G.matGrassFar = new Material(G.matGrass) { name = "遠草" }; G.matGrassFar.SetFloat("_FadeEnd", 228);
            G.matTerrain = new Material(Shader.Find("Medieval/PixelTerrain")); G.matWater = new Material(Shader.Find("Medieval/PixelWater")); G.matParticle = new Material(Shader.Find("Medieval/PixelParticle"));

            G.cam = new GameObject("鏡頭系統").AddComponent<CameraRig>(); G.cam.Init();
            G.sky = new GameObject("天空").AddComponent<SkyCycle>(); G.sky.Init();
            G.lamps = gameObject.AddComponent<Lamps>(); G.sfx = new GameObject("聲音").AddComponent<Sfx>(); G.veg = gameObject.AddComponent<Vegetation>();

            Motion.Load(Resources.Load<TextAsset>("Motions").bytes); BodyMesh.Load(Resources.Load<TextAsset>("Bodies").bytes); BodyMesh.LoadHeads(Resources.Load<TextAsset>("Heads").bytes); BodyMesh.LoadHands(Resources.Load<TextAsset>("Hands").bytes); HandRig.Load(Resources.Load<TextAsset>("HandRig").bytes); DragonMesh.Load(Resources.Load<TextAsset>("Dragon").bytes); HorseMesh.Load(Resources.Load<TextAsset>("Horse").bytes); QualitySettings.skinWeights = SkinWeights.FourBones;
            { byte[] R(string n) { var a = Resources.Load<TextAsset>(n); return a ? a.bytes : null; } Mod.Load(R("Mod"), R("ModMonsters"), R("ModFaces"), R("ModWorld"), R("ModDoors"), R("ModCourt"), R("ModArbor"), R("ModMeadow"), R("ModLandmark")); } PixelTextures.Load(Resources.Load<TextAsset>("Tex").bytes); Color32[][] tex = null, mats = null; Color32[] map = null;
            Sfx.Fires.Clear(); var sndData = Resources.Load<TextAsset>("Snd").bytes;
            var sfxTask = Task.Run(() => { SoundBank.Decode(sndData); G.sfx.Synthesize(); });
            var t = Task.Run(() => { tex = PixelTextures.Generate(); mats = PixelTextures.Expand(PixelTextures.Materials(tex), true); tex = PixelTextures.Expand(tex, false); WorldMap.Generate(); map = WorldMap.RenderMap(1024); G.veg.Scatter(); });
            while (!t.IsCompleted) { G.hud.load = WorldMap.Progress * 0.45f; yield return null; }
            if (t.IsFaulted) { Fail(t.Exception); yield break; }
            Shader.SetGlobalTexture("_ForgeTex",PixelTextures.FinishMap());
            Shader.SetGlobalTexture("_PixTex", PixelTextures.BuildArray(tex)); Shader.SetGlobalTexture("_PixMat", PixelTextures.BuildArray(mats, true));
            G.hud.loadText = "打磨刀劍與盔甲……"; yield return null; yield return Mod.Upload(null);
            var mt = new Texture2D(1024, 1024, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; mt.SetPixels32(map); mt.Apply(false, true); G.hud.map = mt;
            G.hud.loadText = "堆起山脈，挖出河流……"; yield return null;
            yield return TerrainView.Build(new GameObject("地形").transform, G.matTerrain, f => G.hud.load = 0.45f + f * 0.25f);
            Water(); G.hud.loadText = "種下森林與花草……"; yield return null; G.veg.Init();
            G.hud.loadText = "建造城堡與村莊……"; yield return null;
            yield return WorldBuilder.Build(f => G.hud.load = 0.72f + f * 0.2f);
            G.fx = new GameObject("特效").AddComponent<Effects>(); G.fx.Init();
            G.hud.loadText = "居民起床，巨龍睜眼……"; yield return null;
            Physics.SyncTransforms();
            var v = WorldMap.Get(PoiType.Village);
            G.player = Player.Spawn(new Vector3(v.x + 6, v.y + 0.2f, v.z - 18)); G.player.heading = 20; G.cam.yaw = 20;
            SpawnMounts(); G.life = new GameObject("生命").AddComponent<Life>(); G.life.Populate(); new GameObject("王城居民").AddComponent<Town>().Populate(); new GameObject("旅人").AddComponent<Travelers>().Populate(); new GameObject("敵人").AddComponent<Enemies>().Populate();
            G.hud.load = 0.97f; while (!sfxTask.IsCompleted) yield return null;
            if (sfxTask.IsFaulted) { Fail(sfxTask.Exception); yield break; }
            G.sfx.Init(); G.hud.ApplySettings();
            G.Ready = true; G.hud.SetState(Hud.State.Title); Debug.Log("[中世紀] 世界完成，樹木 " + G.veg.Count);
        }
        void Fail(System.Exception e) { Error = e.ToString(); Debug.LogException(e); G.hud.loadText = "世界生成失敗：" + e.GetBaseException().Message; }

        static void Water()
        {
            var go = new GameObject("水面") { layer = G.LayerWater }; waterT = go.transform; const float S = 9000, C = 24;
            var m = new Mesh { name = "水面" }; int n = (int)C + 1; var vs = new Vector3[n * n]; var ix = new int[(n - 1) * (n - 1) * 6]; int k = 0;
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) vs[z * n + x] = new Vector3((x / C - 0.5f) * S, 0, (z / C - 0.5f) * S);
            for (int z = 0; z < n - 1; z++) for (int x = 0; x < n - 1; x++) { int i = z * n + x; ix[k++] = i; ix[k++] = i + n; ix[k++] = i + n + 1; ix[k++] = i; ix[k++] = i + n + 1; ix[k++] = i + 1; }
            m.vertices = vs; m.triangles = ix; m.bounds = new Bounds(Vector3.zero, new Vector3(S, 10, S)); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = G.matWater; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static void SpawnMounts()
        {
            Vector3 P(PoiType t, float x, float z) { var p = WorldMap.Get(t); return new Vector3(p.x + x, 0, p.z + z); }
            G.player.lastHorse = Horse.Spawn(P(PoiType.Village, 11, -14), 200, "栗色馬", 0xa0603a, 0x2e2020);
            Horse.Spawn(P(PoiType.Village, 16, -20), 150, "黑馬", 0x3a3438, 0x1c181c); Horse.Spawn(P(PoiType.City, 17, -286), 90, "白馬", 0xf0ece4, 0xc8c4c0); Horse.Spawn(P(PoiType.Plains, -14, 14), 40, "金鬃馬", 0xd0a058, 0xf0e0b0);
            Horse.Spawn(P(PoiType.Port, 6, 16), 0, "斑點馬", 0xb8a898, 0x5a4a40); Horse.Spawn(P(PoiType.Hamlet, -8, 10), 300, "棕馬", 0x7a4a30, 0x3a241a); Horse.Spawn(P(PoiType.Fort, 0, -66), 180, "雪地馬", 0xe4e8f0, 0x8a94a8);
            G.player.lastDragon = Dragon.Spawn(P(PoiType.DragonHill, 0, 0), 330, "赤焰龍", 0x662420, 0xa05c3a, 0x842a20, 0x3a3030);
            Dragon.Spawn(P(PoiType.Nest, -8, -8), 200, "霜晶龍", 0x58788e, 0xc4d2da, 0x7898b0, 0x5a6472); Dragon.Spawn(P(PoiType.GreatTree, 40, 22), 60, "翠林龍", 0x3c5c38, 0xa8a468, 0x5c7a38, 0x4a3e30);
            G.hud.MountArmor();
            var nest = WorldMap.Get(PoiType.Nest).Pos; var sky = WorldMap.Get(PoiType.Sky).Pos; var a = Models.Dragon(0x3a3a46, 0x7c7678, 0x54465c, 0x2a2a30); var b = Models.Dragon(0x9a7034, 0xd0bc88, 0xb08838, 0x4a3420);
            WildDragon.Spawn(nest, 260, 70, 22, a, 1.1f, 0x54465c); WildDragon.Spawn(nest, 380, 20, -19, b, 0.9f, 0xb08838); WildDragon.Spawn(sky, 300, 34, 17, a, 0.8f, 0x54465c);
        }
    }
}
