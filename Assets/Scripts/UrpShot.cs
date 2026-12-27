using System.Collections;
using System.IO;
using UnityEngine;

namespace Medieval
{
    /// 截圖驗證用（僅 URP 副本）：exe 旁有 urp-shot.flag 時自動進遊戲、
    /// 移到火源旁截圖、記錄幀率、還原存檔後退出。平常遊玩完全不觸發。
    public class UrpShot : MonoBehaviour
    {
        static string Dir { get { return Path.GetDirectoryName(Application.dataPath); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!File.Exists(Path.Combine(Dir, "urp-shot.flag"))) return;
            new GameObject("UrpShot").AddComponent<UrpShot>();
        }

        IEnumerator Start()
        {
            string savedPrefs = PlayerPrefs.GetString("medieval_save", "");
            float t0 = Time.realtimeSinceStartup;
            while ((!G.Ready || !G.hud || G.hud.state != Hud.State.Title) && Time.realtimeSinceStartup - t0 < 180)
                yield return null;
            yield return new WaitForSecondsRealtime(3);
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "urp-shot-title.png"));
            yield return new WaitForSecondsRealtime(1);

            // 進遊戲（不動存檔：只切狀態，結束前還原 PlayerPrefs）
            G.hud.SetState(Hud.State.Play);
            // 找一個夠大的火源（火盆/營火），站到旁邊看火焰
            Vector4 best = default; bool found = false;
            foreach (var f in Flames.All)
                if (f.w > 0.55f && f.w < 2.2f && (!found || f.w > best.w)) { best = f; found = true; }
            string info = "fires=" + Flames.All.Count + " found=" + found;
            if (found && G.player)
            {
                var fp = new Vector3(best.x, best.y, best.z);
                float gy = WorldMap.Height(fp.x + 4.5f, fp.z + 4.5f);
                G.player.Teleport(new Vector3(fp.x + 4.5f, Mathf.Max(gy, fp.y - 1) + 0.2f, fp.z + 4.5f));
                G.cam.yaw = Mathf.Atan2(-4.5f, -4.5f) * Mathf.Rad2Deg;
                G.cam.pitch = 10;
                G.cam.Snap();
                info += " firePos=" + fp + " size=" + best.w;
            }
            if (G.sky) G.sky.hour = 18.6f; // 黃昏，火焰最清楚
            yield return new WaitForSecondsRealtime(4);
            // 量幀率 3 秒
            int frames = 0; float ft = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - ft < 3) { frames++; yield return null; }
            float fps = frames / (Time.realtimeSinceStartup - ft);
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "urp-shot-fire.png"));
            yield return new WaitForSecondsRealtime(1.5f);
            File.WriteAllText(Path.Combine(Dir, "urp-shot-result.txt"),
                info + " fps=" + fps.ToString("F1") + " time=" + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            // 還原存檔與狀態，避免覆寫使用者進度
            if (G.hud) G.hud.state = Hud.State.Title;
            if (savedPrefs.Length > 0) { PlayerPrefs.SetString("medieval_save", savedPrefs); PlayerPrefs.Save(); }
            var flag = Path.Combine(Dir, "urp-shot.flag");
            var done = Path.Combine(Dir, "urp-shot.done");
            if (File.Exists(done)) File.Delete(done);
            if (File.Exists(flag)) File.Move(flag, done);
            Application.Quit();
        }
    }
}
