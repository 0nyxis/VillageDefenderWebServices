using HttpClient;
using Newtonsoft.Json;
using System.Collections.Generic;
using UnityEngine;

public class HttpScriptBuilding : MonoBehaviour
{
    public static RestClient restClient;

    void Start()
    {
        HttpClient.RestClient.Init();
        restClient = new HttpClient.RestClient();
    }

    //liste complète des batiments dans un village pour mettre à jour (Dans Start() script VillageManager qui charge le village au lancement du jeu)
    public List<BuildingDto> GetBuildingsByVillageId(uint villageId)
    {
        try
        {
            string jsonResponse = restClient.SendToWebService("GetBuildingsByVillageId", HttpVerb.GET, null, "/" + villageId);
            Debug.Log($"[HTTP] GetBuildings reçu : {jsonResponse}");
            return JsonConvert.DeserializeObject<List<BuildingDto>>(jsonResponse) ?? new List<BuildingDto>();
        }
        catch
        {
            return new List<BuildingDto>();
        }
    }

    //creation dun nouveau batiment par le joueur et lenvoi dans la bdd (à appeler quand on construit ou améliore le village)
    public void PostBuilding(uint villageId, BatType type, int hp, int posX, int posY)
    {
        var dtobuild = new BuildingDto
        {
            IdVillage = villageId,
            Type = type,
            hp = hp,
            positionX = posX,
            positionY = posY
        };

        restClient.SendToWebService("PostBuilding", HttpVerb.POST, dtobuild);
        Debug.Log($"[HTTP] PostBuilding envoyé : Village={villageId}, Type={type}, HP={hp}, Pos=({posX},{posY})");
    }

    //mett à jour les points de vies des batiments (à appeler quand on se fait attaquer)
    public void UpdateBuildingHp(BuildingDto building, int newHp)
    {
        building.hp = newHp;
        string response = restClient.SendToWebService("PutBuilding", HttpVerb.PUT, building);
        Debug.Log($"[HTTP] PutBuilding envoyé : Id={building.Id}, NewHP={newHp} | Réponse : {response}");
    }


    public void DeleteBuilding(int buildingId)
    {
        Debug.Log($"[HTTP] DeleteBuildingWithId envoyé : Id={buildingId}");
        restClient.SendToWebService("DeleteBuildingWithId", HttpVerb.DELETE, null, "/" + buildingId);
    }

}
