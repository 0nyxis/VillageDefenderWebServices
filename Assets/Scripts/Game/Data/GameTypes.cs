using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// Types de données partagés entre le client et le serveur.
// Tout est [Serializable] pour passer par JsonUtility (sauvegarde locale du faux
// serveur aujourd'hui, échanges réseau demain).
// ─────────────────────────────────────────────────────────────────────────────

public enum ResourceType { Wood = 0, Scrap = 1, Stone = 2, Water = 3 }

public static class ResourceInfo
{
    public const int Count = 4;
    public static readonly string[] Names = { "Bois", "Ferraille", "Pierre", "Eau" };
    public static readonly string[] ShortNames = { "Bois", "Fer", "Pierre", "Eau" };

    public static int[] Make(int wood = 0, int scrap = 0, int stone = 0, int water = 0)
    {
        return new[] { wood, scrap, stone, water };
    }

    public static bool IsEmpty(int[] amounts)
    {
        if (amounts == null) return true;
        foreach (int a in amounts) if (a > 0) return false;
        return true;
    }

    /// <summary>"6 Bois · 2 Ferraille" (seules les valeurs > 0 sont affichées)</summary>
    public static string Format(int[] amounts, string prefix = "", bool shortNames = false)
    {
        if (IsEmpty(amounts)) return "rien";
        var names = shortNames ? ShortNames : Names;
        var parts = new List<string>();
        for (int i = 0; i < Count && i < amounts.Length; i++)
            if (amounts[i] > 0) parts.Add(prefix + amounts[i] + " " + names[i]);
        return string.Join(" · ", parts);
    }
}

[Serializable]
public class PlacedBuilding
{
    public string id;
    public int x;
    public int y;
}

[Serializable]
public class ActiveQuest
{
    public int uid;
    public string questId;
    public long startMs;
    public long endMs;
}

/// <summary>
/// État complet d'une ville. C'est le serveur qui fait autorité : le client ne fait
/// qu'afficher la dernière copie reçue.
/// </summary>
[Serializable]
public class TownState
{
    public string playerId;
    public string playerName;

    public int day = 1;                 // Jour en cours (1 = avant la première attaque)
    public long firstConnectionMs;      // Première connexion du joueur (Unix ms, heure serveur)
    public long dayDurationMs;          // Durée entre deux attaques

    public int actions;
    public int citizens;
    public bool dead;

    public int gridWidth;
    public int gridHeight;
    public int nextUid = 1;

    public int[] resources = new int[ResourceInfo.Count];
    public List<PlacedBuilding> buildings = new List<PlacedBuilding>();
    public List<ActiveQuest> quests = new List<ActiveQuest>();

    public PlacedBuilding GetAt(int x, int y)
    {
        foreach (var b in buildings)
            if (b.x == x && b.y == y) return b;
        return null;
    }
}

[Serializable]
public class AttackReport
{
    public int day;
    public int horde;
    public int defense;
    public int overflow;
    public int deaths;          // Tués par la horde
    public int thirstDeaths;    // Morts de soif
    public int citizensLeft;
    public int waterUsed;
    public bool townFell;
    public List<string> destroyed = new List<string>();
    public int[] produced = new int[ResourceInfo.Count];
}

[Serializable]
public class QuestReport
{
    public string questName;
    public int[] loot = new int[ResourceInfo.Count];
    public bool citizenLost;
}

/// <summary>Réponse type du serveur : l'état à jour + ce qui s'est passé depuis la dernière synchro.</summary>
[Serializable]
public class SyncPayload
{
    public TownState state;
    public long serverNowMs;
    public List<AttackReport> attacks = new List<AttackReport>();
    public List<QuestReport> questReports = new List<QuestReport>();
}

public class ServerResult<T>
{
    public bool ok;
    public string error;
    public T data;

    public static ServerResult<T> Ok(T data) { return new ServerResult<T> { ok = true, data = data }; }
    public static ServerResult<T> Fail(string error, T data = default(T)) { return new ServerResult<T> { ok = false, error = error, data = data }; }
}
