using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// Règles autoritaires du jeu. C'est ce code qui doit tourner CÔTÉ SERVEUR.
// Aujourd'hui il est appelé par LocalMockServer ; demain, copiez Data/ dans votre
// backend C# et appelez les mêmes fonctions depuis vos endpoints.
// Aucune dépendance Unity (System.Random, System.Math uniquement).
// ─────────────────────────────────────────────────────────────────────────────

public static class GameSimulation
{
    // ── Création ────────────────────────────────────────────────────────────

    public static TownState CreateTown(string playerId, string playerName, long nowMs, long dayDurationMs)
    {
        var s = new TownState
        {
            playerId = playerId,
            playerName = playerName,
            day = 1,
            firstConnectionMs = nowMs,
            dayDurationMs = dayDurationMs,
            actions = GameRules.ActionsPerDay,
            citizens = GameRules.StartCitizens,
            gridWidth = GameRules.GridWidth,
            gridHeight = GameRules.GridHeight,
            resources = (int[])GameRules.StartResources.Clone(),
        };
        s.buildings.Add(new PlacedBuilding { id = GameDatabase.GateId, x = s.gridWidth / 2, y = s.gridHeight / 2 });
        return s;
    }

    // ── Temps ───────────────────────────────────────────────────────────────

    /// <summary>L'attaque du jour N tombe à firstConnection + N × durée d'un jour.</summary>
    public static long NextAttackMs(TownState s)
    {
        return s.firstConnectionMs + s.day * s.dayDurationMs;
    }

    /// <summary>Résout dans l'ordre chronologique tout ce qui s'est passé hors ligne.</summary>
    public static void ProcessPending(TownState s, long nowMs, SyncPayload outPayload)
    {
        int guard = 0;
        while (guard++ < 1000)
        {
            long attackMs = NextAttackMs(s);

            ActiveQuest next = null;
            foreach (var q in s.quests)
                if (q.endMs <= nowMs && (next == null || q.endMs < next.endMs)) next = q;

            if (next != null && (s.dead || next.endMs <= attackMs))
            {
                s.quests.Remove(next);
                if (!s.dead) outPayload.questReports.Add(ResolveQuest(s, next));
                continue;
            }

            if (!s.dead && attackMs <= nowMs)
            {
                outPayload.attacks.Add(ResolveNight(s));
                continue;
            }
            break;
        }
    }

    // ── Actions du joueur ───────────────────────────────────────────────────

    public static string TryBuild(TownState s, string buildingId, int x, int y)
    {
        var def = GameDatabase.GetBuilding(buildingId);
        if (s.dead) return "Votre ville est tombée.";
        if (def == null || !def.buildable) return "Bâtiment inconnu.";
        if (x < 0 || y < 0 || x >= s.gridWidth || y >= s.gridHeight) return "Hors de la ville.";
        if (s.GetAt(x, y) != null) return "Cet emplacement est occupé.";
        if (def.limit > 0 && CountBuilding(s, def.id) >= def.limit) return "Limite atteinte pour " + def.name + " (" + def.limit + ").";
        if (s.actions < def.actionCost) return "Pas assez d'actions (" + def.actionCost + " requises).";
        if (!HasResources(s, def.cost)) return "Ressources insuffisantes : " + ResourceInfo.Format(def.cost) + ".";

        s.actions -= def.actionCost;
        Spend(s, def.cost);
        s.buildings.Add(new PlacedBuilding { id = def.id, x = x, y = y });
        return null;
    }

    public static string TryStartQuest(TownState s, string questId, long nowMs)
    {
        var def = GameDatabase.GetQuest(questId);
        if (s.dead) return "Votre ville est tombée.";
        if (def == null) return "Expédition inconnue.";
        if (s.quests.Count >= GameRules.MaxActiveQuests) return "Déjà " + GameRules.MaxActiveQuests + " expéditions en cours.";
        if (s.citizens - s.quests.Count <= 1) return "Plus aucun citoyen disponible.";
        if (s.actions < def.actionCost) return "Pas assez d'actions (" + def.actionCost + " requises).";

        s.actions -= def.actionCost;
        s.quests.Add(new ActiveQuest
        {
            uid = s.nextUid++,
            questId = def.id,
            startMs = nowMs,
            endMs = nowMs + def.durationSeconds * 1000L,
        });
        return null;
    }

    // ── Calculs ─────────────────────────────────────────────────────────────

    /// <summary>Défense totale. Les bâtiments à entretien en eau ne comptent que si on peut les alimenter.</summary>
    public static int ComputeDefense(TownState s, int waterAvailable, out int waterUsed)
    {
        int def = 0;
        waterUsed = 0;
        foreach (var b in s.buildings)
        {
            var d = GameDatabase.GetBuilding(b.id);
            if (d == null) continue;
            if (d.waterUpkeep > 0)
            {
                if (waterAvailable - waterUsed < d.waterUpkeep) continue;
                waterUsed += d.waterUpkeep;
            }
            def += d.defense;
        }
        return def;
    }

    public static int ComputeDefense(TownState s)
    {
        int unused;
        return ComputeDefense(s, s.resources[(int)ResourceType.Water], out unused);
    }

    public static int HordeSize(TownState s, int day)
    {
        var rng = new Random(Seed(s.playerId, day * 7919));
        double variation = 0.85 + rng.NextDouble() * 0.30; // ±15 %
        return (int)Math.Round(GameRules.BaseHorde(day) * variation);
    }

