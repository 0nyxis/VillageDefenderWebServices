using HttpClient;
using System.Collections.Generic;
using UnityEngine;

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

    public bool CreateAccount(string _username, string _password)
    {
        bool result = false;

        if (_username != null && _password != null)
        {

            Player player = new();
            player.Username = _username;//Nickname
            player.Password = _password;//Value

            result = bool.Parse(restClient.SendToWebService("CreateAccount", HttpClient.HttpVerb.POST, player));
        }

        return result;
    }

    public Player Login(string _username, string _password)
    {
        if (_username != null && _password != null)
        {
            Player player = new();
            player.Username = _username;//Nickname
            player.Password = _password;//Value

            //string result = restClient.SendToWebService("Login", HttpClient.HttpVerb.POST, player);
            string result = restClient.SendToWebService("Login", HttpClient.HttpVerb.POST, player);

            if (result == null)
            {
                return null;
            }
            else
            {
                player = Newtonsoft.Json.JsonConvert.DeserializeObject<Player>(result);

                return player;
            }

            //sendButton.GetComponentInParent<Canvas>().enabled = false;
        }

        return null;
    }

    public Player GetPlayer(string name)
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
