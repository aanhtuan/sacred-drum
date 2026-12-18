using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace SacredDrum.Gameplay
{
    // The outbox outlives scene loads, including when the game is paused at the title.
    internal sealed class CloudScores : MonoBehaviour
    {
        [Serializable] private class Config { public string url = "", publishableKey = ""; }
        [Serializable] private class Pending { public List<CloudResult> entries = new(); }
        [Serializable] private class Submission { public CloudResult entry; }
        private static CloudScores instance;
        private Config config;
        private Pending pending;
        private string outbox;
        private bool busy;
        private float nextAttempt;
        private string accessToken;
        private float expires;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (instance) return;
            var asset = Resources.Load<TextAsset>("SacredDrumCloud");
            if (!asset) return;
            var settings = JsonUtility.FromJson<Config>(asset.text);
            if (settings.url != "https://ikncbkcxsgidyisoyygp.supabase.co" ||
                !settings.publishableKey.StartsWith("sb_publishable_")) return;
            instance = new GameObject("Cloud Scores").AddComponent<CloudScores>();
            DontDestroyOnLoad(instance.gameObject);
            instance.config = settings;
            instance.outbox = Path.Combine(Application.persistentDataPath, "hon-trong-pending.json");
            try
            {
                instance.pending = File.Exists(instance.outbox)
                    ? JsonUtility.FromJson<Pending>(File.ReadAllText(instance.outbox)) : new Pending();
                if (instance.pending?.entries == null) throw new InvalidDataException();
            }
            catch (Exception)
            {
                Debug.LogWarning("Không đọc được hàng chờ điểm. Đã giữ lại tệp gốc.");
                instance.enabled = false;
            }
        }

        internal static void Enqueue(CloudResult result)
        {
            if (!instance || !instance.enabled || result.seconds <= 0) return;
            var queue = instance.pending.entries;
            if (queue.Exists(r => r.id == result.id && r.map == result.map)) return;
            queue.Add(result);
            instance.SaveQueue();
            instance.nextAttempt = 0;
        }

        private void SaveQueue()
        {
            try
            {
                string temp = outbox + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(pending));
                if (File.Exists(outbox)) File.Replace(temp, outbox, null);
                else File.Move(temp, outbox);
            }
            catch (Exception) { Debug.LogWarning("Không thể lưu hàng chờ đồng bộ điểm."); }
        }

        private void Update()
        {
            if (!busy && pending.entries.Count > 0 && Time.realtimeSinceStartup >= nextAttempt)
                StartCoroutine(Sync());
        }

        internal static void Read(int stage, Action<CampaignBoard> done)
        {
            if (!instance || !instance.enabled) { done(null); return; }
            instance.StartCoroutine(instance.LoadBoard(stage, done));
        }

        private IEnumerator LoadBoard(int stage, Action<CampaignBoard> done)
        {
            while (busy) yield return null;
            yield return Sync();
            if (!HasSession) { done(null); yield break; }
            using var req = Post("rest/v1/rpc/sd_board", "{\"stage\":" + stage + "}", true);
            yield return req.SendWebRequest();
            if (req.responseCode == 401) expires = 0;
            CampaignBoard board = null;
            if (req.result == UnityWebRequest.Result.Success)
                board = JsonUtility.FromJson<CampaignBoard>("{\"rows\":" + req.downloadHandler.text + "}");
            done(board);
        }

        private IEnumerator Sync()
        {
            busy = true;
            try
            {
                if (!HasSession) yield return SignIn();
                if (!HasSession) yield break;
                while (pending.entries.Count > 0)
                {
                    var item = pending.entries[0];
                    var json = JsonUtility.ToJson(new Submission { entry = item });
                    using var req = Post("rest/v1/rpc/sd_submit", json, true);
                    yield return req.SendWebRequest();
                    if (req.responseCode == 401) expires = 0;
                    if (req.result != UnityWebRequest.Result.Success) yield break;
                    pending.entries.RemoveAt(0);
                    SaveQueue();
                }
            }
            finally
            {
                nextAttempt = Time.realtimeSinceStartup + 45;
                busy = false;
            }
        }

        private bool HasSession => !string.IsNullOrEmpty(accessToken) && Time.realtimeSinceStartup < expires;

        [Serializable] private class Refresh { public string refresh_token; }
        [Serializable] private class Session
        {
            public string access_token = "", refresh_token = "";
            public int expires_in = 0;
        }

        private IEnumerator SignIn()
        {
            var read = System.Threading.Tasks.Task.Run(CloudSessionStore.Read);
            while (!read.IsCompleted) yield return null;
            if (read.IsFaulted || read.Result == null) yield break;
            string token = read.Result;
            bool first = token.Length == 0;
            string path = first ? "auth/v1/signup" : "auth/v1/token?grant_type=refresh_token";
            string body = first ? "{}" : JsonUtility.ToJson(new Refresh { refresh_token = token });
            using var req = Post(path, body, false);
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) yield break;
            var session = JsonUtility.FromJson<Session>(req.downloadHandler.text);
            if (string.IsNullOrEmpty(session?.refresh_token)) yield break;
            var write = System.Threading.Tasks.Task.Run(() => CloudSessionStore.Write(session.refresh_token));
            while (!write.IsCompleted) yield return null;
            if (write.IsFaulted || !write.Result) yield break;
            accessToken = session.access_token;
            expires = Time.realtimeSinceStartup + session.expires_in - 60;
        }

        private UnityWebRequest Post(string path, string body, bool authorized)
        {
            var req = new UnityWebRequest(config.url + "/" + path, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(), timeout = 10, redirectLimit = 0
            };
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("apikey", config.publishableKey);
            if (authorized) req.SetRequestHeader("Authorization", "Bearer " + accessToken);
            return req;
        }
    }
}
