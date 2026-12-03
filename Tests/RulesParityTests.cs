using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ChineseChess.Core;
using Xunit;

namespace ChineseChess.Tests;

public sealed class RulesParityTests
{
    public static IEnumerable<object[]> Positions()
    {
        using var fixture = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "rules-fixtures.json")));
        foreach (var position in fixture.RootElement.GetProperty("positions").EnumerateArray())
            yield return [position.GetProperty("id").GetString()!, position.GetRawText()];
    }

    [Theory]
    [MemberData(nameof(Positions))]
    public void MatchesWebRules(string id, string positionJson)
    {
        using var position = JsonDocument.Parse(positionJson);
        var fixture = position.RootElement;
        var rows = fixture.GetProperty("board");
        var board = new string?[InitialPosition.Rows, InitialPosition.Columns];
        for (int row = 0; row < InitialPosition.Rows; row++)
        for (int column = 0; column < InitialPosition.Columns; column++)
            board[row, column] = rows[row][column].GetString();

        var history = fixture.GetProperty("history").EnumerateArray()
            .Select(item => item.GetProperty("notation").GetString()!).ToArray();
        Assert.Equal(fixture.GetProperty("opening").GetString(), Rules.DetectOpening(history));

        foreach (char side in "rb")
        {
            var expected = fixture.GetProperty("sides").GetProperty(side.ToString());
            Assert.Equal(expected.GetProperty("inCheck").GetBoolean(), Rules.InCheck(board, side));
            Assert.Equal(expected.GetProperty("fen").GetString(), Rules.ToFen(board, side));

            var moves = Rules.LegalMoves(board, side).ToArray();
            var expectedMoves = expected.GetProperty("moves").EnumerateArray().ToArray();
            Assert.True(moves.Length == expectedMoves.Length, $"Move count differs for {id}/{side}");
            for (int i = 0; i < moves.Length; i++)
            {
                var item = expectedMoves[i];
                var move = new Move(
                    new Square(item.GetProperty("fromR").GetInt32(), item.GetProperty("fromC").GetInt32()),
                    new Square(item.GetProperty("toR").GetInt32(), item.GetProperty("toC").GetInt32()));
                Assert.Equal(move, moves[i]);
                Assert.Equal(item.GetProperty("notation").GetString(), Rules.ToNotation(board, move));
                Assert.Equal(item.GetProperty("nextFen").GetString(),
                    Rules.ToFen(Rules.Apply(board, move), Rules.Opponent(side)));
            }
        }
    }
}
