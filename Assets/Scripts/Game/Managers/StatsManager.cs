using System.Collections.Generic;
using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    VillageDto villageStats;
    List<BuildingDto> buildingStats;

    // Joueur connecté (rempli par MenuScript après le LogIn). Conservé entre les scènes.
    public Player CurrentPlayer { get; private set; }
    public bool IsLoggedIn => CurrentPlayer != null;

    public uint CurrentVillageId => villageStats != null ? villageStats.Id : 0;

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
    }

    public void SetCurrentPlayer(Player _player)
    {
        CurrentPlayer = _player;
    }

    public void LogOut()
    {
        CurrentPlayer = null;
        if (villageStats != null) villageStats.Empty();
        if (buildingStats != null) buildingStats.Clear();
    }

    public void LoadLeaderboardStats()
    {
        // ===================================================================================
        // [HTTP] TROU — Classement
        // -----------------------------------------------------------------------------------
        // Aucune requête de leaderboard n'existe dans WebService pour l'instant.
        // (HttpScriptPlayer contient seulement des restes commentés d'un ancien "TestScores".)
        // Quand elle existera, par exemple :
        //   string json = HttpScriptPlayer.restClient.SendToWebService("GetLeaderboard", HttpClient.HttpVerb.GET);
        //   leaderboard = Newtonsoft.Json.JsonConvert.DeserializeObject<List<...>>(json);
        // ===================================================================================
    }

    public void LoadGameStats(HttpScriptBuilding httpbuilding, HttpScriptVillage httpVillage)
    {
        if (villageStats != null) villageStats.Empty();
        if (buildingStats != null) buildingStats.Clear();

        if (CurrentPlayer == null || httpbuilding == null || httpVillage == null) return;

        villageStats = httpVillage.GetVillageByPlayerId(CurrentPlayer.Id);

        if (villageStats != null)
        {
            buildingStats = httpbuilding.GetBuildingsByVillageId(villageStats.Id);
        }
        Debug.Log($"[STATS] Village chargé = {(villageStats != null ? villageStats.Id.ToString() : "NULL")}, Bâtiments = {(buildingStats != null ? buildingStats.Count : 0)}");
    }

    public List<BuildingDto> GetBuildings()
    {
        return buildingStats ?? new List<BuildingDto>();

        //if (buildingStats != null && buildingStats.Count > 0)
        //{
        //    return buildingStats;
        //}
        //return FakeVillage();
    }

    private List<BuildingDto> FakeVillage()
    {
        List<BuildingDto> buildings = new List<BuildingDto>();

        BuildingDto buildingOne = new BuildingDto();
        BuildingDto buildingTwo = new BuildingDto();
        BuildingDto buildingThree = new BuildingDto();
        BuildingDto buildingFour = new BuildingDto();

        buildingOne.Id = 1;
        buildingOne.positionX = 1;
        buildingOne.positionY = 5;

        buildingTwo.Id = 2;
        buildingTwo.positionX = 2;
        buildingTwo.positionY = 7;

        buildingThree.Id = 3;
        buildingThree.positionX = 5;
        buildingThree.positionY = 2;

        buildingFour.Id = 4;
        buildingFour.positionX = 7;
        buildingFour.positionY = 9;

        buildings.Add(buildingOne);
        buildings.Add(buildingTwo);
        buildings.Add(buildingThree);
        buildings.Add(buildingFour);

        return buildings;
    }
}