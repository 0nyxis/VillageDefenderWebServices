using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// Base de données du jeu : règles, bâtiments, expéditions.
// Volontairement sans dépendance à UnityEngine pour pouvoir être réutilisée telle
// quelle côté serveur (projet C# .NET) — l'apparence des bâtiments est dans BuildingArt.
// ─────────────────────────────────────────────────────────────────────────────

public static class GameRules
{
    public const int ActionsPerDay = 10;
    public const int StartCitizens = 10;
    public const int GridWidth = 9;
    public const int GridHeight = 7;
    public const int MaxActiveQuests = 2;

    /// <summary>Un citoyen boit 1 ration d'eau par nuit, par tranche de 3 citoyens (arrondi au-dessus).</summary>
    public const int CitizensPerWaterRation = 3;

    /// <summary>Chaque tranche de 4 zombies qui passe les défenses tue un citoyen.</summary>
    public const int ZombiesPerDeath = 4;

    /// <summary>Chaque tranche de 15 zombies qui passe les défenses détruit un bâtiment.</summary>
    public const int ZombiesPerDestroyedBuilding = 15;

    public static readonly int[] StartResources = ResourceInfo.Make(wood: 8, scrap: 3, stone: 4, water: 6);

    /// <summary>Taille de base de la horde pour un jour donné (avant la variation aléatoire de ±15 %).</summary>
    public static int BaseHorde(int day)
    {
        int d = day - 1;
        return 12 + 8 * d + 2 * d * d; // J1: 12, J2: 22, J3: 36, J4: 54, J5: 76, J7: 128
    }

    public static int WaterNeeded(int citizens)
    {
        return (citizens + CitizensPerWaterRation - 1) / CitizensPerWaterRation;
    }
}

public class BuildingDef
{
    public string id;
    public string name;
    public string description;
    public bool buildable = true;
    public int actionCost;
    public int[] cost = ResourceInfo.Make();
    public int defense;
    public int[] production = ResourceInfo.Make(); // Produit chaque nuit
    public int waterUpkeep;                         // Eau consommée chaque nuit pour fonctionner
    public int shelter;                             // Citoyens protégés pendant l'attaque
    public bool revealsHorde;                       // Donne une estimation de la horde
    public int limit;                               // 0 = illimité

    /// <summary>Résumé court de l'effet, pour l'UI.</summary>
    public string EffectText()
    {
        var parts = new List<string>();
        if (defense > 0) parts.Add("+" + defense + " défense");
        if (!ResourceInfo.IsEmpty(production)) parts.Add(ResourceInfo.Format(production, "+") + " / nuit");
        if (waterUpkeep > 0) parts.Add("-" + waterUpkeep + " Eau / nuit");
        if (shelter > 0) parts.Add("protège " + shelter + " citoyens");
        if (revealsHorde) parts.Add("estime la horde");
        return string.Join(", ", parts);
    }
}

public class QuestDef
{
    public string id;
    public string name;
    public string description;
    public int actionCost;
    public int durationSeconds;
    public int[] lootMin = ResourceInfo.Make();
    public int[] lootMax = ResourceInfo.Make();
    public float lossChance; // Probabilité de perdre le citoyen envoyé
}

public static class GameDatabase
{
    public const string GateId = "porte";

