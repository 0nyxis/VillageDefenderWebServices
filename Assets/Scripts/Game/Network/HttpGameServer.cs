using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Client HTTP prêt à brancher sur votre backend. Chaque appel fait un POST JSON
/// sur {ServerUrl}/{endpoint} et attend un ServerResponse.
///
/// Endpoints attendus (tous renvoient ServerResponse avec payload = SyncPayload) :
///   POST /login        { playerName }               → + token
///   POST /sync         {}
///   POST /build        { buildingId, x, y }
///   POST /quest        { questId }
///   POST /reset        {}
///   POST /debug/night  {}   (à désactiver en production)
///
/// Côté serveur : appelez GameSimulation.ProcessPending puis l'action (TryBuild, …),
/// exactement comme LocalMockServer.Process.
/// </summary>
public class HttpGameServer : IGameServer
{
    [Serializable] class LoginRequest { public string playerName; }
    [Serializable] class BuildRequest { public string buildingId; public int x; public int y; }
    [Serializable] class QuestRequest { public string questId; }
    [Serializable] class EmptyRequest { }

    [Serializable]
    class ServerResponse
    {
        public bool ok;
        public string error;
        public string token;
        public SyncPayload payload;
    }

    readonly MonoBehaviour host;
    readonly string baseUrl;
    string token;

    public HttpGameServer(MonoBehaviour coroutineHost, string url)
    {
        host = coroutineHost;
        baseUrl = url.TrimEnd('/');
    }

    public void Login(string playerName, Action<ServerResult<SyncPayload>> callback)
    {
        Post("login", new LoginRequest { playerName = playerName }, callback);
    }

    public void Sync(Action<ServerResult<SyncPayload>> callback)
    {
        Post("sync", new EmptyRequest(), callback);
    }

    public void Build(string buildingId, int x, int y, Action<ServerResult<SyncPayload>> callback)
    {
        Post("build", new BuildRequest { buildingId = buildingId, x = x, y = y }, callback);
    }

    public void StartQuest(string questId, Action<ServerResult<SyncPayload>> callback)
    {
        Post("quest", new QuestRequest { questId = questId }, callback);
    }

    public void ResetTown(Action<ServerResult<SyncPayload>> callback)
    {
        Post("reset", new EmptyRequest(), callback);
    }

    public void DebugSkipToNight(Action<ServerResult<SyncPayload>> callback)
    {
        Post("debug/night", new EmptyRequest(), callback);
    }

    void Post(string endpoint, object body, Action<ServerResult<SyncPayload>> callback)
    {
        host.StartCoroutine(PostRoutine(endpoint, JsonUtility.ToJson(body), callback));
    }

    IEnumerator PostRoutine(string endpoint, string json, Action<ServerResult<SyncPayload>> callback)
    {
        using (var req = new UnityWebRequest(baseUrl + "/" + endpoint, UnityWebRequest.kHttpVerbPOST))
        {
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(token)) req.SetRequestHeader("Authorization", "Bearer " + token);
            req.timeout = 10;

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.ConnectionError)
            {
                callback?.Invoke(ServerResult<SyncPayload>.Fail("Serveur injoignable."));
                yield break;
            }

            ServerResponse res = null;
            try { res = JsonUtility.FromJson<ServerResponse>(req.downloadHandler.text); }
            catch (Exception) { /* réponse non JSON */ }

            if (res == null)
            {
                callback?.Invoke(ServerResult<SyncPayload>.Fail("Réponse invalide (HTTP " + req.responseCode + ")."));
                yield break;
            }

            if (!string.IsNullOrEmpty(res.token)) token = res.token;

            callback?.Invoke(res.ok
                ? ServerResult<SyncPayload>.Ok(res.payload)
                : ServerResult<SyncPayload>.Fail(string.IsNullOrEmpty(res.error) ? "Erreur serveur." : res.error, res.payload));
        }
    }
}
