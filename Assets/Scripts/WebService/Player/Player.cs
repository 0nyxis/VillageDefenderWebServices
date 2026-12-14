using System.Text.Json.Serialization;
using UnityEngine;

public class Player
{
    [JsonInclude]
    public uint Id;

    [JsonInclude]
    public string Username = string.Empty;

    [JsonInclude]
    public string Password = string.Empty;
}

public enum ResourcesType
{
    Wood,
    Stone,
    Gold,
    Food,
    Iron
}