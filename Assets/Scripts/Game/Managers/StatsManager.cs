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
        buildingOne.Position = new Vector2(1, 5);

        buildingTwo.Id = 2;
        buildingTwo.Position = new Vector2(2, 7);

        buildingThree.Id = 3;
        buildingThree.Position = new Vector2(5, 2);

        buildingFour.Id = 4;
        buildingFour.Position = new Vector2(7, 9);

        buildings.Add(buildingOne);
        buildings.Add(buildingTwo);
        buildings.Add(buildingThree);
        buildings.Add(buildingFour);

        return buildings;
    }
}
