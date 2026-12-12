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

    public void LoadGameStats()
    {
        if (villageStats != null) villageStats.Empty();
        if (buildingStats != null) buildingStats.Clear();

        // ===================================================================================
        // [HTTP] TROU — Village + buildings du joueur connecté
        // -----------------------------------------------------------------------------------
        // Il n'existe PAS encore de route GET pour le village ni pour les buildings :
        // WebService ne propose que PostVillage (POST) et PostBuilding (POST).
        //
        // Quand elles existeront (noms à confirmer avec l'équipe WebService) :
        //   uint idPlayer = CurrentPlayer.Id;
        //   string villageJson = HttpScriptPlayer.restClient.SendToWebService("GetVillage", HttpClient.HttpVerb.GET, null, "?idPlayer=" + idPlayer);
        //   villageStats = Newtonsoft.Json.JsonConvert.DeserializeObject<VillageDto>(villageJson);
        //
        //   string buildingsJson = HttpScriptPlayer.restClient.SendToWebService("GetBuildings", HttpClient.HttpVerb.GET, null, "?idVillage=" + villageStats.Id);
        //   buildingStats = Newtonsoft.Json.JsonConvert.DeserializeObject<List<BuildingDto>>(buildingsJson);
        //
        // Si le joueur n'a pas encore de village : HttpScript.PostVillage(CurrentPlayer.Id)
        // (attention, PostVillage lit le nom dans un TMP_InputField "nicknameInput" qu'il faudra lui assigner).
        // ===================================================================================
    }

    public List<BuildingDto> GetBuildings()
    {
        // [HTTP] Remplacer par "return buildingStats;" une fois LoadGameStats() branché.
        return FakeVillage();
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
