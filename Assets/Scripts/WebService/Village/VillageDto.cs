using System.Text.Json.Serialization;
using UnityEngine;

public class VillageDto
{
    [JsonInclude]
    public uint Id;

    [JsonInclude]
    public uint IdPlayer;

    [JsonInclude]
    public string Name = "";
}
