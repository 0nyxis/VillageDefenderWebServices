using HttpClient;
using System.Collections.Generic;
using UnityEngine;

public class HttpScript : MonoBehaviour
{
    [SerializeField]
    SendVillage sendButton;

    public static RestClient restClient;

    void Start()
    {
        HttpClient.RestClient.Init();
        restClient = new HttpClient.RestClient();

        string httpContent = restClient.SendToWebService("TestScores", HttpClient.HttpVerb.GET);

        List<Village> villages = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Village>>(httpContent);


        //TODO :

        // Ajouter un "POST"
        // Vous ajouterez un canvas à votre scène , avec 3 champs de saisie type textbox (Id, Nickname, Score value), 
        // et un bouton "Send"
        // Ce bouton enverra un score à votre serveur REST

        // Puis Vous consulterez à nouveau les scores pour vérifier l'effectivité de l'ajout précédent
        // Il faudra changer le canvas, pour afficher la liste avec les 10 premiers scores
        // Peut être il serait préférable de modifier le controller sur serveur, pour ne fournir que 10 scores max, ou demander via l'api le nombre de résultat 
        // et le limiter ici à 10

        //on affiche uniquement les noms à ligne
        foreach (Village village in villages)
        {
            Debug.Log(village.Name);
        }
    }

    public void PostVillage()
    {
        List<string> strings = sendButton.GetSendInfoVillage();

        if (strings != null)
        {

            Village village = new();
            village.Id = uint.Parse(strings[0]);//ID
            village.IdPlayer = uint.Parse(strings[1]);//ID Player
            village.Name = strings[2];//Name

            restClient.SendToWebService("PostVillage", HttpClient.HttpVerb.POST, village );


            //sendButton.listscoreScript.PopulateBestScoreList();
            sendButton.GetComponentInParent<Canvas>().enabled = false;

            //affichage console
            //string httpContent = restClient.SendToWebService("TestScores", HttpClient.HttpVerb.GET);

            //List<Village> villages = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Village>>(httpContent);

            //foreach (Village vil in villages)
            //{
            //    Debug.Log(vil.Name);
            //}
        }
    }
}
