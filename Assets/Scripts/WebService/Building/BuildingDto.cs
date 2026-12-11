using System.Text.Json.Serialization;
using UnityEngine;

public enum BatType
{
    House = 0,
    Shop = 1,
    Defense = 2,
    Castle = 3
}

public class BuildingDto
{
    [JsonInclude]
    public int Id;

    [JsonInclude]
    public int IdVillage;

    [JsonInclude]
    public BatType Type;

    [JsonInclude]
    public int hp;

    [JsonInclude]
    public Vector2 Position;

}