using System.Text.Json.Serialization;

namespace RPSSL.Infrastructure.Models.Game.Gameplay.DTOs;

public class PlaySimplePveRoundResultDto : PlayRoundResultDto
{
    [JsonPropertyName("results")]
    public required string Result { get; init; }
    
    [JsonPropertyName("player")]
    public int PlayerChoice { get; init; }
    
    [JsonPropertyName("computer")]
    public int ComputerChoice { get; init; }
}