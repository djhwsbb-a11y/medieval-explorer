# Claude 接手報告｜艾登堡紀行
2026-12-26 16:15（台北） · Unity 6000.3.31f1 · Windows

## 本輪完成（Claude）

1. **白色方塊：原因找到並修正。** `Armor.cs` 的 `Par()` 在收成一點的甲片邊緣會產生長度為零的法線（王國騎士、黑騎士、北境戰士、城門衛兵、流浪騎士的頭盔）。著色器正規化後變成 NaN，單一像素經過泛光（1/2 → 1/4 → 兩輪模糊）被擴成約 100×104 像素的灰白方塊。與 EnvProbe 的 96×96 無關，尺寸只是巧合。
   - `MB.MendNormals()`：建立網格前改用所在三角面的方向。
   - `PixelCommon.cginc`：`SafeN`、`Good`、`Finite`；`PixelLit` 輸出與 `PixelPost` 取樣都會擋掉無效值。
   - 編輯器實測（關掉修正／開啟修正，同一批網格）：靜止轉鏡頭 160 幀中王國騎士 35 → 0、黑騎士 38 → 0、北境戰士 17 → 0、城門衛兵 15 → 0、流浪騎士 46 → 0（修正後的命中經看圖為蠟燭、天空誤判，只逐張看過其中三張）；揮劍 408 幀中王國騎士 6 → 0。方塊實際顏色約 (166,161,153)，偵測時不要只找亮度 238 以上。
2. **王座坐姿**：`WorldPieces` kind 4 depth -.025 → .028；`Seated.seatOut` 只對王座多伸 .045。
3. **飛龍動作**：`Dragon.Attitude/Balance`。原地上升後仰約 36 度，俯衝收翼，拉起與煞車張翼，下降微仰伸腳。速度參數（40／78／14）未改。
4. **飛行音效**：`Sfx.Gear3`，新增 L_helmWind、L_armorWind、L_capeWind、L_wingWind、wingSnap，全部由原有真實錄音製作。依裝備、頭盔、披風、空速、轉彎與俯衝變化。
5. **風格濾鏡**：`Filters.cs`、`DisplayOptions.FilterPanel`。十種風格，可調強度、暗角、顆粒，預設原色。

還原點：`HandOff/backup_1540.zip`（解壓覆蓋 Assets，並刪除 `Assets/Scripts/Filters.cs`）。

## 尚未驗證

- 以上都在編輯器測試。打包版的白塊、坐姿、起身、第一人稱騎龍視角請再實玩確認。
- 其他待辦照《交接說明.md》。

---

（以下為上一輪 ChatGPT 的原始報告，白塊與王座兩項已處理）

2026-12-26 15:42（台北） · Unity 6000.3.31f1 · Windows

**先修間歇性白色方塊，再調王座腿部。兩項都還沒有修好。** 請直接接續，逐項編譯並實機驗證。玩家希望測試時能在電腦上看到遊戲畫面。完整需求和前版驗證請讀同層《交接說明.md》。

## 版本與保護範圍

- 正式專案 `C:\Users\djhws\Documents\MedievalExplorer`，執行檔 `Build\艾登堡紀行.exe`。15:34 版 Windows 建置 0 錯誤，DX12 和 DX11 背景啟動均成功載入世界。這只驗證載入，沒有證明白塊消失。
- 玩家從 `C:\Users\djhws\OneDrive\桌面\艾登堡紀行_Windows` 啟動，這次已核對 Assembly-CSharp.dll 與正式 Build 的 SHA-256 相同。該局 Player.log 是 Direct3D 12，RTX 4070 Ti，1920×1080。不要關玩家的遊戲或 Unity，不要覆蓋 OneDrive、Downloads 或玩家存檔。測試使用隔離副本。
- 資料夾 [HandOff/WhiteTile_1540](HandOff/WhiteTile_1540/) 內有玩家照片、影片、試坐截圖、八份目前正式原始碼備份、測試紀錄與四份標有「診斷」的程式。正式專案本輪未改玩法，也沒重打包。`HandOff\Flight_1507\Build` 是更早的舊版，不是目前基準。

## 1　白色方塊，優先處理

