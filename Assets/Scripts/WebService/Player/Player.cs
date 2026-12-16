using System.Text.Json.Serialization;

public class Player
{
    [JsonInclude]
    public uint Id;

    [JsonInclude]
    public string Username = string.Empty;

    [JsonInclude]
    public string Password = string.Empty;
}