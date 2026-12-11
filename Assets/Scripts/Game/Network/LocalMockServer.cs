using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Faux serveur : exécute GameSimulation en local et sauvegarde la ville en PlayerPrefs.
/// Il se comporte comme le vrai (latence, horloge serveur, erreurs) pour que le client
/// n'ait rien à changer le jour où vous branchez HttpGameServer.
/// </summary>
public class LocalMockServer : IGameServer
{
    const string SaveKeyPrefix = "hordes_mock_town_";

    readonly MonoBehaviour host;
    string playerId;

    public LocalMockServer(MonoBehaviour coroutineHost)
    {
        host = coroutineHost;
    }

    static long Now()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    // ── IGameServer ─────────────────────────────────────────────────────────

    public void Login(string playerName, Action<ServerResult<SyncPayload>> callback)
    {
        if (string.IsNullOrWhiteSpace(playerName))
        {
            Reply(callback, ServerResult<SyncPayload>.Fail("Entrez un pseudo."));
            return;
        }

        playerId = playerName.Trim().ToLowerInvariant();
        var state = Load();
        if (state == null)
        {
            long dayMs = (long)(GameConfig.MockDayDurationMinutes * 60f * 1000f);
            state = GameSimulation.CreateTown(playerId, playerName.Trim(), Now(), dayMs);
        }
        Reply(callback, Process(state, null));
    }

    public void Sync(Action<ServerResult<SyncPayload>> callback)
    {
        Run(callback, null);
    }

    public void Build(string buildingId, int x, int y, Action<ServerResult<SyncPayload>> callback)
    {
        Run(callback, s => GameSimulation.TryBuild(s, buildingId, x, y));
    }

    public void StartQuest(string questId, Action<ServerResult<SyncPayload>> callback)
    {
        Run(callback, s => GameSimulation.TryStartQuest(s, questId, Now()));
    }

    public void ResetTown(Action<ServerResult<SyncPayload>> callback)
    {
        if (!CheckLogged(callback)) return;
        var old = Load();
        long dayMs = old != null ? old.dayDurationMs : (long)(GameConfig.MockDayDurationMinutes * 60000f);
        string name = old != null ? old.playerName : playerId;
        var state = GameSimulation.CreateTown(playerId, name, Now(), dayMs);
        Reply(callback, Process(state, null));
    }

    public void DebugSkipToNight(Action<ServerResult<SyncPayload>> callback)
    {
        Run(callback, s =>
        {
            // On recule la première connexion pour que l'attaque tombe maintenant.
            long remaining = GameSimulation.NextAttackMs(s) - Now();
            if (remaining <= 0) return null;
            s.firstConnectionMs -= remaining;
            foreach (var q in s.quests) { q.endMs -= remaining; q.startMs -= remaining; }
            return null;
        });
    }

    // ── Interne ─────────────────────────────────────────────────────────────

    /// <summary>Charge → résout le temps écoulé → applique l'action → sauvegarde → répond.</summary>
    void Run(Action<ServerResult<SyncPayload>> callback, Func<TownState, string> action)
    {
        if (!CheckLogged(callback)) return;
        var state = Load();
        if (state == null)
        {
            Reply(callback, ServerResult<SyncPayload>.Fail("Ville introuvable, reconnectez-vous."));
            return;
        }
        Reply(callback, Process(state, action));
    }

    ServerResult<SyncPayload> Process(TownState state, Func<TownState, string> action)
    {
        var payload = new SyncPayload();
        GameSimulation.ProcessPending(state, Now(), payload);

        string error = action != null ? action(state) : null;

        // Une action peut avoir déplacé l'horloge (debug) : on résout à nouveau.
        GameSimulation.ProcessPending(state, Now(), payload);

        Save(state);
        payload.state = state;
        payload.serverNowMs = Now();
        return error == null ? ServerResult<SyncPayload>.Ok(payload) : ServerResult<SyncPayload>.Fail(error, payload);
    }

    bool CheckLogged(Action<ServerResult<SyncPayload>> callback)
    {
        if (playerId != null) return true;
        Reply(callback, ServerResult<SyncPayload>.Fail("Non connecté."));
        return false;
    }

    TownState Load()
    {
        string json = PlayerPrefs.GetString(SaveKeyPrefix + playerId, "");
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonUtility.FromJson<TownState>(json); }
        catch (Exception e) { Debug.LogWarning("[MockServer] Sauvegarde illisible : " + e.Message); return null; }
    }

    void Save(TownState state)
    {
        PlayerPrefs.SetString(SaveKeyPrefix + playerId, JsonUtility.ToJson(state));
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Renvoie une copie (comme un vrai réseau) après une petite latence.
    /// La copie empêche le client de modifier « l'état serveur » par erreur.
    /// </summary>
    void Reply(Action<ServerResult<SyncPayload>> callback, ServerResult<SyncPayload> result)
    {
        if (result.data != null)
            result.data = JsonUtility.FromJson<SyncPayload>(JsonUtility.ToJson(result.data));
        host.StartCoroutine(Delayed(callback, result));
    }

    IEnumerator Delayed(Action<ServerResult<SyncPayload>> callback, ServerResult<SyncPayload> result)
    {
        yield return new WaitForSecondsRealtime(GameConfig.MockLatencySeconds);
        callback?.Invoke(result);
    }
}
