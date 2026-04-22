using System.Text.Json.Serialization;

namespace RPSSL.Infrastructure.Models.Game.Gameplay.Requests;

public class PlayRoundRequestBase
{
    [JsonPropertyName("player")]
    public int PlayerChoice { get; set; }
}