using ChineseChess.Core;
using Xunit;

namespace ChineseChess.Tests;

public class XiangqiTests
{
    [Fact]
    public void InitialBoard_HasStandardFENAnd44RedMoves()
    {
        var board = XiangqiRules.CreateInitialBoard();
        string fen = XiangqiRules.ToFEN(board, Side.Red);

        Assert.Equal("rnbakabnr/9/1c5c1/p1p1p1p1p/9/9/P1P1P1P1P/1C5C1/9/RNBAKABNR w - - 0 1", fen);

        var redMoves = XiangqiRules.GetLegalMoves(board, Side.Red);
        Assert.Equal(44, redMoves.Count);
        Assert.False(XiangqiRules.IsInCheck(board, Side.Red));
        Assert.False(XiangqiRules.IsInCheck(board, Side.Black));
    }

    [Fact]
    public void KingsFacing_IsIllegalAndDetectedAsCheck()
    {
        var board = new Piece?[XiangqiRules.Rows, XiangqiRules.Cols];
        board[0, 4] = Piece.FromCode("bK");
        board[9, 4] = Piece.FromCode("rK");
        board[5, 4] = Piece.FromCode("rR");

        // Xe đỏ rời cột 4 sẽ làm hai Tướng đối mặt -> nước đi bất hợp lệ
        var rookMoves = XiangqiRules.GetLegalMovesForSquare(board, 5, 4);
        Assert.All(rookMoves, m => Assert.Equal(4, m.ToC));
    }

    [Fact]
    public void HorseLegBlocked_CannotJump()
    {
        var board = new Piece?[XiangqiRules.Rows, XiangqiRules.Cols];
        board[0, 3] = Piece.FromCode("bK"); // Khác cột để không bị lỗi hai Tướng đối mặt
        board[9, 4] = Piece.FromCode("rK");
        board[7, 4] = Piece.FromCode("rH");
        board[6, 4] = Piece.FromCode("rP"); // Cản chân Mã hướng lên

        var horseMoves = XiangqiRules.GetLegalMovesForSquare(board, 7, 4);
        Assert.DoesNotContain(horseMoves, m => m.ToR == 5);
        Assert.Equal(6, horseMoves.Count);
    }

    [Fact]
    public void ElephantEyeBlocked_CannotCrossOrJump()
    {
        var board = new Piece?[XiangqiRules.Rows, XiangqiRules.Cols];
        board[0, 3] = Piece.FromCode("bK"); // Khác cột để không bị lỗi hai Tướng đối mặt
        board[9, 4] = Piece.FromCode("rK");
        board[9, 2] = Piece.FromCode("rE");
        board[8, 3] = Piece.FromCode("rP"); // Cản mắt Tượng lên giữa

        var elephantMoves = XiangqiRules.GetLegalMovesForSquare(board, 9, 2);
        Assert.DoesNotContain(elephantMoves, m => m.ToR == 7 && m.ToC == 4);
        Assert.Single(elephantMoves); // Chỉ còn nước (7, 0)
    }

    [Fact]
    public void Notation_CentralCannonOpening_FormatsCorrectly()
    {
        var board = XiangqiRules.CreateInitialBoard();
        var move = new Move(7, 7, 7, 4); // Pháo 2 bình 5
        string note = XiangqiRules.ToNotation(board, move);
        Assert.Equal("P2-5", note);

        var history = new List<MoveRecord> { new(move, note, false) };
        Assert.Equal("Pháo đầu", XiangqiRules.DetectOpening(history));
    }

    [Fact]
    public async Task AI_ChoosesLegalMoveOnThread()
    {
        var board = XiangqiRules.CreateInitialBoard();
        var move = await XiangqiAI.ChooseBestMoveAsync(board, Side.Red, level: 5);

        Assert.NotNull(move);
        var legal = XiangqiRules.GetLegalMoves(board, Side.Red);
        Assert.Contains(move!.Value, legal);
    }
}
