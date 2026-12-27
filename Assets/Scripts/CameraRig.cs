using UnityEngine;

namespace Medieval
{
    /// 第三人稱鏡頭 + 低解析度像素渲染 + 光影後製
    public class CameraRig : MonoBehaviour
    {
        public Camera cam, display, refl;
        public float yaw = 20, pitch = 14, zoom = 1, sens = 1;
        public bool firstPerson;
        public Vector3 focus;
        public Color rayColor; public Vector3 sunDir, lightDir; public Vector4 volColor; public bool volumetric = true; public VolumeLight vol;
        public static readonly int[] Heights = { 270, 360, 480, 720, 900, 1080, 1440, int.MaxValue };
        public int quality = 1, postMode, contactMode;
        public bool reflection = true, pixelStyle;
        public int waterQuality = 1;
        public float mist;
        public float shake, lensRain; float gore, goreAge, goreSeed; /// 濺到鏡頭上的血
        public Vector4 GoreV { get { return new Vector4(gore * (firstPerson ? 1 : .55f), goreSeed, goreAge, 0); } } public void Gore(float k) { if (gore < .12f) { goreSeed = Random.Range(0, 97); goreAge = 0; gore = 0; } gore = Mathf.Min(.85f, gore + .22f + .30f * k); goreAge = Mathf.Min(goreAge, 1); }
        Vector3 pun, punV; float zoomP, zoomV;
        /// 鏡頭受力：像被推了一下再彈回來。deg 為旋轉，zoom 為瞬間拉近
        public void Punch(Vector3 deg, float zoom = 0) { punV += deg * 26; zoomV += zoom * 22; }
        void Springs()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .033f); for (int i = 0; i < 2; i++) { float h = dt / 2; punV += (-pun * 330 - punV * 17) * h; pun += punV * h; zoomV += (-zoomP * 260 - zoomV * 20) * h; zoomP += zoomV * h; }
            goreAge += Time.deltaTime; gore = Mathf.MoveTowards(gore, 0, Time.deltaTime * (.20f + .15f * lensRain)); float rn = G.sky ? G.sky.rain : 0; bool wet = rn > .05f && G.sfx.Indoor < .4f && !(cam.transform.position.z > 1450); float tgt = wet ? Mathf.Clamp01(rn * (firstPerson ? 1 : .62f) * (1 + Mathf.Clamp01(-pitch / 40) * .6f)) : 0; lensRain = Mathf.MoveTowards(lensRain, tgt, Time.deltaTime * (tgt > lensRain ? .16f : .09f));
        }
        RenderTexture rt, reflRT;
        float dist = 6, fov = 60; Vector3 smooth; bool init, init2; float eyeF;
        PixelPost post;

        public void Init()
        {
            foreach (var c in Camera.allCameras) if (c.gameObject != gameObject) Destroy(c.gameObject);
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) Destroy(l);
            var go = new GameObject("主鏡頭"); go.transform.SetParent(transform); go.tag = "MainCamera";
            cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.2f; cam.farClipPlane = 4200; cam.allowHDR = true; cam.allowMSAA = false; cam.renderingPath = RenderingPath.Forward;
            cam.clearFlags = CameraClearFlags.Skybox; cam.depthTextureMode = DepthTextureMode.Depth; cam.useOcclusionCulling = false; cam.depth = 0;
            post = go.AddComponent<PixelPost>(); post.Init(this);
            // SSGI 全域 Volume（UnitySSGIURP）
            var volGo = new GameObject("SSGI Volume"); volGo.transform.SetParent(transform);
            var vol = volGo.AddComponent<UnityEngine.Rendering.Volume>();
            vol.isGlobal = true; vol.priority = 10;
            vol.sharedProfile = Resources.Load<UnityEngine.Rendering.VolumeProfile>("SSGIVolume");
            var uacd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (!uacd) uacd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;
            var d = new GameObject("顯示鏡頭"); d.transform.SetParent(transform);
            display = d.AddComponent<Camera>(); display.enabled = false; display.cullingMask = 0; display.clearFlags = CameraClearFlags.SolidColor; display.backgroundColor = Color.black; display.depth = 10; display.allowHDR = false; display.allowMSAA = false;
            d.AddComponent<Present>().rig = this;
            var r = new GameObject("倒影鏡頭"); r.transform.SetParent(transform);
            refl = r.AddComponent<Camera>(); refl.allowHDR = true; refl.allowMSAA = false; refl.depth = -20; refl.renderingPath = RenderingPath.Forward; refl.clearFlags = CameraClearFlags.Skybox; refl.useOcclusionCulling = false;
            refl.cullingMask = ~((1 << G.LayerGrass) | (1 << G.LayerWater)); refl.depthTextureMode = DepthTextureMode.None;
            r.AddComponent<Reflector>().rig = this;
            var ec = new GameObject("環境反射"); ec.transform.SetParent(transform); ec.AddComponent<EnvProbe>().rig = this;
            Resize();
        }

        public RenderTexture Target { get { return rt; } }
        public RenderTexture Posted { get { return post && post.Final ? post.Final : rt; } }

        void Resize()
        {
            int h = Mathf.Min(G.hud && G.hud.state==Hud.State.Gear ? (G.hud.save.videoPreset==4?480:900) : Heights[quality], Mathf.Max(200, Screen.height)); int w = Mathf.Max(320, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));
            if (!rt || rt.width != w || rt.height != h)
            {
                if (rt) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { name = "PixelRT" };
                cam.targetTexture = rt;
            }
            rt.filterMode = pixelStyle ? FilterMode.Point : FilterMode.Bilinear;
            // 限制高解析度下的額外像素量，切換水質只重建倒影。
            int rh = waterQuality==2 ? Mathf.Min(900, h*3/4) :
                waterQuality==1 ? Mathf.Min(540,h/2) : Mathf.Min(270,h/4);
            int rw = Mathf.Max(1, Mathf.RoundToInt(w*(float)rh/h));
            if (reflRT && reflRT.width == rw && reflRT.height == rh) return;
            if (reflRT) { refl.targetTexture = null; reflRT.Release(); Destroy(reflRT); }
            reflRT = new RenderTexture(rw, rh, 24, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Bilinear, name = "ReflRT", wrapMode = TextureWrapMode.Clamp };
            refl.targetTexture = reflRT; Shader.SetGlobalTexture("_ReflTex", reflRT);
        }

        public void Snap() { init = init2 = false; }
        float headHeight, headVelocity;

        // 以支撐腳的相位帶動視線，落地及挨打的位移隨原動作復原。
        void BodyMotion(Player pl, Vector3 basePos, Vector3 right, Vector3 forward, ref Vector3 eye, ref float roll)
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            var a = pl.anim;
            float stride = pl.body.grounded && !pl.body.water && a.roll < 0 ? IK.S(.25f, 2f, a.speed) : 0;
            float hold = (1 - .9f * a.aim) * (1 - .8f * a.Focus);
            float ph = a.phase * 2 * Mathf.PI;
            float run = IK.S(2.8f, 6.2f, a.speed);
            float step = Mathf.Cos(2 * ph);
            float breath = Mathf.Sin(Time.time * 1.55f) * (1 - .7f * stride);
            float side = Mathf.Sin(ph) * stride;
            float heave = (-step * stride * (.005f + run * .008f) + breath * .004f) * hold;
            float flinch = a.flinch * a.flinch;
            roll += (side * (.32f + run * .28f) + .08f * breath) * hold;
            var delta = right * (side * .009f * hold) + Vector3.up * (heave - .014f * flinch) - forward * (.040f * flinch);
            eye += delta;
            if (dt > 0) headHeight = Mathf.SmoothDamp(headHeight, eye.y - basePos.y, ref headVelocity, .057f, 4, dt);
            eye.y = basePos.y + headHeight;
        }

        // 球體包含近平面的四角，也檢查左右擺動、斜視、樓梯與受擊震動。
        static Vector3 ClearEye(Vector3 origin, Vector3 eye)
        {
            var d = eye - origin;
            float length = d.magnitude;
            if (length > .001f && Physics.SphereCast(origin, .103f, d / length, out var hit, length, 1, QueryTriggerInteraction.Ignore))
                return origin + d * (Mathf.Max(0, hit.distance - .009f) / length);
            return eye;
        }

        public void LookInput()
        {
            yaw += Input.GetAxis("Mouse X") * 2.4f * sens;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.0f * sens, -70, 82);
            float s = Input.mouseScrollDelta.y; if (s != 0) zoom = Mathf.Clamp(zoom * (1 - s * 0.1f), 0.45f, 2.2f);
        }

        void LateUpdate()
        {
            if (cam == null) return;
            Resize();
            Vector3 pivot; float want; float wantFov = 60;
            if (G.hud && G.hud.state == Hud.State.Title && WorldMap.H != null && G.Ready)
            {
                // 標題畫面：環繞王城
                float t = Time.time * 0.035f + 3.6f; var c = WorldMap.Get(PoiType.City).Pos;
                var p = c + new Vector3(Mathf.Cos(t) * 440, 118 + 24 * Mathf.Sin(t * 1.7f), Mathf.Sin(t) * 440);
                p.y = Mathf.Max(p.y, WorldMap.Height(p.x, p.z) + 18);
                cam.transform.position = p; cam.transform.rotation = Quaternion.LookRotation(c + Vector3.up * 24 - p); cam.fieldOfView = 55; focus = c + Vector3.up * 10; SyncRefl(); init = false; return;
            }
            if (G.player && G.hud.state == Hud.State.Gear)
            {
                var gp = G.player.transform.position; var gd = Quaternion.Euler(0, G.player.heading + 152 + G.hud.gearYaw, 0) * Vector3.forward; var cpos = gp - gd * 3.3f + Vector3.up * 1.35f; cpos.y = Mathf.Max(cpos.y, WorldMap.Height(cpos.x, cpos.z) + 0.4f); var sidev = Vector3.Cross(Vector3.up, gd);
                if(G.hud.portrait)
                {
                    G.player.rig.t["head"].rotation=Quaternion.Euler(0,G.player.heading,0);
                    var target=G.player.rig.t["head"].position+Vector3.up*.093f;
                    cam.nearClipPlane=.05f;cam.fieldOfView=fov=31;
                    cam.transform.SetPositionAndRotation(target-gd*.97f-sidev*.135f+Vector3.up*.026f,Quaternion.LookRotation(gd-Vector3.up*.026f));
                    focus=gp;init=false;SyncRefl();return;
                }
                cam.nearClipPlane = 0.1f; cam.fieldOfView = 46; fov = 46; cam.transform.SetPositionAndRotation(cpos - sidev * 0.62f, Quaternion.LookRotation(gd * 3.3f - Vector3.up * 0.34f)); focus = gp; init = false; SyncRefl(); return;
            }
            if (!G.player || !G.Ready) return;
            var pl = G.player; Mount mt = pl.mount;
            float up = 1.55f; want = 5.2f; Vector3 v = pl.body.vel;
            if (mt is Horse) { up = 2.3f; want = 7.2f; v = mt.body.vel; wantFov += Mathf.Clamp(v.magnitude - 9, 0, 14) * 0.9f; }
            if (mt is Dragon) { up = 4.4f; want = 17f; v = mt.body.vel; wantFov += Mathf.Clamp(v.magnitude - 18, 0, 50) * 0.42f; }
            Vector3 basePos = mt ? mt.transform.position : pl.transform.position;
            pivot = Resting.Active ? Resting.Focus : basePos + Vector3.up * up;
            if (!init) { smooth = pivot; dist = want * zoom; init = true; }
            smooth = Vector3.Lerp(smooth, pivot, 1 - Mathf.Exp(-(mt is Dragon ? 9 : 14) * Time.deltaTime));
            if ((smooth - pivot).sqrMagnitude > 900) smooth = pivot;
            if (pl.combat) wantFov -= pl.combat.zoom * 15;
            Springs(); if (!firstPerson) { fov = Mathf.Lerp(fov, wantFov, 1 - Mathf.Exp(-3 * Time.deltaTime)); cam.fieldOfView = fov - zoomP; }
            var rot = Quaternion.Euler(pitch, yaw, 0);
            focus = basePos;
            cam.nearClipPlane = firstPerson ? .028f : .2f;
            if (firstPerson && !(pl.combat && pl.combat.dead))
            {
                var fw = Quaternion.Euler(0, yaw, 0) * Vector3.forward; Vector3 eye; float roll = 0;
                if (mt) init2 = false;
                if (mt is Dragon dg) { eye = dg.seat.position + dg.rig.root.up * 1.00f + fw * 0.20f; roll = dg.Bank * 0.55f; }
                else if (mt) eye = mt.seat.position + Vector3.up * 0.84f + fw * 0.20f;
                else
                {
                    float hy = pl.body.water ? 1.40f : 1.64f + (pl.rig.t["head"].position.y - basePos.y - 1.565f) * 0.7f;
                    // 鏡頭跟著頭部前後移動，身體前傾時胸口才不會擋住視線
                    var ho = pl.rig.t["head"].position - basePos; ho.y = 0; float hf = Mathf.Clamp(Vector3.Dot(ho, fw), -0.10f, 0.40f), hs = Mathf.Clamp(Vector3.Dot(ho, rot * Vector3.right), -0.08f, 0.08f); if (!init2) { headHeight = hy; headVelocity = 0; }
                    eyeF = init2 ? Mathf.Lerp(eyeF, hf, 1 - Mathf.Exp(-(hf > eyeF ? 40 : 14) * Time.deltaTime)) : hf; init2 = true;
                    float ef = eyeF + 0.02f + Mathf.Clamp01((pitch - 25) / 45) * 0.08f; var o0 = basePos + Vector3.up * hy;
                    eye = o0 + fw * ef + rot * Vector3.right * (hs * 0.4f);
                    BodyMotion(pl, basePos, rot * Vector3.right, fw, ref eye, ref roll);
                }
                if (shake > 0) { eye += Random.insideUnitSphere * shake * 0.04f; shake = Mathf.Max(0, shake - Time.deltaTime * 2); }
                if (!mt) eye = ClearEye(basePos + Vector3.up * Mathf.Clamp(eye.y - basePos.y, .45f, 1.38f), eye);
                float fo = pl.anim.Focus; fov = Mathf.Lerp(fov, wantFov + 8 - 11 * fo, 1 - Mathf.Exp(-3 * Time.deltaTime)); cam.fieldOfView = fov - zoomP;
                cam.transform.SetPositionAndRotation(eye, rot * Quaternion.Euler(pun) * Quaternion.Euler(pl.anim.kick + new Vector3(4.5f + Mathf.Sin(Time.time * 1.35f) * .35f, Mathf.Sin(Time.time * .6f) * .5f, 0) * fo) * Quaternion.Euler(0, 0, roll)); if (Time.deltaTime > 0) pl.anim.FirstPersonArms(cam.transform, mt, Time.deltaTime);
                float lookUp=pl.anim.ReadBlade(cam.transform,cam.fieldOfView);
                if(lookUp>0)cam.transform.rotation*=Quaternion.AngleAxis(-lookUp,Vector3.right);
            }
            else
            {
                init2 = false; float d = want * zoom; var back = rot * Vector3.back; float zk = pl.combat ? pl.combat.zoom : 0; d *= Mathf.Lerp(1, 0.5f, zk); var side = rot * Vector3.right * (mt ? 0 : Mathf.Lerp(0.35f, 0.75f, zk));
                var o = smooth + side;
                if (Physics.SphereCast(o, 0.28f, back, out var hit, d, 1 << 0, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0.6f, hit.distance);
                for (float s = 0.5f; s < d; s += 0.5f) { var q = o + back * s; if (q.y < WorldMap.Height(q.x, q.z) + 0.35f) { d = Mathf.Max(0.8f, s - 0.4f); break; } }
                dist = d < dist ? Mathf.Lerp(dist, d, 1 - Mathf.Exp(-22 * Time.deltaTime)) : Mathf.Lerp(dist, d, 1 - Mathf.Exp(-4 * Time.deltaTime));
                var p = o + back * dist;
                p.y = Mathf.Max(p.y, Mathf.Max(WorldMap.Height(p.x, p.z) + 0.45f, 0.5f));
                if (shake > 0) { p += Random.insideUnitSphere * shake * 0.12f; shake = Mathf.Max(0, shake - Time.deltaTime * 2); }
                cam.transform.SetPositionAndRotation(p, rot * Quaternion.Euler(pun * .55f));
            }
            SyncRefl();
        }

        Vector3 waterCheck;
        bool checkedWater, nearWater;
        bool WaterInRange(Vector3 eye)
        {
            if(!G.Ready) return false;
            if (G.player && G.player.transform.position.y < .15f && eye.y<20) return true;
            if (checkedWater && (eye-waterCheck).sqrMagnitude<16*16) return nearWater;
            waterCheck=eye; checkedWater=true;
            if(eye.y>95 || WorldMap.Height(eye.x,eye.z)<.8f) return nearWater=true;
            // Sample once per 16 m of travel. The sky remains visible in distant water.
            for(int z=-9;z<=9;z++)for(int x=-9;x<=9;x++)
                if(x*x+z*z<=81 && WorldMap.Height(eye.x+x*20,eye.z+z*20)<.8f)
                    return nearWater=true;
            return nearWater=false;
        }
        void SyncRefl()
        {
            if (vol) vol.Sync();
            float y = cam.transform.position.y;
            // 附近沒有水時關閉倒影節省效能
            bool on = reflection && y < 900 && WaterInRange(cam.transform.position);
            refl.enabled = on; Shader.SetGlobalFloat("_ReflOn", on ? 1 : 0);
            refl.fieldOfView = cam.fieldOfView; refl.nearClipPlane = 0.2f; refl.farClipPlane = y > 90 ? 2400 : 900; refl.aspect = cam.aspect;
            var w = cam.transform.position; if (G.matWater) { var t = Game.waterT; if (t) t.position = new Vector3(Mathf.Round(w.x / 50) * 50, 0, Mathf.Round(w.z / 50) * 50); }
        }
    }

    public class Reflector : MonoBehaviour
    {
        public CameraRig rig; Camera c;
        void Awake() { c = GetComponent<Camera>(); UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += OnBeginCam; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += OnEndCam; }
        void OnDestroy() { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= OnBeginCam; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= OnEndCam; }
        void OnBeginCam(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam) { if (cam == c) Setup(); }
        void OnEndCam(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam) { if (cam == c) GL.invertCulling = false; }
        void Setup()
        {
            var m = rig.cam; var R = Matrix4x4.identity; R.m11 = -1; // 對 y = 0 平面鏡射
            c.worldToCameraMatrix = m.worldToCameraMatrix * R;
            var p = m.transform.position; transform.position = new Vector3(p.x, -p.y, p.z);
            var e = m.transform.eulerAngles; transform.eulerAngles = new Vector3(-e.x, e.y, 0);
            c.projectionMatrix = Matrix4x4.Perspective(m.fieldOfView, m.aspect, c.nearClipPlane, c.farClipPlane);
            var v = c.worldToCameraMatrix; var pp = v.MultiplyPoint(new Vector3(0, -0.05f, 0)); var pn = v.MultiplyVector(Vector3.up).normalized;
            c.projectionMatrix = c.CalculateObliqueMatrix(new Vector4(pn.x, pn.y, pn.z, -Vector3.Dot(pp, pn)));
            GL.invertCulling = true;
        }
    }

    /// 每格更新一面的小型環境貼圖，供金屬、窗戶、積水反射
    [DefaultExecutionOrder(500)]
    public class EnvProbe : MonoBehaviour
    {
        public CameraRig rig; Camera c; RenderTexture cube; int face, warm, skip; Vector3 lastCapture; bool underRoof;
        void Start()
        {
            c = gameObject.AddComponent<Camera>(); c.enabled = false; c.allowHDR = true; c.allowMSAA = false; c.renderingPath = RenderingPath.Forward; c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = 0.5f; c.farClipPlane = 900; c.useOcclusionCulling = false;
            c.cullingMask = ~((1 << G.LayerGrass) | (1 << G.LayerWater) | (1 << G.LayerActor));
            cube = new RenderTexture(96, 96, 16, RenderTextureFormat.ARGBHalf) { dimension = UnityEngine.Rendering.TextureDimension.Cube, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, name = "EnvCube" };
            Shader.SetGlobalTexture("_EnvCube", cube); Shader.SetGlobalFloat("_EnvOn", 0);
        }
        void OnDestroy() { Shader.SetGlobalFloat("_EnvOn", 0); if (cube) cube.Release(); }
        void LateUpdate()
        {
            if (!G.Ready || !rig.cam) return;
            int env=G.hud.save.envMode;
            if(env==2){warm=0;Shader.SetGlobalFloat("_EnvOn",0);return;}
            bool indoor=G.sfx.Indoor>.55f;
            if((rig.focus-lastCapture).sqrMagnitude>28*28 || indoor!=underRoof){warm=0;underRoof=indoor;}
            int interval=env==1?22:env==3?(Enemies.Fight?4:2):(Enemies.Fight?8:5);
            if (warm >= 6 && ++skip % interval != 0) return;
            c.farClipPlane = rig.refl.enabled ? 450 : 180;
            lastCapture=rig.focus;transform.position = rig.focus + Vector3.up * (indoor?1.36f:1.7f); transform.rotation = Quaternion.identity;
            float sd = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 0; Shader.SetGlobalFloat("_EnvOn", 0);
            // Do not bind the writing face as a live shader input, even when
            // the shader takes the no-reflections branch.
            Shader.SetGlobalTexture("_EnvCube",(Texture)null);
            try{c.RenderToCubemap(cube, 1 << face);}
            finally{ Shader.SetGlobalTexture("_EnvCube",cube);QualitySettings.shadowDistance=sd; }
            face = (face + 1) % 6; if (warm < 6) warm++; Shader.SetGlobalFloat("_EnvOn", warm >= 6 ? 1 : 0);
        }
    }

    /// 在太陽陰影計算時插入體積光
    public class VolumeLight : MonoBehaviour
    {
        public CameraRig rig; public RenderTexture rt; Material m; Texture2D gh;
        void Start()
        {
            m = new Material(Shader.Find("Hidden/Medieval/PixelVolume"));
        }
        /// URP 沒有 LightEvent command buffer，改在後製前手動 blit（深度貼圖此時仍綁定）。
        public void Render() { if (rt && m) Graphics.Blit(Texture2D.blackTexture, rt, m, 0); }
        void OnDestroy() { if (rt) rt.Release(); if (gh) Destroy(gh); }
        public void Sync()
        {
            if (!rig || !rig.Target || m == null) return;
            if (!rig.volumetric) {
                if(rt){rt.Release();Destroy(rt);rt=null;}
                return;
            }
            int h = Mathf.Min(540, rig.Target.height/2);
            int w = Mathf.Max(1, Mathf.RoundToInt(h*(float)rig.Target.width/rig.Target.height));
            if (!rt || rt.width != w || rt.height != h)
            {
                if(rt){rt.Release();Destroy(rt);} rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "VolRT" }; rt.Create();
                var oldTarget=RenderTexture.active;RenderTexture.active=rt;GL.Clear(false,true,Color.clear);RenderTexture.active=oldTarget;
            }
            var c = rig.cam; var t = c.transform; float k = Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad); float gy = WorldMap.H != null ? Mathf.Max(0, WorldMap.Height(t.position.x, t.position.z)) : 0;
            m.SetVector("_VCamPos", new Vector4(t.position.x, t.position.y, t.position.z, gy)); m.SetVector("_VFwd", t.forward); m.SetVector("_VRight", t.right * k * c.aspect); m.SetVector("_VUp", t.up * k); m.SetVector("_VRes", new Vector4(w, h, 0, 0)); m.SetFloat("_VDist", 170);
            if (!gh && WorldMap.H != null && G.Ready) { const int n = 768; gh = new Texture2D(n, n, TextureFormat.RHalf, false, true) { wrapMode = TextureWrapMode.Clamp, name = "地面高度" }; var d = new ushort[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) d[j * n + i] = Mathf.FloatToHalf(Mathf.Max(0, WorldMap.Height((i + .5f) / n * WorldMap.Size - WorldMap.Half, (j + .5f) / n * WorldMap.Size - WorldMap.Half))); gh.SetPixelData(d, 0); gh.Apply(false, true); m.SetTexture("_GroundH", gh); }
            m.SetVector("_MistP", new Vector4(gh ? rig.mist : 0, WorldMap.Half, 1 / WorldMap.Size, 0));
        }
    }

    public class Present : MonoBehaviour
    {
        public CameraRig rig;
        // URP 不呼叫 OnRenderImage；後製完成的畫面用 IMGUI 貼滿螢幕（HUD 在其上）。
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !rig) return;
            var tex = rig.Posted; if (!tex) return;
            GUI.depth = 1000; GUI.matrix = Matrix4x4.identity;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tex, ScaleMode.StretchToFill, false);
        }
    }

    public class PixelPost : MonoBehaviour
    {
        CameraRig rig; Material m;
        public float ao = 0.85f, bloom = 0.60f, outline = 1, levels = 44;
        Texture3D density;
        public RenderTexture Final { get; private set; }
        public void Init(CameraRig r) {
            rig=r; m=new Material(Shader.Find("Hidden/Medieval/PixelPost"));
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += OnEndCam;
            density=new Texture3D(64,64,64,TextureFormat.R8,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Repeat};
            density.SetPixelData(Resources.Load<TextAsset>("Cirrus").bytes,0);
            density.Apply(false,true);
            m.SetTexture("_Wisps",density);
        }
        void OnDestroy(){UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= OnEndCam; if(density)Destroy(density);if(m)Destroy(m);if(Final){Final.Release();Destroy(Final);}}
        void OnEndCam(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam) { if (rig && cam == rig.cam && rig.Target) Process(rig.Target); }
        RenderTexture SkyBank(Camera c,RenderTexture src,float tan){
            if(!G.Ready)return null;
            var anchor=WorldMap.Get(PoiType.Sky).Pos-Vector3.up*192;
            var pos=anchor+G.sky.BankDrift;
            m.SetVector("_CloudAnchor",anchor);
            m.SetFloat("_CloudEyeY",c.transform.position.y-anchor.y);
            var eye=c.transform;
            // Frustum against a shared cloud altitude band. Horizontal coverage is global.
            float vertical=tan*(Mathf.Abs(eye.up.y)+Mathf.Abs(eye.right.y)*c.aspect);
            if(eye.position.y<anchor.y-148 && eye.forward.y+vertical<=0 ||
               eye.position.y>anchor.y+148 && eye.forward.y-vertical>=0)return null;
            bool cheap=rig.postMode==1;
            int shrink=Mathf.Max(cheap?4:2,Mathf.CeilToInt(src.height/720f));
            var target=RenderTexture.GetTemporary(src.width/shrink,src.height/shrink,0,RenderTextureFormat.ARGBHalf);
            target.filterMode=FilterMode.Bilinear;target.wrapMode=TextureWrapMode.Clamp;
            m.SetVector("_ViewX",eye.right*tan*c.aspect);m.SetVector("_ViewY",eye.up*tan);
            m.SetVector("_ViewFront",eye.forward);m.SetVector("_Bank",pos);
            m.SetInteger("_Samples",cheap?9:rig.postMode==2?25:17);
            Graphics.Blit(src,target,m,6);return target;
        }
        void Process(RenderTexture s)
        {
            if (!Final || Final.width != s.width || Final.height != s.height)
            {
                if (Final) { Final.Release(); Destroy(Final); }
                Final = new RenderTexture(s.width, s.height, 0, RenderTextureFormat.ARGB32) { name = "PostRT", filterMode = FilterMode.Bilinear };
            }
            var d = Final; d.filterMode = s.filterMode;
            if (rig.vol) rig.vol.Render();
            var c = rig.cam; float t = Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad);
            m.SetVector("_Tan", new Vector4(t * c.aspect, t, 0, 0));
            int w = s.width, h = s.height;
            bool simple=rig.postMode==1, soft=rig.postMode==2;
            RenderTexture a=null;
            if(rig.contactMode!=1) {
                m.SetFloat("_AOSamples",rig.contactMode==2?20:12);
                int aoHeight = Mathf.Min(h,rig.contactMode==2 ? 1080 : 720);
                int aoWidth = Mathf.RoundToInt(aoHeight*(float)w/h);
                a=RenderTexture.GetTemporary(aoWidth,aoHeight,0,RenderTextureFormat.R8);
                a.filterMode=FilterMode.Point;
                m.SetVector("_AOSize",new Vector4(aoWidth,aoHeight,1f/aoWidth,1f/aoHeight));
                Graphics.Blit(s,a,m,0);
            }
            var b0 = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.ARGBHalf); var b1 = RenderTexture.GetTemporary(w / 4, h / 4, 0, RenderTextureFormat.ARGBHalf); var b2 = RenderTexture.GetTemporary(w / 4, h / 4, 0, RenderTextureFormat.ARGBHalf);
            s.filterMode = FilterMode.Bilinear; b0.filterMode = b1.filterMode = b2.filterMode = FilterMode.Bilinear;
            Graphics.Blit(s, b0, m, 1); Graphics.Blit(b0, b1);
            for (int i = 0; i < (simple?1:2); i++) { m.SetVector("_BlurDir", new Vector4(1 + i, 0, 0, 0)); Graphics.Blit(b1, b2, m, 2); m.SetVector("_BlurDir", new Vector4(0, 1 + i, 0, 0)); Graphics.Blit(b2, b1, m, 2); }
            // 太陽光束
            var vp = c.WorldToViewportPoint(c.transform.position + rig.sunDir * 1000);
            float vis = vp.z > 0 ? Mathf.Clamp01(1.6f - Mathf.Max(Mathf.Abs(vp.x - 0.5f), Mathf.Abs(vp.y - 0.5f)) * 1.5f) : 0;
            var r0 = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.R8); var r1 = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.R8); r0.filterMode = r1.filterMode = FilterMode.Bilinear;
            m.SetVector("_SunUV", new Vector4(vp.x, vp.y, vis, c.aspect));
            if (!simple && vis > 0.01f && rig.rayColor.maxColorComponent > 0.01f)
            {
                Graphics.Blit(s, r0, m, 3); m.SetVector("_BlurDir", new Vector4(0.75f, 0, 0, 0)); Graphics.Blit(r0, r1, m, 4);
                m.SetVector("_BlurDir", new Vector4(0.12f, 0, 0, 0)); Graphics.Blit(r1, r0, m, 4);
            }
            else Graphics.Blit(Texture2D.blackTexture, r0);
            s.filterMode = FilterMode.Point;
            m.SetTexture("_AOTex", a ? (Texture)a : Texture2D.whiteTexture); m.SetTexture("_BloomTex", b1); m.SetTexture("_RayTex", r0);
            m.SetVector("_RayColor", rig.rayColor * 1.7f);
            var rd = c.transform.InverseTransformDirection(rig.lightDir); m.SetVector("_RayColorDir", rd); m.SetTexture("_VolTex", rig.vol && rig.vol.rt ? (Texture)rig.vol.rt : Texture2D.blackTexture); m.SetFloat("_VolOn", rig.vol && rig.vol.rt && rig.volumetric ? 1 : 0); m.SetVector("_VolColor", rig.volColor); m.SetFloat("_MistOn", rig.vol && rig.vol.rt ? 1 : 0);
            m.SetFloat("_AOStrength",!a?0:rig.contactMode==2?1.1f:ao);
            m.SetFloat("_Bloom",bloom*(soft?1.07f:simple?.52f:.82f));
            m.SetFloat("_Outline",rig.pixelStyle?outline:soft?.08f:.17f);
            m.SetFloat("_Levels",rig.pixelStyle?levels:255);
            m.SetFloat("_PixelSize",rig.pixelStyle?Mathf.Max(1,Mathf.RoundToInt(h/360f)):1);
            m.SetFloat("_Wet", G.sky ? G.sky.rain : 0); m.SetFloat("_Underwater", 0); m.SetFloat("_LensRain", rig.lensRain); m.SetVector("_LensGore", rig.GoreV);
            Filters.Apply(m);
            var clouds=SkyBank(c,s,t);
            m.SetTexture("_SkyBank",clouds?(Texture)clouds:Texture2D.blackTexture);
            m.SetFloat("_ShowBank",clouds?1:0);
            Graphics.Blit(s, d, m, 5);
            if(clouds)RenderTexture.ReleaseTemporary(clouds);
            if(a)RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b0); RenderTexture.ReleaseTemporary(b1); RenderTexture.ReleaseTemporary(b2); RenderTexture.ReleaseTemporary(r0); RenderTexture.ReleaseTemporary(r1);
        }
    }
}
