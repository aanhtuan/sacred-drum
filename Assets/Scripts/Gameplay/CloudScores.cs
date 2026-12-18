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
        [Serializable] private class Pending
        {
            public List<CloudResult> entries = new(), rejected = new();
            public string lastUploaded;
        }
        [Serializable] private class Submission { public CloudResult entry; }
        private static CloudScores instance;
        private Config config;
        private Pending pending;
        private string outbox;
        private bool busy;
        private float nextAttempt;
        private string accessToken;
        private float expires;
        private bool needsLogin, writeFailed, submitted, storeUnavailable;

        internal static bool CanReconnect => instance && instance.needsLogin && !instance.busy;
        internal static string Status => !instance ? "Cloud chưa bật" :
            !instance.enabled ? "Cloud: không đọc được hàng chờ" : instance.Describe();

        private bool retryReceipt;
        internal static bool CanRetry => instance && instance.enabled && !instance.busy && !instance.needsLogin &&
            (instance.writeFailed || instance.retryReceipt || instance.pending.entries.Count > 0);

        internal static void RetryNow()
        {
            if (CanRetry) instance.nextAttempt = 0;
        }

        internal static bool WaitingFor(string id) => instance && instance.enabled &&
            (HasPendingReceipt(id) || instance.pending.entries.Exists(r => r.id == id));

        internal static string JourneyStatus(string id)
        {
            const string local = "Đã lưu trên máy · ";
            if (!instance || !instance.enabled) return local + Status;
            var queue = instance.pending;
            if (queue.rejected.Exists(r => r != null && r.id == id && r.map == 0))
                return local + "Cloud từ chối kết quả";
            if (queue.lastUploaded == id) return "Đã lưu trên máy · Đã đồng bộ lên Cloud";
            if (instance.needsLogin) return local + "Phiên hết hạn";
            if (instance.storeUnavailable) return local + "Chưa mở được kho đăng nhập";
            if (instance.writeFailed || HasPendingReceipt(id)) return local + "Chờ ghi hàng gửi Cloud";
            return local + (instance.busy ? "Đang gửi Cloud…" : "Chờ gửi Cloud");
        }

        private static bool HasPendingReceipt(string id) => instance.retryReceipt && CampaignRun.HasReceipt(id);

        private string Describe()
        {
            int count = pending.entries.Count;
            string status = retryReceipt ? "Chờ lưu lại kết quả" : writeFailed ? "Không lưu được hàng chờ" :
                needsLogin ? "Phiên hết hạn" :
                storeUnavailable ? "Không truy cập được kho đăng nhập" :
                count > 0 ? (busy ? "Đang gửi" : "Sẽ thử lại") :
                submitted ? "Đã đồng bộ" : "Không có điểm chờ gửi";
            if (count > 0) status += $" · {count} chờ";
            if (pending.rejected.Count > 0) status += $" · {pending.rejected.Count} bị từ chối";
            return "Cloud: " + status;
        }

        internal static void Reconnect()
        {
            if (CanReconnect) instance.StartCoroutine(instance.Sync(true));
        }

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
                instance.pending.rejected ??= new();
                instance.pending.entries.RemoveAll(r => r == null);
            }
            catch (Exception)
            {
                Debug.LogWarning("Không đọc được hàng chờ điểm. Đã giữ lại tệp gốc.");
                instance.enabled = false;
            }
        }

        private void Start()
        {
            CampaignRun.RecoverResults();
        }

        internal static void ScheduleRecovery()
        {
            if (instance) instance.retryReceipt = true;
        }

        internal static bool QueueFinish(CampaignRun run)
        {
            if (!instance || !instance.enabled) return false;
            var queue = instance.pending;
            if (queue.lastUploaded == run.journeyId) return !instance.writeFailed;
            if (run.previousExit?.map == 2)
                instance.Add(new CloudResult(run, 3).StageDelta(run.previousExit));
            instance.Add(new CloudResult(run, 0));
            instance.SaveQueue();
            instance.nextAttempt = 0;
            return !instance.writeFailed;
        }

        private void Add(CloudResult result)
        {
            bool Matches(CloudResult r) => r != null && r.id == result.id && r.map == result.map;
            if (result.seconds > 0 && !pending.entries.Exists(Matches) && !pending.rejected.Exists(Matches))
                pending.entries.Add(result);
        }

        internal static void Enqueue(CloudResult result)
        {
            if (!instance || !instance.enabled || result.seconds <= 0) return;
            instance.Add(result);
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
                writeFailed = false;
            }
            catch (Exception) { writeFailed = true; Debug.LogWarning("Không thể lưu hàng chờ đồng bộ điểm."); }
        }

        private void Update()
        {
            if (busy || Time.realtimeSinceStartup < nextAttempt) return;
            if (retryReceipt)
            {
                retryReceipt = false;
                CampaignRun.RecoverResults();
                nextAttempt = Time.realtimeSinceStartup + 45;
            }
            if (writeFailed)
            {
                SaveQueue();
                nextAttempt = Time.realtimeSinceStartup + 45;
            }
            if (!needsLogin && pending.entries.Count > 0) StartCoroutine(Sync());
        }

        internal static void Read(int stage, Action<CampaignBoard> done)
        {
            if (!instance || !instance.enabled) { done(null); return; }
            instance.StartCoroutine(instance.LoadBoard(stage, done));
        }

        private IEnumerator LoadBoard(int stage, Action<CampaignBoard> done)
        {
            CampaignBoard board = null;
            yield return Sync(false, stage, result => board = result);
            done(board);
        }

        [Serializable] private class ApiError { public string code = "", error_code = ""; }

        private static string ErrorCode(UnityWebRequest req)
        {
            try
            {
                var error = JsonUtility.FromJson<ApiError>(req.downloadHandler.text);
                return string.IsNullOrEmpty(error?.error_code) ? error?.code : error.error_code;
            }
            catch (ArgumentException) { return null; }
        }

        private static bool InvalidEntry(UnityWebRequest req)
        {
            // Postgres data and constraint errors belong to this result, unlike
            // rate limits, permission failures or a missing RPC.
            if (req.responseCode is 413 or 422) return true;
            if (req.responseCode is not (400 or 409)) return false;
            string code = ErrorCode(req);
            return code is "23514" or "23502" || code?.StartsWith("22", StringComparison.Ordinal) == true;
        }

        private IEnumerator Sync(bool newAccount = false, int? stage = null, Action<CampaignBoard> receive = null)
        {
            while (busy) yield return null;
            busy = true;
            try
            {
                if (!HasSession) yield return SignIn(newAccount);
                if (!HasSession) yield break;
                while (pending.entries.Count > 0)
                {
                    var item = pending.entries[0];
                    var json = JsonUtility.ToJson(new Submission { entry = item });
                    bool accepted = false, invalid = false;
                    yield return Rpc("sd_submit", json, req =>
                    {
                        accepted = req.result == UnityWebRequest.Result.Success;
                        invalid = !accepted && InvalidEntry(req);
                    });
                    if (!accepted && !invalid) yield break;
                    if (invalid) pending.rejected.Add(item);
                    else
                    {
                        submitted = true;
                        if (item.map == 0) pending.lastUploaded = item.id;
                    }
                    pending.entries.RemoveAt(0);
                    SaveQueue();
                }
                if (stage.HasValue)
                    yield return Rpc("sd_board", "{\"stage\":" + stage.Value + "}", req =>
                    {
                        if (req.result != UnityWebRequest.Result.Success) return;
                        try { receive(JsonUtility.FromJson<CampaignBoard>("{\"rows\":" + req.downloadHandler.text + "}")); }
                        catch (ArgumentException) { Debug.LogWarning("Bảng điểm Cloud không hợp lệ."); }
                    });
            }
            finally
            {
                nextAttempt = Time.realtimeSinceStartup + 45;
                busy = false;
            }
        }

        private IEnumerator Rpc(string method, string json, Action<UnityWebRequest> receive)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using var req = Post("rest/v1/rpc/" + method, json, true);
                yield return req.SendWebRequest();
                if (req.responseCode != 401) { receive(req); yield break; }
                expires = 0;
                if (attempt == 1) yield break;
                yield return SignIn(false);
                if (!HasSession) yield break;
            }
        }

        private bool HasSession => !string.IsNullOrEmpty(accessToken) && Time.realtimeSinceStartup < expires;

        [Serializable] private class Refresh { public string refresh_token; }
        [Serializable] private class User { public string id = ""; }
        [Serializable] private class Session
        {
            public string access_token = "", refresh_token = "";
            public int expires_in = 0;
            public User user = null;
        }

        private IEnumerator SignIn(bool newAccount)
        {
            var read = System.Threading.Tasks.Task.Run(CloudSessionStore.Read);
            while (!read.IsCompleted) yield return null;
            storeUnavailable = read.IsFaulted || read.Result == null;
            if (storeUnavailable) yield break;
            string token = read.Result;
            bool first = newAccount || token.Length == 0;
            if (!newAccount && first && CampaignBoard.HasCloudProfile)
            {
                needsLogin = true;
                yield break;
            }
            string path = first ? "auth/v1/signup" : "auth/v1/token?grant_type=refresh_token";
            string body = first ? "{}" : JsonUtility.ToJson(new Refresh { refresh_token = token });
            using var req = Post(path, body, false);
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                if (!first && ErrorCode(req) is ("refresh_token_not_found" or "refresh_token_already_used"
                    or "session_not_found" or "session_expired" or "user_not_found" or "invalid_grant"))
                    needsLogin = true;
                yield break;
            }
            Session session;
            try { session = JsonUtility.FromJson<Session>(req.downloadHandler.text); }
            catch (ArgumentException) { yield break; }
            if (string.IsNullOrEmpty(session?.refresh_token) || string.IsNullOrEmpty(session.access_token) ||
                !Guid.TryParse(session.user?.id, out _)) yield break;
            var write = System.Threading.Tasks.Task.Run(() => CloudSessionStore.Write(session.refresh_token));
            while (!write.IsCompleted) yield return null;
            storeUnavailable = write.IsFaulted || !write.Result;
            if (storeUnavailable) yield break;
            CampaignBoard.BindProfile(session.user.id, newAccount);
            needsLogin = false;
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
