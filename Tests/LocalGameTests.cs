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
        Assert.Equal("P2-5", game.History[0].Notation);
        Assert.Equal('b', game.Turn);
        Assert.Equal("rC", game.Snapshot(0)[7, 7]);
        Assert.Equal("rC", game.Snapshot()[7, 4]);

        var snapshot = game.Snapshot();
        snapshot[7, 4] = null;
        Assert.Equal("rC", game.Snapshot()[7, 4]);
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
