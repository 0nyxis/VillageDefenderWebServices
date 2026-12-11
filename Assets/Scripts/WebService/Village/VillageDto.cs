using System.Text.Json.Serialization;

public class VillageDto
{
    [JsonInclude]
    public uint Id;

    [JsonInclude]
    public uint IdPlayer;

    [JsonInclude]
    public string Name = "";

    public void Empty()
    {
        Id = 0;
        IdPlayer = 0;
        Name = "";
    }
}
