using System.Text.Json.Serialization;
using System.Xml.Linq;
using UnityEngine;

public enum BatType
{
    None = -1,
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
    public uint IdVillage;

    [JsonInclude]
    public BatType Type;

    [JsonInclude]
    public int hp;

    [JsonInclude]
    public int positionX;

    [JsonInclude]
    public int positionY;


    public void Empty()
    {
        Id = 0;
        IdVillage = 0;
        Type = BatType.None;
        hp = 0;
        Position = Vector2.zero;
    }
}