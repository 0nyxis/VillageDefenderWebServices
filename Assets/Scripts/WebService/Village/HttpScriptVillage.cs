using HttpClient;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class HttpScript : MonoBehaviour
{
    [SerializeField]
    TMP_InputField nicknameInput;

    public static RestClient restClient;

    void Start()
    {
        HttpClient.RestClient.Init();
        restClient = new HttpClient.RestClient();

        //string httpContent = restClient.SendToWebService("TestScores", HttpClient.HttpVerb.GET);
        //List<VillageDto> villages = Newtonsoft.Json.JsonConvert.DeserializeObject<List<VillageDto>>(httpContent);
    }

    public List<string> GetSendInfoVillage()
    {
        if (!nicknameInput.Equals(string.Empty))
        {
            List<string> strings = new();

            strings.Add(nicknameInput.text);

            return strings;
        }
        else
        {
            return null;
        }
    }

    public void PostVillage()
    {
        List<string> strings = GetSendInfoVillage();

        if (strings != null)
        {

            VillageDto village = new();
            village.Id = uint.Parse(strings[0]);//ID
            village.IdPlayer = uint.Parse(strings[1]);//ID Player
            village.Name = strings[2];//Name

            restClient.SendToWebService("PostVillage", HttpClient.HttpVerb.POST, village );

            GetComponentInParent<Canvas>().enabled = false;
        }
    }

    public void AddBuildingInVillage()
    {
        var dtobuild = new BuildingDto
        {

        };
    }
}
