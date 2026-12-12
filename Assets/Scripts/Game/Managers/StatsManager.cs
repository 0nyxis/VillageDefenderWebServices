using System.Collections.Generic;
using System.Data;
using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    VillageDto villageStats;
    List<BuildingDto> buildingStats;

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

    public void LoadLeaderboardStats()
    {

    }

    public void LoadGameStats()
    {
        if (villageStats != null) villageStats.Empty();
        if (buildingStats != null) buildingStats.Clear();

        // villageStats = ...
        // buildingsStats = ...
    }

    public List<BuildingDto> GetBuildings()
    {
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
