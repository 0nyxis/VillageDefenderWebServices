using HttpClient;
using Mono.Cecil;
using System.Collections.Generic;
using UnityEngine;

public class HttpScriptResource : MonoBehaviour
{
    public static RestClient restClient;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        HttpClient.RestClient.Init();
        restClient = new HttpClient.RestClient();

        //on affiche uniquement les noms à ligne
        //string httpContent = restClient.SendToWebService("TestScores", HttpClient.HttpVerb.GET);
        //Player player = Newtonsoft.Json.JsonConvert.DeserializeObject<Player>(httpContent);
    }

    // Update is called once per frame
    void Update()
    {

    }

    private string GetResourceNameByType(ResourcesType type)
    {
        switch(type)
        {
            case ResourcesType.Wood:
                return "wood";
            case ResourcesType.Stone:
                return "stone";
            case ResourcesType.Gold:
                return "gold";
            case ResourcesType.Food:
                return "food";
            case ResourcesType.Iron:
                return "iron";
            default:
                return "error type";
        }
    }

    public bool AddPlayerResource(uint userId, ResourcesType type, int _quantity)
    {
        string resourceName = GetResourceNameByType(type);
        //If doesn't work try POST, 
        uint rsrcId = uint.Parse(restClient.SendToWebService("GetResourceId", HttpClient.HttpVerb.POST, resourceName));

        bool result = false;

        //TODO later check what rsrcId returns if the resource doesn't exist, maybe 0 or null
        if (userId != 0u && rsrcId != 0u)
        {
            PlayerResource plrResource = new PlayerResource
            {
                playerId = userId,
                resourceId = rsrcId,
                quantity = _quantity
            };

            result = bool.Parse(restClient.SendToWebService("PostPlayerResource", HttpClient.HttpVerb.POST, plrResource));
        }

        return result;
    }

    public int GetPlayerResource(uint userId, ResourcesType type)
    {
        string resourceName = GetResourceNameByType(type);
        //If doesn't work try POST, 
        uint rsrcId = uint.Parse(restClient.SendToWebService("GetResourceId", HttpClient.HttpVerb.POST, resourceName));

        //TODO later check what rsrcId returns if the resource doesn't exist, maybe 0 or null
        if (userId != 0u && rsrcId != 0u)
        {
            PlayerResource plrResource = new PlayerResource
            {
                playerId = userId,
                resourceId = rsrcId
            };

            string request = restClient.SendToWebService("GetPlayerResource", HttpClient.HttpVerb.POST, plrResource);

            if (request != null)
            {
                //plrResource = Newtonsoft.Json.JsonConvert.DeserializeObject<PlayerResource>(result);
                //return plrResource;
                return int.Parse(request);
            }
        }

        return -1;
    }

    public bool UpdatePlayerResource(uint userId, ResourcesType type, int _quantity)
    {
        string resourceName = GetResourceNameByType(type);
        //If doesn't work try POST, 
        uint rsrcId = uint.Parse(restClient.SendToWebService("GetResourceId", HttpClient.HttpVerb.POST, resourceName));

        //TODO later check what rsrcId returns if the resource doesn't exist, maybe 0 or null
        if (userId != 0u && rsrcId != 0u)
        {
            PlayerResource plrResource = new PlayerResource
            {
                playerId = userId,
                resourceId = rsrcId,
                quantity = _quantity
            };

            bool result = int.Parse(restClient.SendToWebService("PutPlayerResource", HttpClient.HttpVerb.PUT, plrResource)) == 1;

            return result;
        }

        return false;
    }

    public bool DeletePlayerResource(uint userId, ResourcesType type)
    {
        string resourceName = GetResourceNameByType(type);
        //If doesn't work try POST, 
        uint rsrcId = uint.Parse(restClient.SendToWebService("GetResourceId", HttpClient.HttpVerb.POST, resourceName));

        //TODO later check what rsrcId returns if the resource doesn't exist, maybe 0 or null
        if (userId != 0u && rsrcId != 0u)
        {
            PlayerResource plrResource = new PlayerResource
            {
                playerId = userId,
                resourceId = rsrcId
            };

            bool result = int.Parse(restClient.SendToWebService("DeletePlayerResource", HttpClient.HttpVerb.PUT, plrResource)) == 1;

            return result;
        }

        return false;
    }
}
