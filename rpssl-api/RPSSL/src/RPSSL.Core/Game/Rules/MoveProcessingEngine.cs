using System.Collections.ObjectModel;
using RPSSL.Core.Enums;
using RPSSL.Core.Game.Players;
using RPSSL.Core.Game.Results;

namespace RPSSL.Core.Game.Rules;

public class MoveProcessingEngine
{
    private readonly ReadOnlyDictionary<Move, List<Move>> _winningMoves = new(
        new Dictionary<Move, List<Move>>
        {
            { Move.Rock, [Move.Scissors, Move.Lizard] },
            { Move.Paper, [Move.Rock, Move.Spock] },
            { Move.Scissors, [Move.Paper, Move.Lizard] },
            { Move.Lizard, [Move.Spock, Move.Paper] },
            { Move.Spock, [Move.Scissors, Move.Rock] }
        });

    public RoundResult PlayMove(PlayerMovePair movePair)
    {
        var playerMove = movePair.Player1Move;
        var opponentMove = movePair.Player2Move;

        if (_winningMoves[playerMove.Move].Contains(opponentMove.Move))
        {
            return RoundResult.Win(
                movePair.GameId, 
                movePair.RoundId, 
                playerMove.PlayerId, 
                opponentMove.PlayerId, 
                playerMove.Move, 
                opponentMove.Move);
        }

        if (_winningMoves[opponentMove.Move].Contains(playerMove.Move))
        {
            return RoundResult.Loss(
                movePair.GameId, 
                movePair.RoundId, 
                playerMove.PlayerId, 
                opponentMove.PlayerId, 
                playerMove.Move, 
                opponentMove.Move);
        }

        return RoundResult.Draw(
            movePair.GameId, 
            movePair.RoundId, 
            playerMove.PlayerId, 
            opponentMove.PlayerId, 
            playerMove.Move, 
            opponentMove.Move);
    }

    public RoundStats PlayRound(Guid gameId, Guid roundId, List<PlayerMove> playerMoves)
    {
        var playerMovesMatrix = playerMoves
            .SelectMany(
                pm => playerMoves
                    .Except([pm])
                    .Select(om => new PlayerMovePair(gameId, roundId, pm, om)))
            .ToList();

        var roundResults = playerMovesMatrix.Select(PlayMove).ToList();

        return RoundStats.Create(gameId, roundId, roundResults);
    }
}
