using System.Diagnostics;
using RPSSL.Core.Enums;

namespace RPSSL.Core.Game.Players;

public record PlayerMove(Guid PlayerId, Move Move);

[DebuggerDisplay("GameId: {GameId}, RoundId: {RoundId}, P1Move: {Player1Move.Move}, P2Move: {Player2Move.Move}")]
public class PlayerMovePair(Guid gameId, Guid roundId, PlayerMove playerMove, PlayerMove player2Move)
{
    public Guid GameId { get; } = gameId;
    public Guid RoundId { get; } = roundId;
    public PlayerMove Player1Move { get; } = playerMove;
    public PlayerMove Player2Move { get; } = player2Move;
    
}