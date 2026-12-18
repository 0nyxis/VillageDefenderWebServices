using HttpClient;
using Newtonsoft.Json;
using UnityEngine;

public class HttpScriptVillage : MonoBehaviour
{
    public static RestClient restClient;

    void Start()
    {
        HttpClient.RestClient.Init();
        restClient = new HttpClient.RestClient();
    }

    //creation du premier village du joueur (OnClick() du bouton de creation de village dans)
    public bool PostVillage(uint idPlayer, string villageName)
    {
        if (string.IsNullOrEmpty(villageName)) return false;

        var dtovill = new VillageDto
        {
            IdPlayer = idPlayer,
            Name = villageName
        };

        restClient.SendToWebService("PostVillage", HttpVerb.POST, dtovill);
        Debug.Log($"[HTTP] PostVillage envoyé : Player={idPlayer}, Name={villageName}");
        return true;
    }

    //verifie si le joueur a deja un villahe ou non 
    public VillageDto GetVillageByPlayerId(uint idPlayer)
    {
        try
        {
            string jsonResponse = restClient.SendToWebService("GetVillageByPlayerId", HttpVerb.GET, null, "/" + idPlayer);
            Debug.Log($"[HTTP] GetVillage reçu : {jsonResponse}");
            return JsonConvert.DeserializeObject<VillageDto>(jsonResponse);
        }
        catch
        {
            return null;
        }
    }
}
