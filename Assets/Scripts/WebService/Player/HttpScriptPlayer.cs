using HttpClient;
using System.Collections.Generic;
using System.Net.Http;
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

        //on affiche uniquement les noms à ligne
        //string httpContent = restClient.SendToWebService("TestScores", HttpClient.HttpVerb.GET);
        //Player player = Newtonsoft.Json.JsonConvert.DeserializeObject<Player>(httpContent);
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void CreateAccount()
    {
        // TODO replace string getter
        List<string> strings = new List<string>();//sendButton.GetSendInfo();

        if (strings != null)
        {

            Player player = new();
            player.Username = strings[0];//Nickname
            player.Password = strings[1];//Value

            restClient.SendToWebService("CreateAccount", HttpClient.HttpVerb.POST, player);


            //sendButton.listscoreScript.PopulateBestScoreList();
            //sendButton.GetComponentInParent<Canvas>().enabled = false;

            ////affichage console
            //string httpContent = restClient.SendToWebService("TestScores", HttpClient.HttpVerb.GET);

            //List<Score> scores = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Score>>(httpContent);

            //foreach (Score scored in scores)
            //{
            //    Debug.Log(scored.Nickname);
            //}
        }
    }

    public void Login()
    {
        List<string> strings = new List<string>();//sendButton.GetSendInfo();

        if (strings != null)
        {

            Player player = new();
            player.Username = strings[0];//Nickname
            player.Password = strings[1];//Value

            string result = restClient.SendToWebService("Login", HttpClient.HttpVerb.POST, player);

            if (result != null)
            {
                Debug.Log(result);

                //Show it on screen too
            }
            else
            {
                player = Newtonsoft.Json.JsonConvert.DeserializeObject<Player>(result);
                
                // do login completed
                // like give out proper info
            }

            //sendButton.GetComponentInParent<Canvas>().enabled = false;
        }
    }

    public Player? GetPlayer(string name)
    {
        if (name == null)
        {
            return null;
        }

        string result = restClient.SendToWebService("GetPlayer", HttpClient.HttpVerb.POST, name);

        if (result != null)
        {
            Debug.Log(result);

            return null;
        }
        else
        {
            Player plr = Newtonsoft.Json.JsonConvert.DeserializeObject<Player>(result);

            return plr;
        }
    }

    public void PutPlayerName()
    {
        // TODO Get text name
        string newName = string.Empty;//sendButton.GetSendInfo();

        if (string.IsNullOrEmpty(newName))
        {
            string plrName = string.Empty; // TODO get the username of the logged in player
            List<string> data = new List<string>();
            data.Add(plrName);
            data.Add(newName);

            string result = restClient.SendToWebService("PutPlayerName", HttpClient.HttpVerb.PUT, data);

            if (result != null)
            {
                Debug.Log(result);
                //show it
            }
            else
            {
                //
            }

            //sendButton.GetComponentInParent<Canvas>().enabled = false;
        }
    }
}
