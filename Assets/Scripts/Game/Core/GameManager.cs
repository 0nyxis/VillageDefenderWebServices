using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chef d'orchestre : parle au serveur, garde la dernière copie de l'état et prévient
/// l'UI et la vue du village quand quelque chose change.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    // ── Événements ──────────────────────────────────────────────────────────
    public event Action OnStateChanged;
    public event Action<List<AttackReport>, List<QuestReport>> OnReports;
    public event Action<string> OnError;
    public event Action OnConnected;

    // ── État ────────────────────────────────────────────────────────────────
    public TownState State { get; private set; }
    public bool Connected { get; private set; }
    public bool Busy { get; private set; }

    private IGameServer server;
    private UiManager ui;
    private VillageView village;
    private long serverOffsetMs;     // heure serveur - heure locale
    private float lastSyncTime = -999f;

    private void Awake()
    {
        // Vérifie si une instance existe déjà
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Définit cette instance comme Singleton
        Instance = this;

        // Conserve le GameManager entre les scènes
        DontDestroyOnLoad(gameObject);

        // Appelle la méthode d'initialisation du jeu
        Initialize();
    }

    private void Initialize()
    {
        server = GameConfig.UseMockServer
            ? (IGameServer)new LocalMockServer(this)
            : new HttpGameServer(this, GameConfig.ServerUrl);

        ui = gameObject.AddComponent<UiManager>();
        ui.Build(this);
    }

    private void Update()
    {
        if (!Connected || Busy || State == null) return;

        float sinceSync = Time.unscaledTime - lastSyncTime;

        // Quelque chose doit être résolu (nuit tombée, expédition rentrée) : on demande au serveur.
        if (sinceSync > 2f && SomethingDue()) { Refresh(); return; }

        if (sinceSync > GameConfig.PollIntervalSeconds) Refresh();
    }

    private bool SomethingDue()
    {
        long now = ServerNowMs;
        if (!State.dead && now >= NextAttackMs) return true;
        foreach (var q in State.quests) if (now >= q.endMs) return true;
        return false;
    }

    // ── Temps ───────────────────────────────────────────────────────────────

    public long ServerNowMs
    {
        get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + serverOffsetMs; }
    }

    public long NextAttackMs
    {
        get { return State == null ? 0 : GameSimulation.NextAttackMs(State); }
    }

    public long MsUntilAttack
    {
        get { return Math.Max(0, NextAttackMs - ServerNowMs); }
    }

    /// <summary>0 = aube, 1 = la horde arrive.</summary>
    public float DayProgress
    {
        get
        {
            if (State == null || State.dayDurationMs <= 0) return 0f;
            return Mathf.Clamp01(1f - MsUntilAttack / (float)State.dayDurationMs);
        }
    }

    // ── Requêtes ────────────────────────────────────────────────────────────

    public void Connect(string playerName)
    {
        Send(cb => server.Login(playerName, cb), firstLogin: true);
    }

    public void Refresh()
    {
        Send(cb => server.Sync(cb));
    }

    public void Build(string buildingId, int x, int y)
    {
        Send(cb => server.Build(buildingId, x, y, cb));
    }

    public void StartQuest(string questId)
    {
        Send(cb => server.StartQuest(questId, cb));
    }

    public void ResetTown()
    {
        Send(cb => server.ResetTown(cb));
    }

    public void DebugSkipToNight()
    {
        Send(cb => server.DebugSkipToNight(cb));
    }

    /// <summary>
    /// Les requêtes partent une par une, dans l'ordre : un clic pendant une synchro
    /// n'est pas perdu, il attend son tour.
    /// </summary>
    private void Send(Action<Action<ServerResult<SyncPayload>>> request, bool firstLogin = false)
    {
        if (Busy)
        {
            if (pending.Count < 8) pending.Enqueue(() => Send(request, firstLogin));
            return;
        }
        Busy = true;
        lastSyncTime = Time.unscaledTime;
        request(result => HandleResult(result, firstLogin));
    }

    private readonly Queue<Action> pending = new Queue<Action>();

    private void HandleResult(ServerResult<SyncPayload> result, bool firstLogin)
    {
        Busy = false;
        lastSyncTime = Time.unscaledTime;
        try { ApplyResult(result, firstLogin); }
        finally { if (pending.Count > 0) pending.Dequeue()(); }
    }

    private void ApplyResult(ServerResult<SyncPayload> result, bool firstLogin)
    {

        // Même en cas d'erreur, le serveur peut renvoyer l'état à jour.
        if (result.data != null && result.data.state != null)
        {
            serverOffsetMs = result.data.serverNowMs - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            State = result.data.state;

            if (firstLogin && !Connected)
            {
                Connected = true;
                CreateVillage();
                OnConnected?.Invoke();
            }

            OnStateChanged?.Invoke();

            if (result.data.attacks.Count > 0 || result.data.questReports.Count > 0)
                OnReports?.Invoke(result.data.attacks, result.data.questReports);
        }

        if (!result.ok) OnError?.Invoke(result.error);
    }

    private void CreateVillage()
    {
        if (village != null) return;
        village = new GameObject("Village").AddComponent<VillageView>();
        village.transform.SetParent(transform, false);
        village.Init(this, ui);
        ui.SetVillage(village);
    }

    public void Settings()
    {

    }
}
