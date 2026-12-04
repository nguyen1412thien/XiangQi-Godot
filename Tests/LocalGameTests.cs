using System.Collections.Generic;
using ChineseChess.Core;
using Xunit;

namespace ChineseChess.Tests;

public sealed class LocalGameTests
{
    [Fact]
    public void LegalCommitPreservesReplaySnapshotAndRejectsDuplicate()
    {
        var game = new LocalGame();
        var move = new Move(new Square(7, 7), new Square(7, 4));

        Assert.True(game.TryMove(move));
        Assert.False(game.TryMove(move));
        Assert.Single(game.History);
        Assert.Equal("C2=5", game.History[0].Notation);
        Assert.Equal('b', game.Turn);
        Assert.Equal("rC", game.Snapshot(0)[7, 7]);
        Assert.Equal("rC", game.Snapshot()[7, 4]);

        var snapshot = game.Snapshot();
        snapshot[7, 4] = null;
        Assert.Equal("rC", game.Snapshot()[7, 4]);
    }

    [Fact]
    public void RepeatedPerpetualCheckLosesAndNeutralCycleDraws()
    {
        static (List<string?[,]> Positions, List<MoveRecord> History) RepeatedCycle(bool redChecks)
        {
            var board = new string?[InitialPosition.Rows, InitialPosition.Columns];
            board[0, 4] = "bK";
            board[9, 4] = "rK";
            board[5, 4] = "rP";
            var positions = new List<string?[,]> { board };
            var history = new List<MoveRecord>();
            var cycle = new[]
            {
                new Move(new Square(9, 4), new Square(9, 5)),
                new Move(new Square(0, 4), new Square(0, 5)),
                new Move(new Square(9, 5), new Square(9, 4)),
                new Move(new Square(0, 5), new Square(0, 4)),
            };
            for (int repeat = 0; repeat < 2; repeat++)
            foreach (var move in cycle)
            {
                char side = history.Count % 2 == 0 ? 'r' : 'b';
                history.Add(new MoveRecord(move, side, "", null, redChecks && side == 'r'));
                board = Rules.Apply(board, move);
                positions.Add(board);
            }
            return (positions, history);
        }

        var checking = RepeatedCycle(redChecks: true);
        Assert.Equal(('b', "perpetual-check-or-chase"),
            Rules.RepetitionOutcome(checking.Positions, checking.History));

        var neutral = RepeatedCycle(redChecks: false);
        Assert.Equal(((char?)null, "repetition-draw"),
            Rules.RepetitionOutcome(neutral.Positions, neutral.History));
    }

    [Fact]
    public void RepeatedChaseOfSamePieceLoses()
    {
        var board = new string?[InitialPosition.Rows, InitialPosition.Columns];
        board[0, 4] = "bK";
        board[9, 4] = "rK";
        board[5, 0] = "rR";
        board[5, 4] = "bP";
        var positions = new List<string?[,]> { board };
        var history = new List<MoveRecord>();
        var cycle = new[]
        {
            new Move(new Square(5, 0), new Square(5, 1)),
            new Move(new Square(0, 4), new Square(0, 5)),
            new Move(new Square(5, 1), new Square(5, 0)),
            new Move(new Square(0, 5), new Square(0, 4)),
        };
        for (int repeat = 0; repeat < 2; repeat++)
        foreach (var move in cycle)
        {
            char side = history.Count % 2 == 0 ? 'r' : 'b';
            history.Add(new MoveRecord(move, side, "", null, false));
            board = Rules.Apply(board, move);
            positions.Add(board);
        }

        Assert.Equal(('b', "perpetual-check-or-chase"),
            Rules.RepetitionOutcome(positions, history));
    }

    [Fact]
    public void RepeatedNeutralCycleEndsGameAsDraw()
    {
        var game = new LocalGame();
        var cycle = new[]
        {
            new Move(new Square(9, 1), new Square(7, 2)),
            new Move(new Square(0, 1), new Square(2, 2)),
            new Move(new Square(7, 2), new Square(9, 1)),
            new Move(new Square(2, 2), new Square(0, 1)),
        };

        for (int repeat = 0; repeat < 2; repeat++)
        foreach (var move in cycle)
            Assert.True(game.TryMove(move));

        Assert.True(game.GameOver);
        Assert.True(game.IsDraw);
        Assert.Null(game.Winner);
        Assert.Equal("repetition-draw", game.EndReason);
        Assert.False(game.TryMove(cycle[0]));
    }

    [Fact]
    public void ResignationBlocksFurtherMoves()
    {
        var game = new LocalGame();
        game.Resign();
        Assert.Equal('b', game.Winner);
        Assert.True(game.Resigned);
        Assert.False(game.TryMove(new Move(new Square(6, 4), new Square(5, 4))));
        Assert.Empty(game.History);
    }
}
