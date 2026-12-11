using System;

/// <summary>
/// Contrat client ↔ serveur. Toutes les réponses renvoient l'état complet de la ville
/// (SyncPayload) : le client ne calcule jamais rien lui-même, il affiche.
/// Deux implémentations : LocalMockServer (hors ligne, pour développer) et HttpGameServer.
/// </summary>
public interface IGameServer
{
    /// <summary>Connexion. Crée la ville au premier login : c'est là que démarre le timer.</summary>
    void Login(string playerName, Action<ServerResult<SyncPayload>> callback);

    /// <summary>Récupère l'état à jour (résout les attaques et expéditions terminées).</summary>
    void Sync(Action<ServerResult<SyncPayload>> callback);

    void Build(string buildingId, int x, int y, Action<ServerResult<SyncPayload>> callback);

    void StartQuest(string questId, Action<ServerResult<SyncPayload>> callback);

    /// <summary>Recommence une ville après sa chute.</summary>
    void ResetTown(Action<ServerResult<SyncPayload>> callback);

    /// <summary>Debug : avance l'horloge jusqu'à la tombée de la nuit.</summary>
    void DebugSkipToNight(Action<ServerResult<SyncPayload>> callback);
}

public static class GameConfig
{
    /// <summary>true = faux serveur local (PlayerPrefs). false = HttpGameServer sur ServerUrl.</summary>
    public static bool UseMockServer = true;

    public static string ServerUrl = "https://localhost:5001/api";

    /// <summary>
    /// Durée d'un jour sur le faux serveur. Hordes : 24 h (1440). Réduit pour tester.
    /// En ligne, c'est le serveur qui décide (TownState.dayDurationMs).
    /// </summary>
    public static float MockDayDurationMinutes = 15f;

    /// <summary>Latence simulée du faux serveur, pour se comporter comme un vrai réseau.</summary>
    public static float MockLatencySeconds = 0.2f;

    /// <summary>Intervalle de synchronisation automatique.</summary>
    public static float PollIntervalSeconds = 20f;

    /// <summary>Affiche le bouton « Passer à la nuit ».</summary>
    public static bool ShowDebugTools { get { return UnityEngine.Debug.isDebugBuild; } }
}
