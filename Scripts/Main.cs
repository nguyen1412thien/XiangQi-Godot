using Godot;
using ChineseChess.Core;

namespace ChineseChess;

public partial class Main : Control
{
    public override void _Ready()
    {
        var board = XiangqiRules.CreateInitialBoard();
        var legalMoves = XiangqiRules.GetLegalMoves(board, ChineseChess.Core.Side.Red);
        GD.Print($"[ChineseChess] Godot 4.7 Mono ready! Initial Red legal moves: {legalMoves.Count}");
        GD.Print($"[ChineseChess] Initial FEN: {XiangqiRules.ToFEN(board, ChineseChess.Core.Side.Red)}");
    }
}
