using System.IO;
using UnityEngine;
namespace Medieval
{
    // 開發截圖：Build 旁 DevCommands/shot.txt 存在才啟動（內容：小時 名稱），量 FPS 後截圖並結束。
    public class DevShot : MonoBehaviour
    {
        string dir, name; float hour, t; int frames; bool started, camp;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var dir = Path.Combine(Application.dataPath, "..", "DevCommands");
            if (!File.Exists(Path.Combine(dir, "shot.txt"))) return;
            var go = new GameObject("DevShot"); DontDestroyOnLoad(go);
            var d = go.AddComponent<DevShot>(); d.dir = dir;
            var parts = File.ReadAllText(Path.Combine(dir, "shot.txt")).Trim().Split(' ');
            d.hour = float.Parse(parts[0]); d.name = parts.Length > 1 ? parts[1] : "shot"; d.camp = parts.Length > 2 && parts[2] == "camp";
        }
        void Update()
        {
            if (!started)
            {
                if (!G.Ready || !G.hud) return;
                G.hud.Begin(true); G.sky.hour = hour; started = true; t = 0; frames = 0;
                if (camp && WorldMap.Camps.Count > 0 && G.player)
                {
                    var c = WorldMap.Camps[0];
                    var pp = new Vector3(c.x + 5.2f, 0, c.z + 1.2f);
                    pp.y = WorldMap.Height(pp.x, pp.z);
                    float hd = Mathf.Atan2(c.x - pp.x, c.z - pp.z) * Mathf.Rad2Deg;
                    G.player.heading = hd; if (G.cam) G.cam.yaw = hd;
                    G.player.Teleport(pp);
                }
                return;
            }
            G.sky.hour = hour;
            if (camp && WorldMap.Camps.Count > 0 && G.player)
            {
                var c = WorldMap.Camps[0];
                var pp = new Vector3(c.x + 5.2f, 0, c.z + 1.2f);
                pp.y = WorldMap.Height(pp.x, pp.z);
                float hd = Mathf.Atan2(c.x - pp.x, c.z - pp.z) * Mathf.Rad2Deg;
                G.player.heading = hd; if (G.cam) G.cam.yaw = hd;
                if ((G.player.transform.position - pp).sqrMagnitude > 1f) G.player.Teleport(pp);
                if (G.player.combat != null) G.player.combat.hp = Combat.MaxHp;
            }
            if (camp && t > 1.2f) Time.timeScale = 0f;
            t += Time.unscaledDeltaTime; frames++;
            if (t >= (camp ? 2.5f : 6f))
            {
                File.WriteAllText(Path.Combine(dir, name + "-fps.txt"),
                    "fps=" + (frames / t).ToString("F1") + " frames=" + frames + " sec=" + t.ToString("F2"));
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
                Invoke(nameof(Quit), 1.5f);
                enabled = false;
            }
        }
        void Quit() { Application.Quit(); }
    }
}
