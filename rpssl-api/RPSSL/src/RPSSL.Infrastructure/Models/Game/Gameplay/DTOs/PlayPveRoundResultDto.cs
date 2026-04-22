namespace RPSSL.Infrastructure.Models.Game.Gameplay.DTOs;

public class PlayPveRoundResultDto : PlayRoundResultDto
{
    public Guid GameId { get; set; }
    public Guid RoundId { get; set; }
}