using HttpClient;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

public class HttpScriptPlayer : MonoBehaviour
{
    public static RestClient restClient;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        HttpClient.RestClient.Init();
        restClient = new HttpClient.RestClient();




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
        string httpContent = restClient.SendToWebService("TestScores", HttpClient.HttpVerb.GET);

        Player player = Newtonsoft.Json.JsonConvert.DeserializeObject<Player>(httpContent);
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void PostScore()
    {
        //List<string> strings = sendButton.GetSendInfo();

        //if (strings != null)
        //{

        //    Player score = new();
        //    score.Id = uint.Parse(strings[0]);//ID
        //    score.Username = strings[1];//Nickname
        //    score.Password = uint.Parse(strings[2]);//Value

        //    restClient.SendToWebService("PostTestScores", HttpClient.HttpVerb.POST, score);


        //    sendButton.listscoreScript.PopulateBestScoreList();
        //    sendButton.GetComponentInParent<Canvas>().enabled = false;

        //    //affichage console
        //    string httpContent = restClient.SendToWebService("TestScores", HttpClient.HttpVerb.GET);

        //    List<Score> scores = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Score>>(httpContent);

        //    foreach (Score scored in scores)
        //    {
        //        Debug.Log(scored.Nickname);
        //    }
        //}
    }
}
