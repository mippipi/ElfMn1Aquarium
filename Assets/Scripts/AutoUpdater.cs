using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace ElfMn1Aquarium
{
    /// <summary>
    /// Checks GitHub Releases for a newer version on startup and, if the user
    /// agrees, downloads the release zip and applies it via a generated
    /// update.bat (waits for this process to exit, expands the zip over the
    /// install folder with PowerShell Expand-Archive, then relaunches).
    ///
    /// All failures (offline, API errors, parse errors) are silently ignored.
    /// Disable with PlayerPrefs key "AutoUpdateEnabled" = 0.
    /// </summary>
    public class AutoUpdater : MonoBehaviour
    {
        private const string LatestReleaseUrl =
            "https://api.github.com/repos/mippipi/ElfMn1Aquarium/releases/latest";
        private const string AssetNamePrefix = "ElfMn1Aquarium-win64-";
        private const string PrefsKey = "AutoUpdateEnabled";

        private enum State { Idle, Prompt, Downloading, Failed }

        private State _state = State.Idle;
        private string _latestTag;
        private string _downloadUrl;
        private string _expectedDigest; // "sha256:<hex>" from the GitHub API, may be null
        private float _downloadProgress;

        [Serializable]
        private class ReleaseAsset
        {
            public string name;
            public string browser_download_url;
            public string digest;
        }

        [Serializable]
        private class ReleaseInfo
        {
            public string tag_name;
            public ReleaseAsset[] assets;
        }

        private void Start()
        {
            if (PlayerPrefs.GetInt(PrefsKey, 1) == 0)
                return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            StartCoroutine(CheckForUpdate());
#endif
        }

        private IEnumerator CheckForUpdate()
        {
            using (var req = UnityWebRequest.Get(LatestReleaseUrl))
            {
                req.SetRequestHeader("User-Agent", "ElfMn1Aquarium/" + Application.version);
                req.SetRequestHeader("Accept", "application/vnd.github+json");
                req.timeout = 15;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                    yield break; // offline or API error: stay silent

                ReleaseInfo info;
                try
                {
                    info = JsonUtility.FromJson<ReleaseInfo>(req.downloadHandler.text);
                }
                catch (Exception)
                {
                    yield break;
                }

                if (info == null || string.IsNullOrEmpty(info.tag_name) || info.assets == null)
                    yield break;

                if (!IsNewerVersion(info.tag_name, Application.version))
                    yield break;

                foreach (var asset in info.assets)
                {
                    if (asset != null && asset.name != null &&
                        asset.name.StartsWith(AssetNamePrefix, StringComparison.OrdinalIgnoreCase) &&
                        asset.name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrEmpty(asset.browser_download_url))
                    {
                        _latestTag = info.tag_name;
                        _downloadUrl = asset.browser_download_url;
                        _expectedDigest = asset.digest;
                        _state = State.Prompt;
                        yield break;
                    }
                }
            }
        }

        /// <summary>Compares "v1.2.3" style tags against the current version.</summary>
        internal static bool IsNewerVersion(string tag, string current)
        {
            if (!TryParseVersion(tag, out Version latest) ||
                !TryParseVersion(current, out Version running))
                return false;
            return latest > running;
        }

        private static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(text))
                return false;
            text = text.Trim().TrimStart('v', 'V');
            int dash = text.IndexOf('-');
            if (dash >= 0)
                text = text.Substring(0, dash);
            // Normalize to major.minor.patch so 1.0 and 1.0.0 compare equal
            // (System.Version treats missing components as -1).
            string[] parts = text.Split('.');
            if (parts.Length > 3)
                parts = new[] { parts[0], parts[1], parts[2] };
            while (parts.Length < 3)
                parts = new System.Collections.Generic.List<string>(parts) { "0" }.ToArray();
            return Version.TryParse(string.Join(".", parts), out version);
        }

        private IEnumerator DownloadAndApply()
        {
            _state = State.Downloading;
            _downloadProgress = 0f;

            string installDir = Path.GetDirectoryName(Application.dataPath);
            string zipPath = Path.Combine(Path.GetTempPath(),
                "ElfMn1Aquarium-update-" + _latestTag + ".zip");

            using (var req = UnityWebRequest.Get(_downloadUrl))
            {
                req.SetRequestHeader("User-Agent", "ElfMn1Aquarium/" + Application.version);
                req.downloadHandler = new DownloadHandlerFile(zipPath);
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    _downloadProgress = req.downloadProgress;
                    yield return null;
                }
                if (req.result != UnityWebRequest.Result.Success)
                {
                    TryDelete(zipPath);
                    _state = State.Failed;
                    yield break;
                }
            }

            if (!VerifyDigest(zipPath, _expectedDigest))
            {
                TryDelete(zipPath);
                _state = State.Failed;
                yield break;
            }

            string exePath = Path.Combine(installDir, "ElfMn1Aquarium.exe");
            string batPath = Path.Combine(Path.GetTempPath(), "ElfMn1Aquarium-update.bat");
            int pid = Process.GetCurrentProcess().Id;
            string bat =
                "@echo off\r\n" +
                "setlocal\r\n" +
                ":waitloop\r\n" +
                "tasklist /FI \"PID eq " + pid + "\" /NH 2>nul | findstr /V /C:\"INFO:\" >nul\r\n" +
                "if not errorlevel 1 (\r\n" +
                "  timeout /t 1 /nobreak >nul\r\n" +
                "  goto waitloop\r\n" +
                ")\r\n" +
                "powershell -NoProfile -ExecutionPolicy Bypass -Command " +
                "\"Expand-Archive -LiteralPath '" + EscapePs(zipPath) +
                "' -DestinationPath '" + EscapePs(installDir) + "' -Force\"\r\n" +
                "del \"" + zipPath + "\"\r\n" +
                "start \"\" \"" + exePath + "\"\r\n" +
                "del \"%~f0\"\r\n";
            File.WriteAllText(batPath, bat);

            Process.Start(new ProcessStartInfo
            {
                FileName = batPath,
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                CreateNoWindow = true,
            });
            Application.Quit();
        }

        private static string EscapePs(string path)
        {
            return path.Replace("'", "''");
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception) { /* best effort */ }
        }

        private static bool VerifyDigest(string path, string digest)
        {
            // GitHub provides "sha256:<hex>" for release assets. If absent,
            // fall back to HTTPS-only trust.
            if (string.IsNullOrEmpty(digest) ||
                !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                return true;
            try
            {
                using (var sha = System.Security.Cryptography.SHA256.Create())
                using (var fs = File.OpenRead(path))
                {
                    byte[] hash = sha.ComputeHash(fs);
                    string hex = BitConverter.ToString(hash).Replace("-", "");
                    return string.Equals(hex, digest.Substring(7),
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void OnGUI()
        {
            if (_state == State.Idle)
                return;

            const float w = 420f, h = 110f;
            var rect = new Rect((Screen.width - w) / 2f, Screen.height - h - 24f, w, h);
            GUI.Box(rect, "ElfMn1Aquarium アップデート / Update");

            var inner = new Rect(rect.x + 12f, rect.y + 28f, w - 24f, h - 36f);
            GUILayout.BeginArea(inner);
            switch (_state)
            {
                case State.Prompt:
                    GUILayout.Label("新しいバージョン " + _latestTag + " があります (現在 v" +
                                    Application.version + ")。\n" +
                                    "A new version " + _latestTag + " is available.");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("アップデート / Update"))
                        StartCoroutine(DownloadAndApply());
                    if (GUILayout.Button("後で / Later"))
                        _state = State.Idle;
                    GUILayout.EndHorizontal();
                    break;
                case State.Downloading:
                    GUILayout.Label("ダウンロード中… / Downloading… " +
                                    Mathf.RoundToInt(_downloadProgress * 100f) + "%");
                    break;
                case State.Failed:
                    GUILayout.Label("アップデートに失敗しました。/ Update failed.");
                    if (GUILayout.Button("閉じる / Close"))
                        _state = State.Idle;
                    break;
            }
            GUILayout.EndArea();
        }
    }
}
