using UnityEngine;
namespace Medieval
{
    public partial class Hud
    {
        bool videoMenu, filterMenu;
        int lastShadow=-1,lastLimit=-1;
        const string DisplayModeKey="medieval_display_mode";
        const string OutputKey="medieval_output_height", StyleKey="medieval_pixel_style", WaterKey="medieval_water_quality";
        int outputHeight, waterQuality, pixelStyle;
        Vector2Int desktopBeforeExclusive;
        static readonly int[] OutputHeights={0,720,900,1080,1440,2160};
        static readonly string[] Styles={"細緻","像素"};
        static readonly string[] WaterLevels={"低","中","高"};
        int displayMode=-1;
        static readonly (string name, FullScreenMode mode)[] DisplayModes={
            ("視窗化", FullScreenMode.Windowed),
            ("全螢幕", FullScreenMode.ExclusiveFullScreen),
            ("視窗化全螢幕（無邊框）", FullScreenMode.FullScreenWindow)
        };
        static readonly string[] Profiles={"均衡","效能優先","精緻","自訂","內顯省電"};
        static readonly string[] Shadows={"中・柔和 125m","低・硬邊 60m","關","高・四級 166m"};
        static readonly string[] Grass={"完整","近景","稀疏","關"};
        static readonly string[] Crowd={"32 人","24 人","16 人","40 人","10 人"};
        static readonly string[] Hair={"11 公尺","7 公尺","4 公尺","15 公尺"};
        static readonly string[] Reflections={"中","低","關","高"};
        static readonly string[] Limits={"同步螢幕","不限","60 FPS","90 FPS","120 FPS","30 FPS"};
        static readonly string[] Lighting={"中・自然","低・精簡","高・柔光"};
        static readonly string[] Contact={"中・12 點","關","高・20 點"};
        static readonly int[] Rate={-1,-1,60,90,120,30};
        string PresetName()=>Profiles[Mathf.Clamp(save.videoPreset,0,4)];
        public void Preset(int id)
        {
            save.videoPreset=id;
            save.textureDrop=id==4?2:id==1?1:0;
            save.filtering=id==4?1:id==1?2:id==2?4:0;
            save.quality=id==1?2:id==2?CameraRig.Heights.Length-1:3;
            save.shadowMode=id==1?1:id==2?3:0;
            save.refl=id!=1;
            save.grassMode=id==1?2:0;save.crowdMode=id==1?2:0;
            save.hairRange=id==1?2:id==2?3:0;save.envMode=id==1?2:id==2?3:0;
            waterQuality=id==2?2:id==0?1:0;
            save.fpsLimit=id==1?1:0;
            save.lightMode=save.ambientMode=id;
            if(id==4){
                save.quality=0;save.shadowMode=2;save.refl=false;
                save.grassMode=2;save.crowdMode=4;save.hairRange=2;
                save.envMode=2;save.lightMode=save.ambientMode=1;save.fpsLimit=5;
            }
            CommitVideo();
        }
        static readonly string[] TextureLevels={"原始","1/2","1/4","1/8"};
        static readonly string[] Filtering={"標準","1×","2×","4×","8×","16×"};
        int activeFilter=-1;
        void FilterTextures(){
            int mode=Mathf.Clamp(save.filtering,0,5);
            if(activeFilter==mode || !Shader.GetGlobalTexture("_ModTex"))return;
            activeFilter=mode;
            foreach(var name in new[]{"_ModTex","_ModMat","_PixTex","_PixMat","_KingOil","_CourtOil","_ForgeTex"}){
                var tex=Shader.GetGlobalTexture(name);
                if(tex)tex.anisoLevel=mode==0?(name=="_ModTex"?4:2):1<<(mode-1);
            }
        }
        void LoadDisplayMode()
        {
            outputHeight=PlayerPrefs.GetInt(OutputKey,-1);
            if(outputHeight>=0 && System.Array.IndexOf(OutputHeights,outputHeight)<0)
                outputHeight=0;
            pixelStyle=Mathf.Clamp(PlayerPrefs.GetInt(StyleKey,0),0,1);
            waterQuality=Mathf.Clamp(PlayerPrefs.GetInt(WaterKey,1),0,2);
            int saved=PlayerPrefs.GetInt(DisplayModeKey,-1);
            // 首次啟動沿用系統視窗狀態，最大化視窗也歸在視窗化。
            displayMode=0;
            for(int i=0;i<DisplayModes.Length;i++)
                if(DisplayModes[i].mode==Screen.fullScreenMode)displayMode=i;
            bool hasMode=saved>=0 && saved<DisplayModes.Length;
            if(hasMode) displayMode=saved;
            if(hasMode || outputHeight>=0) ApplyOutput();
        }
        Vector2Int DesktopSize()
        {
            // 獨佔全螢幕會改變系統目前的顯示模式，保留切換前的桌面尺寸。
            if(Screen.fullScreenMode==FullScreenMode.ExclusiveFullScreen)
            {
                if(desktopBeforeExclusive.x>0) return desktopBeforeExclusive;
                // 遊戲直接以獨佔模式啟動時，從目前螢幕支援的模式取得最大尺寸。
                var modes=Screen.resolutions;
                if(modes.Length>0) return new Vector2Int(modes[modes.Length-1].width,modes[modes.Length-1].height);
            }
            var monitor=Screen.mainWindowDisplayInfo;
            if(monitor.width>0 && monitor.height>0) return new Vector2Int(monitor.width,monitor.height);
            var resolution=Screen.currentResolution;
            return new Vector2Int(Mathf.Max(1,resolution.width),Mathf.Max(1,resolution.height));
        }
        Vector2Int OutputSize(Vector2Int desktop)
        {
            if(outputHeight<0) return new Vector2Int(Screen.width,Screen.height);
            if(outputHeight==0 || outputHeight>=desktop.y) return desktop;
            return new Vector2Int(Mathf.RoundToInt(outputHeight*(float)desktop.x/desktop.y),outputHeight);
        }
        void ApplyOutput()
        {
            var mode=DisplayModes[displayMode].mode;
            var desktop=DesktopSize();
            if(mode==FullScreenMode.ExclusiveFullScreen && Screen.fullScreenMode!=mode)
                desktopBeforeExclusive=desktop;
            if(outputHeight<0) Screen.fullScreenMode=mode;
            else
            {
                var size=OutputSize(desktop);
                Screen.SetResolution(size.x,size.y,mode);
            }
        }
        void CommitVideo()
        {
            ApplySettings();
            PlayerPrefs.SetInt(StyleKey,pixelStyle);
            PlayerPrefs.SetInt(WaterKey,waterQuality);
            PlayerPrefs.SetInt(OutputKey,outputHeight);
            Store();
        }
        void ApplyVideo()
        {
            if(displayMode<0)LoadDisplayMode();
            G.cam.waterQuality=waterQuality;
            G.cam.pixelStyle=pixelStyle==1;
            FilterTextures();
            bool economical=save.lightMode==1;
            Shader.SetGlobalFloat("_FinishStrength",economical ? 0f : save.lightMode==2 ? 1f : .78f);
            if(G.veg){G.veg.treeDistance=economical?580:1150;G.veg.horizonDistance=save.videoPreset==4?1270:economical?2100:4300;}
            G.cam.volumetric=save.lightMode!=1 && save.shadowMode!=2;
            G.cam.postMode=save.lightMode;
            G.cam.contactMode=save.ambientMode;
            if(lastShadow!=save.shadowMode)
            {
                lastShadow=save.shadowMode;
                bool off=lastShadow==2, cheap=lastShadow==1;
                QualitySettings.shadows=off?ShadowQuality.Disable:cheap?ShadowQuality.HardOnly:ShadowQuality.All;
                QualitySettings.shadowDistance=off?0:cheap?60:lastShadow==3?166:125;
                QualitySettings.shadowResolution=cheap?ShadowResolution.Medium:lastShadow==3?ShadowResolution.VeryHigh:ShadowResolution.High;
                QualitySettings.shadowCascades=off||cheap?0:lastShadow==3?4:2;
                // 把近段集中在腳邊與街巷。高階在約 10、31、75 公尺切換。
                QualitySettings.shadowCascade2Split=.16f;
                QualitySettings.shadowCascade4Split=new Vector3(.06f,.19f,.45f);
                if(G.sky && G.sky.sun)G.sky.sun.shadows=off?LightShadows.None:cheap?LightShadows.Hard:LightShadows.Soft;
            }
            if(lastLimit!=save.fpsLimit)
            {
                lastLimit=Mathf.Clamp(save.fpsLimit,0,Rate.Length-1);
                QualitySettings.vSyncCount=lastLimit==0?1:0;
                Application.targetFrameRate=Rate[lastLimit];
            }
        }
        void VideoPanel(float W)
        {
            float x=W*.5f-450,y=76;
            Panel(x,y,900,942);Text(x,y+26,900,58,"畫面設定　·　"+PresetName(),40,Gold);
            for(int i=0;i<4;i++){
                int preset=i==3?4:i;
                if(Button(x+48+i*204,y+111,193,64,Profiles[preset]))Preset(preset);
            }
            void Cycle(int row,int col,string title,ref int mode,string[] names)
            {
                if(Button(x+48+col*410,y+192+row*74,394,62,title+"　"+names[Mathf.Clamp(mode,0,names.Length-1)],23))
                {mode=(mode+1)%names.Length;save.videoPreset=3;CommitVideo();}
            }
            Cycle(0,0,"渲染高度",ref save.quality,Pixels);
            Cycle(0,1,"陰影",ref save.shadowMode,Shadows);
            Cycle(1,0,"草地",ref save.grassMode,Grass);
            Cycle(1,1,"居民上限",ref save.crowdMode,Crowd);
            Cycle(2,0,"髮絲細節",ref save.hairRange,Hair);
            Cycle(2,1,"環境反射",ref save.envMode,Reflections);
            Cycle(3,0,"幀數上限",ref save.fpsLimit,Limits);
            if(Button(x+458,y+414,394,62,"水面倒影　"+(save.refl?WaterLevels[waterQuality]:"關"),23))
            {
                if(!save.refl){save.refl=true;waterQuality=0;}
                else if(waterQuality==2) save.refl=false;
                else waterQuality++;
                save.videoPreset=3;
                CommitVideo();
            }
            Cycle(4,0,"光影層次",ref save.lightMode,Lighting);
            Cycle(4,1,"環境遮蔽",ref save.ambientMode,Contact);
            Cycle(5,0,"材質解析度",ref save.textureDrop,TextureLevels);
            Cycle(5,1,"非等向過濾",ref save.filtering,Filtering);
            var desktop=DesktopSize();
            var size=OutputSize(desktop);
            bool native=outputHeight==0 || outputHeight>=desktop.y;
            string output=native?"桌面原生 ":"";
            if(Button(x+48,y+636,394,62,$"解析度　{output}{size.x}×{size.y}",22))
            {
                int next=native?1:System.Array.IndexOf(OutputHeights,outputHeight)+1;
                outputHeight=next<OutputHeights.Length && OutputHeights[next]<desktop.y ? OutputHeights[next] : 0;
                ApplyOutput();
                CommitVideo();
            }
            Cycle(6,1,"畫面風格",ref pixelStyle,Styles);
            if(Button(x+48,y+710,394,62,"顯示模式　"+DisplayModes[displayMode].name,22))
            {
                displayMode=(displayMode+1)%DisplayModes.Length;
                ApplyOutput();
                PlayerPrefs.SetInt(DisplayModeKey,displayMode);
                PlayerPrefs.Save();
            }
            if(Button(x+458,y+710,394,62,"風格濾鏡　"+Filters.All[Mathf.Clamp(save.filter,0,Filters.All.Length-1)].name+"　▶",23))filterMenu=true;
            string note=save.textureDrop==PixelTextures.Drop?$"實際輸出 {Screen.width}×{Screen.height}　渲染 {G.cam.Target.width}×{G.cam.Target.height}　貼圖尺寸重啟後生效":"已選擇新貼圖尺寸，重新啟動遊戲後生效。";
            Text(x+24,y+790,852,42,note,22,Gold);
            if(Button(x+260,y+848,380,66,"套用並返回")){ApplySettings();Store();videoMenu=false;}
        }
        // 靠左的小面板：右邊保留遊戲畫面，選了馬上看得到效果
        void FilterPanel()
        {
            const float x=40,y=60; Panel(x,y,470,960,.90f); Text(x,y+16,470,52,"風格濾鏡",36,Gold);
            for(int i=0;i<Filters.All.Length;i++){
                float by=y+80+i*58; bool on=save.filter==i;
                if(Button(x+28,by,414,52,"")&&!on){save.filter=i;if(save.filterK<.05f)save.filterK=1;}
                if(on)Rect(x+44,by+19,14,14,Gold);
                Text(x+76,by,350,52,Filters.All[i].name,24,on?Gold:Paper,TextAnchor.MiddleLeft);
            }
            float z=y+80+Filters.All.Length*58+8;
            save.filterK=Bar(x+28,z,"強度",save.filterK);save.filterV=Bar(x+28,z+48,"暗角",save.filterV);save.filterG=Bar(x+28,z+96,"顆粒",save.filterG);
            if(Button(x+28,z+156,200,60,"還原")){save.filter=0;save.filterK=1;save.filterV=save.filterG=0;}
            if(Button(x+242,z+156,200,60,"完成")){Store();filterMenu=false;}
        }
        float Bar(float x,float y,string name,float v)
        {
            Text(x,y,70,40,name,22,Paper,TextAnchor.MiddleLeft); float a=x+82,w=250; Rect(a,y+16,w,8,Ink);Rect(a,y+16,w*v,8,Gold);Rect(a+w*v-8,y+8,16,24,Paper);Text(a+w+12,y,70,40,Mathf.RoundToInt(v*100)+"%",20,Paper,TextAnchor.MiddleLeft);
            var e=Event.current;var hit=new Rect(a-12,y,w+24,40);
            if((e.type==EventType.MouseDown||e.type==EventType.MouseDrag)&&hit.Contains(e.mousePosition)){v=Mathf.Clamp01((e.mousePosition.x-a)/w);e.Use();}
            return v;
        }
        static readonly string[] Pixels={"270p","360p","480p","720p","900p","1080p","1440p","同輸出"};
    }
}