- 請先看[王座近照](HandOff/WhiteTile_1540/王座白塊_玩家照片.jpg)（橫向轉看）和[路上錄影](HandOff/WhiteTile_1540/路上閃白_玩家錄影.mov)。第 0.13 秒遮頭，第 1.22 秒遮腿，但 E 交談提示仍顯示在上方。新照片在王座室內坐著時白塊蓋住頭盔。不要只查路人或天氣。桌面版實際仍會閃。
- 上輪已撤除 Wayside 的旅人光源、讓 Town 衛兵光源跟隨實際火把，CameraRig 暫時解除反射圖綁定、清除體積光緩衝，PixelPost 防止零半徑雨滴計算。白塊仍在，不要把這些當結案。舊測試共 380 幀只讀低解析度 G.cam.Target，沒有檢查玩家最終畫面。
- 玩家存檔對應設定為 quality=5（1080p）、envMode=0、lightMode=2、ambientMode=2、shadowMode=3、refl=true、fpsLimit=0、第三人稱。王座世界座標約 (40,63.55,431.44)，玩家在 (40.09,63.04,430.28)。先坐下，從正面對準頭盔，再換角度。試過的正常截圖不能證明間歇故障已消失。
- **待驗證假設**　照片按 UI 比例估算白塊約 96 像素見方，`Assets/Scripts/CameraRig.cs` 的 EnvProbe 恰好使用 96×96 的立方貼圖，一般每 5 幀更新一面。先比對環境反射「標準／關／低頻」和白塊頻率，必要時在副本把 96 改成 64 看白塊是否同步改變。尺寸相似不足以認定原因。再測陰影、後製、顯示鏡頭以及 DX11。若確認和反射有關，優先隔離寫入與取樣，保留武器金屬質感。
- `work\Lab` 已加入只供診斷的 `Assets/Scripts/TileCheck.cs`，配合 Game、Hud、CameraRig 三個測試鉤子。已完成腳本編譯，**還未建置或執行這次的診斷**。由這份 Lab 建獨立 Windows 測試版，工作目錄設為 Lab（要有 DevCommands），使用有畫面的視窗並核對日誌中的實際解析度。測試會自動移到王座，分五組各掃描 108 幀，輸出 [Tile] 紀錄、tile*.png 及命中時同尺寸的 raw*.png，跑完自動退出。先檢查基準圖不是黑屏，再比較最終畫面與主攝影機 RT。掃描器僅篩選亮色橫線，命中仍要目視檢查。未命中請延長，加入玩家同款裝備、相機及實機設定。若兩者皆無白塊而手機拍到，再查顯示合成與外部疊加層。
- 測試 Lab 路徑為 `C:\Users\djhws\Documents\Codex\2026-12-26\chatgpt-md-chatgpt-1-chatgpt-codex\work\Lab`。僅關閉了自己開的背景 Unity。使用 Unity Hub 同版本開 Lab。不要直接發佈這份測試程式，它會自動退出且 Hud 禁寫存檔。只將驗證過的修正合入正式專案，保留 PlayerPrefs，排除 TileCheck、測試用 EnvProbe 欄位、Game 自動測試與 DevTest。請勿把診斷檔整份覆蓋正式檔。

## 2　王座腿往外一點

- [目前試坐](HandOff/WhiteTile_1540/王座試坐_改前.png)。玩家覺得小腿太靠裡面。現有坐下／起身已通過，坐墊世界高 0.5057 m，座向 -Z。請保留六級台階、黑鐵龍首、畫像和其他椅子。
- `Assets/Scripts/WorldPieces.cs` 的 Chair case 4 是王座，h=.389、depth=-.025，大廳縮放 1.3。`Resting.cs` Plan 中王座 stride=.564，SitTick 完成時會抵消整段 stride，**單改 stride 無法把最終坐姿往前移**。`Seated.cs` 的 Seated 用 IK 算腳踝，局部前向目前 .385/.416。先只讓 kind 4 的坐點沿 forward 試移約 5–8 公分，視側面效果再單獨調王座腳踝，避免改到全城座椅。檢查靴跟、膝蓋、坐墊、臀部、雙手和起身路徑。
- 驗收請保留正面及側面前後對照，測試坐下、停留、起身與再坐。請再用正式 Windows 版檢查白塊、存檔與效能，備份後更新 Build 和壓縮檔，說明使用者要啟動哪一份。

## 不要回退的進度

保留 Claude 版飛龍空中參數（平飛 40、加速 78、放開滑翔 14、S 煞停），馬匹維持原樣。飛龍關節、全地圖動態雲群、材質解析度與非等向過濾、王座廳與九幅肖像已完成。持續使用 Unity，不轉 UE5。不要把這兩個最新問題和先前已完成的功能混在一起。
