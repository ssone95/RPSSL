namespace RPSSL.Infrastructure.Models.Game.Gameplay.DTOs;

public class Play1V1RoundResultDto : PlayRoundResultDto
{
    public Guid GameId { get; set; }
    public Guid RoundId { get; set; }
}