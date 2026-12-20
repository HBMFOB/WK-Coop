using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using Process = System.Diagnostics.Process;

[BepInPlugin("wkcoop.optional.updater", "WKCoop Updater", "1.0.0")]
[BepInDependency(Package.Id)]
public class Updater : BaseUnityPlugin
{
    enum Phase { Hidden, Offer, Download, Ready, Error }
    volatile Phase phase;
    volatile int percent;
    Package package;
    Version installed;
    string path, helper, digest;
    bool ru;

    void Start()
    {
        if (!Config.Bind("General", "Enabled", true, "Check GitHub at startup").Value) return;
        var mod = Chainloader.PluginInfos[Package.Id];
        installed = mod.Metadata.Version;
        path = mod.Location;
        helper = Path.Combine(Path.GetDirectoryName(Info.Location), "WKCoopRestart.exe");
        ru = Application.systemLanguage == SystemLanguage.Russian;
        ThreadPool.QueueUserWorkItem(_ => {
            try
            {
                using (var client = new WebClient())
                {
                    client.Headers["User-Agent"] = "WKCoop-Updater/1";
                    package = Package.Latest(client.DownloadString(
                        "https://api.github.com/repos/HBMFOB/WK-Coop/contents/?ref=main"), installed);
                    if (package != null) phase = Phase.Offer;
                }
            }
            catch (Exception e) { Logger.LogWarning(e.Message); }
        });
    }

    void Download(object unused)
    {
        try
        {
            if (!File.Exists(helper)) throw new FileNotFoundException(helper);
            var request = WebRequest.Create("https://raw.githubusercontent.com/HBMFOB/WK-Coop/main/" + package.Name);
            request.Timeout = 30000;
            var bytes = new byte[package.Size];
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream())
            {
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int n = stream.Read(bytes, offset, Math.Min(65536, bytes.Length - offset));
                    if (n == 0) throw new EndOfStreamException();
                    offset += n;
                    percent = (int)(100L * offset / bytes.Length);
                }
                if (stream.ReadByte() != -1) throw new InvalidDataException();
            }
            var dll = package.Extract(bytes);
            using (var hash = SHA256.Create()) digest = BitConverter.ToString(hash.ComputeHash(dll));
            File.WriteAllBytes(path + ".pending", dll);
            phase = Phase.Ready;
        }
        catch (Exception e) { Logger.LogError(e); phase = Phase.Error; }
    }

    void Update()
    {
        if (phase != Phase.Ready) return;
        phase = Phase.Hidden;
        try
        {
            var info = new System.Diagnostics.ProcessStartInfo(helper,
                Process.GetCurrentProcess().Id + " \"" + path + "\" " + digest);
            info.UseShellExecute = false;
            if (Process.Start(info) == null) throw new IOException("Cannot start helper");
            Application.Quit();
        }
        catch (Exception e) { Logger.LogError(e); phase = Phase.Error; }
    }

    void OnGUI()
    {
        var state = phase;
        if (state == Phase.Hidden || state == Phase.Ready) return;
        float x = Mathf.Max(0, Screen.width - 402);
        GUI.Box(new Rect(x, 16, 386, 112), "WKCoop   " + installed + "  →  " + package.Version);
        if (state == Phase.Download)
        {
            GUI.Label(new Rect(x+16, 58, 350, 34), (ru ? "Загрузка и проверка " : "Downloading and verifying ") + percent + "%");
            return;
        }
        bool error = state == Phase.Error;
        GUI.Label(new Rect(x+14, 43, 360, 28), error
            ? (ru ? "Ошибка обновления. См. журнал BepInEx." : "Update failed. See BepInEx log.")
            : (ru ? "Игра закроется. Завершите забег перед обновлением." : "Game will close. Finish your run before updating."));
        if (!error && GUI.Button(new Rect(x+14, 78, 250, 34),
            ru ? "Обновить и перезапустить" : "Update and restart"))
        {
            percent = 0;
            phase = Phase.Download;
            ThreadPool.QueueUserWorkItem(Download);
        }
        if (GUI.Button(new Rect(x+274, 78, 98, 34), ru ? "Позже" : "Later")) phase = Phase.Hidden;
    }
}
