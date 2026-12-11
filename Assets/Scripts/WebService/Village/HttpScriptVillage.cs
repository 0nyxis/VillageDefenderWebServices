using HttpClient;
using TMPro;
using UnityEngine;

public class HttpScript : MonoBehaviour
{
    [SerializeField]
    TMP_InputField nicknameInput;

    public static RestClient restClient;

    uint currentVillageId;

    void Start()
    {
        HttpClient.RestClient.Init();
        restClient = new HttpClient.RestClient();
    }

    public void PostVillage(uint idPlayer)
    {
        string name = string.Empty;

        if (!nicknameInput.Equals(string.Empty))
        {
            name = nicknameInput.text;
        }

        if (name != string.Empty)
        {
            var dtovill= new VillageDto
            {
                IdPlayer = idPlayer,
                Name = name
            };

            restClient.SendToWebService("PostVillage", HttpClient.HttpVerb.POST, dtovill);
            GetComponentInParent<Canvas>().enabled = false;
        }
    }

    public void PostBuilding(BatType type, int hp, int posX, int posY)
    {
        var dtobuild = new BuildingDto
        {
            IdVillage = currentVillageId,
            Type = type,
            hp = hp,
            positionX = posX,
            positionY = posY
        };

        restClient.SendToWebService("PostBuilding", HttpClient.HttpVerb.POST, dtobuild);
    }
}
