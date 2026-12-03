using System;
using System.IO;
using System.Text.Json;
using ChineseChess.Core;
using Xunit;

namespace ChineseChess.Tests;

public sealed class InitialPositionTests
{
    [Fact]
    public void InitialBoardMatchesWebFixture()
    {
        using var fixture = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "rules-fixtures.json")));
        var position = fixture.RootElement.GetProperty("positions")[0];
        Assert.Equal("initial", position.GetProperty("id").GetString());

        var expected = position.GetProperty("board");
        var actual = InitialPosition.Create();
        Assert.Equal(expected.GetArrayLength(), actual.GetLength(0));
        for (int row = 0; row < actual.GetLength(0); row++)
        {
            Assert.Equal(expected[row].GetArrayLength(), actual.GetLength(1));
            for (int column = 0; column < actual.GetLength(1); column++)
                Assert.Equal(expected[row][column].GetString(), actual[row, column]);
        }
    }
}