    public static readonly List<BuildingDef> Buildings = new List<BuildingDef>
    {
        new BuildingDef {
            id = GateId, name = "Grande Porte", buildable = false, defense = 10,
            description = "Le cœur de la ville. Elle tient la horde à distance… un temps."
        },
        new BuildingDef {
            id = "palissade", name = "Palissade", actionCost = 1, cost = ResourceInfo.Make(wood: 4), defense = 6,
            description = "Des planches clouées à la va-vite. Mieux que rien."
        },
        new BuildingDef {
            id = "barbeles", name = "Barbelés", actionCost = 1, cost = ResourceInfo.Make(scrap: 3), defense = 5,
            description = "Ralentit les morts-vivants et lacère ce qu'il leur reste de chair."
        },
        new BuildingDef {
            id = "pieux", name = "Fosse à pieux", actionCost = 2, cost = ResourceInfo.Make(wood: 3, stone: 2), defense = 10,
            description = "Un trou, des pieux, de la patience."
        },
        new BuildingDef {
            id = "mur", name = "Mur de pierre", actionCost = 3, cost = ResourceInfo.Make(wood: 2, stone: 6), defense = 18,
            description = "Lourd, long à monter, mais il encaisse."
        },
        new BuildingDef {
            id = "tourelle", name = "Tourelle à eau", actionCost = 3, cost = ResourceInfo.Make(scrap: 5, stone: 2), defense = 16, waterUpkeep = 2,
            description = "Asperge la horde à haute pression. Sans eau, elle ne sert à rien."
        },
        new BuildingDef {
            id = "tour", name = "Tour de guet", actionCost = 2, cost = ResourceInfo.Make(wood: 5, scrap: 2), defense = 3, revealsHorde = true, limit = 1,
            description = "Permet d'estimer la taille de la prochaine horde."
        },
        new BuildingDef {
            id = "puits", name = "Puits", actionCost = 2, cost = ResourceInfo.Make(wood: 2, stone: 4), production = ResourceInfo.Make(water: 4), limit = 2,
            description = "De l'eau trouble, mais de l'eau. Les citoyens en boivent chaque nuit."
        },
        new BuildingDef {
            id = "scierie", name = "Scierie", actionCost = 2, cost = ResourceInfo.Make(wood: 3, scrap: 3), production = ResourceInfo.Make(wood: 3), limit = 2,
            description = "Débite les arbres morts ramenés de l'Outre-Monde."
        },
        new BuildingDef {
            id = "atelier", name = "Atelier", actionCost = 2, cost = ResourceInfo.Make(wood: 4, stone: 2), production = ResourceInfo.Make(scrap: 2), limit = 2,
            description = "Récupère et redresse la ferraille de la ville."
        },
        new BuildingDef {
            id = "abri", name = "Abri souterrain", actionCost = 3, cost = ResourceInfo.Make(wood: 3, scrap: 2, stone: 4), shelter = 2,
            description = "Deux citoyens s'y cachent pendant l'attaque."
        },
    };

    public static readonly List<QuestDef> Quests = new List<QuestDef>
    {
        new QuestDef {
            id = "decombres", name = "Fouiller les décombres", actionCost = 1, durationSeconds = 30,
            lootMin = ResourceInfo.Make(wood: 1, scrap: 0), lootMax = ResourceInfo.Make(wood: 3, scrap: 2),
            description = "Juste derrière les murs. Rapide, sans risque, peu rentable."
        },
        new QuestDef {
            id = "foret", name = "Forêt morte", actionCost = 2, durationSeconds = 120,
            lootMin = ResourceInfo.Make(wood: 5), lootMax = ResourceInfo.Make(wood: 9),
            description = "Des troncs secs à perte de vue."
        },
        new QuestDef {
            id = "carriere", name = "Carrière abandonnée", actionCost = 2, durationSeconds = 180,
            lootMin = ResourceInfo.Make(stone: 3), lootMax = ResourceInfo.Make(stone: 6),
            description = "La pierre est lourde, le chemin est long."
        },
        new QuestDef {
            id = "source", name = "Source souterraine", actionCost = 2, durationSeconds = 120, lossChance = 0.05f,
            lootMin = ResourceInfo.Make(water: 4), lootMax = ResourceInfo.Make(water: 7),
            description = "Une grotte humide. On y entend parfois gratter."
        },
        new QuestDef {
            id = "fantome", name = "Ville fantôme", actionCost = 3, durationSeconds = 300, lossChance = 0.15f,
            lootMin = ResourceInfo.Make(wood: 1, scrap: 4, stone: 1), lootMax = ResourceInfo.Make(wood: 3, scrap: 8, stone: 3),
            description = "Une ville tombée. Riche en ferraille… et en cadavres ambulants."
        },
    };

    public static BuildingDef GetBuilding(string id)
    {
        foreach (var b in Buildings) if (b.id == id) return b;
        return null;
    }

    public static QuestDef GetQuest(string id)
    {
        foreach (var q in Quests) if (q.id == id) return q;
        return null;
    }
}