    public static bool CanEstimateHorde(TownState s)
    {
        foreach (var b in s.buildings)
        {
            var d = GameDatabase.GetBuilding(b.id);
            if (d != null && d.revealsHorde) return true;
        }
        return false;
    }

    /// <summary>Fourchette affichée par la Tour de guet (la vraie valeur est dedans).</summary>
    public static void HordeEstimate(TownState s, out int min, out int max)
    {
        int real = HordeSize(s, s.day);
        var rng = new Random(Seed(s.playerId, s.day * 104729));
        int spread = Math.Max(3, real / 6);
        int offset = rng.Next(0, spread + 1);
        min = Math.Max(0, real - offset);
        max = min + spread;
    }

    public static int CountBuilding(TownState s, string id)
    {
        int n = 0;
        foreach (var b in s.buildings) if (b.id == id) n++;
        return n;
    }

    public static bool HasResources(TownState s, int[] cost)
    {
        for (int i = 0; i < ResourceInfo.Count; i++)
            if (s.resources[i] < cost[i]) return false;
        return true;
    }

    // ── Résolutions ─────────────────────────────────────────────────────────

    static QuestReport ResolveQuest(TownState s, ActiveQuest q)
    {
        var def = GameDatabase.GetQuest(q.questId);
        var report = new QuestReport { questName = def != null ? def.name : q.questId };
        if (def == null) return report;

        var rng = new Random(Seed(s.playerId, q.uid * 31 + 17));
        for (int i = 0; i < ResourceInfo.Count; i++)
        {
            report.loot[i] = rng.Next(def.lootMin[i], def.lootMax[i] + 1);
            s.resources[i] += report.loot[i];
        }

        if (rng.NextDouble() < def.lossChance && s.citizens > 1)
        {
            report.citizenLost = true;
            s.citizens--;
        }
        return report;
    }

    /// <summary>
    /// La nuit, dans l'ordre : tourelles alimentées → attaque → dégâts → production → soif → recharge.
    /// </summary>
    static AttackReport ResolveNight(TownState s)
    {
        var r = new AttackReport { day = s.day };
        var rng = new Random(Seed(s.playerId, s.day * 15485863));
        int water = (int)ResourceType.Water;

        // 1. Défense (les tourelles consomment leur eau)
        int upkeep;
        r.defense = ComputeDefense(s, s.resources[water], out upkeep);
        s.resources[water] -= upkeep;
        r.waterUsed = upkeep;

        // 2. Attaque
        r.horde = HordeSize(s, s.day);
        r.overflow = Math.Max(0, r.horde - r.defense);

        if (r.overflow > 0)
        {
            int shelter = 0;
            foreach (var b in s.buildings)
            {
                var d = GameDatabase.GetBuilding(b.id);
                if (d != null) shelter += d.shelter;
            }

            int victims = (r.overflow + GameRules.ZombiesPerDeath - 1) / GameRules.ZombiesPerDeath;
            int exposed = Math.Max(0, s.citizens - shelter);
            r.deaths = Math.Min(victims, exposed);
            s.citizens -= r.deaths;

            // 3. Bâtiments détruits (jamais la porte)
            int toDestroy = r.overflow / GameRules.ZombiesPerDestroyedBuilding;
            for (int i = 0; i < toDestroy; i++)
            {
                var candidates = s.buildings.FindAll(b => b.id != GameDatabase.GateId);
                if (candidates.Count == 0) break;
                var victim = candidates[rng.Next(candidates.Count)];
                s.buildings.Remove(victim);
                var vd = GameDatabase.GetBuilding(victim.id);
                r.destroyed.Add(vd != null ? vd.name : victim.id);
            }
        }

        // 4. Production des bâtiments survivants
        foreach (var b in s.buildings)
        {
            var d = GameDatabase.GetBuilding(b.id);
            if (d == null) continue;
            for (int i = 0; i < ResourceInfo.Count; i++)
            {
                r.produced[i] += d.production[i];
                s.resources[i] += d.production[i];
            }
        }

        // 5. Soif : chaque ration manquante coûte un citoyen
        if (s.citizens > 0)
        {
            int need = GameRules.WaterNeeded(s.citizens);
            int drunk = Math.Min(need, s.resources[water]);
            s.resources[water] -= drunk;
            r.waterUsed += drunk;
            r.thirstDeaths = Math.Min(need - drunk, s.citizens);
            s.citizens -= r.thirstDeaths;
        }

        // 6. Bilan + recharge
        r.citizensLeft = s.citizens;
        r.townFell = s.citizens <= 0;
        s.dead = r.townFell;
        s.day++;
        s.actions = GameRules.ActionsPerDay;
        return r;
    }

    // ── Utilitaires ─────────────────────────────────────────────────────────

    static void Spend(TownState s, int[] cost)
    {
        for (int i = 0; i < ResourceInfo.Count; i++) s.resources[i] -= cost[i];
    }

    /// <summary>Hash FNV-1a stable (string.GetHashCode change d'un runtime à l'autre).</summary>
    static int Seed(string text, int salt)
    {
        unchecked
        {
            uint h = 2166136261;
            if (text != null)
                foreach (char c in text) { h ^= c; h *= 16777619; }
            h ^= (uint)salt;
            h *= 16777619;
            return (int)(h & 0x7FFFFFFF);
        }
    }
}
