using System.Text.Json.Serialization;

public class PlayerResource
{
    [JsonInclude]
    public uint playerId;

    [JsonInclude]
    public uint resourceId;

    [JsonInclude]
    public int quantity;
}

public enum ResourcesType
{
    Wood,
    Stone,
    Gold,
    Food,
    Iron
}
