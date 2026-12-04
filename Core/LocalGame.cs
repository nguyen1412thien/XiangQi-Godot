using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseChess.Core;

public sealed record MoveRecord(Move Move, char Side, string Notation, string? Captured, bool InCheck);

public sealed class LocalGame
{
    private readonly List<string?[,]> positions = [InitialPosition.Create()];
    private readonly List<MoveRecord> history = [];
    private readonly IReadOnlyList<MoveRecord> historyView;

    public LocalGame() => historyView = history.AsReadOnly();

    public IReadOnlyList<MoveRecord> History => historyView;
    public char Turn => history.Count % 2 == 0 ? 'r' : 'b';
    public char? Winner { get; private set; }
    public bool Resigned { get; private set; }
    public bool GameOver { get; private set; }
    public bool IsDraw { get; private set; }
    public string? EndReason { get; private set; }

    public string?[,] Snapshot(int? ply = null) =>
        (string?[,])positions[ply ?? history.Count].Clone();

    public string DisplayNotationAt(int index) =>
        history[index].Notation;

    public bool TryMove(Move move)
    {
        var position = positions[^1];
        if (GameOver || !move.From.InBounds ||
            position[move.From.Row, move.From.Column]?[0] != Turn ||
            !Rules.LegalMovesAt(position, move.From).Contains(move))
            return false;

        char side = Turn;
        char nextSide = Rules.Opponent(side);
        var nextPosition = Rules.Apply(position, move);
        var record = new MoveRecord(move, side, Rules.ToNotation(position, move),
            position[move.To.Row, move.To.Column], Rules.InCheck(nextPosition, nextSide));
        positions.Add(nextPosition);
        history.Add(record);

        if (!Rules.LegalMoves(nextPosition, nextSide).Any())
        {
            Winner = side;
            GameOver = true;
            EndReason = record.InCheck ? "checkmate" : "stalemate";
        }
        else if (Rules.RepetitionOutcome(positions, history) is { } repetition)
        {
            Winner = repetition.Winner;
            IsDraw = repetition.Winner is null;
            GameOver = true;
            EndReason = repetition.Reason;
        }
        return true;
    }

    public void Resign()
    {
        if (GameOver)
            return;
        Winner = Rules.Opponent(Turn);
        Resigned = true;
        GameOver = true;
        EndReason = "resign";
    }
}
