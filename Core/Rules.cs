using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ChineseChess.Core;

public readonly record struct Square(int Row, int Column)
{
    public bool InBounds => Row is >= 0 and < InitialPosition.Rows &&
        Column is >= 0 and < InitialPosition.Columns;

    public Square Offset(int rows, int columns) => new(Row + rows, Column + columns);
}

public readonly record struct Move(Square From, Square To);

public static class Rules
{
    private static readonly (int Row, int Column)[] Orthogonal = [(1, 0), (-1, 0), (0, 1), (0, -1)];
    private static readonly (int Row, int Column)[] Diagonal = [(1, 1), (1, -1), (-1, 1), (-1, -1)];
    private static readonly (int Row, int Column)[] HorseJumps =
        [(-2, -1), (-2, 1), (2, -1), (2, 1), (-1, -2), (1, -2), (-1, 2), (1, 2)];
    private const string PieceTypes = "KAEHRCP";
    private const string NotationLetters = "GSTMXPB";
    private const string FenLetters = "KABNRCP";

    public static char Opponent(char side) => side == 'r' ? 'b' : 'r';

    public static Square Flip(Square square) =>
        new(InitialPosition.Rows - 1 - square.Row, InitialPosition.Columns - 1 - square.Column);

    public static IEnumerable<Move> LegalMoves(string?[,] board, char side)
    {
        for (int row = 0; row < InitialPosition.Rows; row++)
        for (int column = 0; column < InitialPosition.Columns; column++)
        {
            if (board[row, column]?[0] != side)
                continue;
            foreach (var move in LegalMovesAt(board, new Square(row, column)))
                yield return move;
        }
    }

    public static IEnumerable<Move> LegalMovesAt(string?[,] board, Square from)
    {
        if (!from.InBounds || board[from.Row, from.Column] is not { } piece)
            return [];

        return PseudoMoves(board, from, piece).Where(move => !InCheck(Apply(board, move), piece[0]));
    }

    private static IEnumerable<Move> PseudoMoves(string?[,] board, Square from, string piece)
    {
        char side = piece[0];
        char type = piece[1];
        if (type is 'R' or 'C')
        {
            foreach (var (row, column) in Orthogonal)
            {
                bool encounteredScreen = false;
                for (var to = from.Offset(row, column); to.InBounds; to = to.Offset(row, column))
                {
                    string? target = board[to.Row, to.Column];
                    if (target is null)
                    {
                        if (!encounteredScreen)
                            yield return new Move(from, to);
                        continue;
                    }

                    if (type == 'C' && !encounteredScreen)
                    {
                        encounteredScreen = true;
                        continue;
                    }

                    if (target[0] != side)
                        yield return new Move(from, to);
                    break;
                }
            }
            yield break;
        }

        foreach (var to in StepTargets(board, from, side, type))
        {
            if (to.InBounds && board[to.Row, to.Column]?[0] != side)
                yield return new Move(from, to);
        }
    }

    private static IEnumerable<Square> StepTargets(string?[,] board, Square from, char side, char type)
    {
        switch (type)
        {
            case 'K':
            case 'A':
                foreach (var (row, column) in type == 'K' ? Orthogonal : Diagonal)
                {
                    var to = from.Offset(row, column);
                    if (InPalace(to, side))
                        yield return to;
                }
                break;
            case 'E':
                foreach (var (row, column) in Diagonal)
                {
                    var to = from.Offset(2 * row, 2 * column);
                    var eye = from.Offset(row, column);
                    if (to.InBounds && !CrossedRiver(to.Row, side) && board[eye.Row, eye.Column] is null)
                        yield return to;
                }
                break;
            case 'H':
                foreach (var (row, column) in HorseJumps)
                {
                    var to = from.Offset(row, column);
                    var leg = from.Offset(row / 2, column / 2);
                    if (to.InBounds && board[leg.Row, leg.Column] is null)
                        yield return to;
                }
                break;
            case 'P':
                yield return from.Offset(side == 'r' ? -1 : 1, 0);
                if (CrossedRiver(from.Row, side))
                {
                    yield return from.Offset(0, -1);
                    yield return from.Offset(0, 1);
                }
                break;
        }
    }

    private static bool InPalace(Square square, char side) =>
        square.Column is >= 3 and <= 5 &&
        (side == 'r' ? square.Row is >= 7 and <= 9 : square.Row is >= 0 and <= 2);

    private static bool CrossedRiver(int row, char side) => side == 'r' ? row <= 4 : row >= 5;

    private static Square? FindKing(string?[,] board, char side)
    {
        string king = side == 'r' ? "rK" : "bK";
        for (int row = 0; row < InitialPosition.Rows; row++)
        for (int column = 3; column <= 5; column++)
        {
            if (board[row, column] == king)
                return new Square(row, column);
        }
        return null;
    }

    private static bool Facing(string?[,] board, Square red, Square black)
    {
        if (red.Column != black.Column)
            return false;

        for (int row = black.Row + 1; row < red.Row; row++)
        {
            if (board[row, red.Column] is not null)
                return false;
        }
        return true;
    }

    public static bool InCheck(string?[,] board, char side)
    {
        var red = FindKing(board, 'r');
        var black = FindKing(board, 'b');
        if (red is { } redKing && black is { } blackKing && Facing(board, redKing, blackKing))
            return true;

        var king = side == 'r' ? red : black;
        if (king is null)
            return true;

        char opponent = Opponent(side);
        for (int row = 0; row < InitialPosition.Rows; row++)
        for (int column = 0; column < InitialPosition.Columns; column++)
        {
            if (board[row, column] is { } piece && piece[0] == opponent &&
                PseudoMoves(board, new Square(row, column), piece).Any(move => move.To == king.Value))
                return true;
        }
        return false;
    }

    public static string?[,] Apply(string?[,] board, Move move)
    {
        var next = (string?[,])board.Clone();
        next[move.To.Row, move.To.Column] = next[move.From.Row, move.From.Column];
        next[move.From.Row, move.From.Column] = null;
        return next;
    }

    public static string ToNotation(string?[,] board, Move move, bool redFileOrder = false)
    {
        string piece = board[move.From.Row, move.From.Column]!;
        char side = piece[0];
        char type = piece[1];
        int Number(int column) => !redFileOrder && side == 'r' ? InitialPosition.Columns - column : column + 1;

        string suffix = Number(move.From.Column).ToString();
        if (type is 'R' or 'H' or 'C' or 'P')
        {
            int[] sameColumn = Enumerable.Range(0, InitialPosition.Rows)
                .Where(row => board[row, move.From.Column] == piece).ToArray();
            if (sameColumn.Length == 2)
                suffix = move.From.Row == (side == 'r' ? sameColumn[0] : sameColumn[1]) ? "t" : "s";
        }

        string prefix = NotationLetters[PieceTypes.IndexOf(type)] + suffix;
        int toColumn = Number(move.To.Column);
        if (move.From.Row == move.To.Row)
            return $"{prefix}-{toColumn}";

        int delta = move.To.Row - move.From.Row;
        char direction = (side == 'r' ? delta < 0 : delta > 0) ? '.' : '/';
        int target = type is 'R' or 'C' or 'K' or 'P' ? Math.Abs(delta) : toColumn;
        return $"{prefix}{direction}{target}";
    }

    public static string ToFen(string?[,] board, char turn)
    {
        var fen = new StringBuilder();
        for (int row = 0; row < InitialPosition.Rows; row++)
        {
            if (row > 0)
                fen.Append('/');
            int empty = 0;
            for (int column = 0; column < InitialPosition.Columns; column++)
            {
                if (board[row, column] is not { } piece)
                {
                    empty++;
                    continue;
                }

                if (empty > 0)
                    fen.Append(empty);
                empty = 0;
                char letter = FenLetters[PieceTypes.IndexOf(piece[1])];
                fen.Append(piece[0] == 'r' ? letter : char.ToLowerInvariant(letter));
            }
            if (empty > 0)
                fen.Append(empty);
        }
        return fen.Append(turn == 'r' ? " w - - 0 1" : " b - - 0 1").ToString();
    }

    public static string DetectOpening(IReadOnlyList<string> history)
    {
        if (history.Count == 0)
            return "Chưa xác định";

        string first = history[0];
        string second = history.Count > 1 ? history[1] : "";
        if (first is "P2-5" or "P8-5")
        {
            if (second is "M8.7" or "M2.3") return "Pháo đầu đối Bình phong mã";
            if (second == first) return "Thuận pháo (đối công mạnh)";
            if (second is "P2-5" or "P8-5") return "Nghịch pháo";
            return "Pháo đầu";
        }

        return first switch
        {
            "B3.1" or "B7.1" => "Tiên nhân chỉ lộ",
            "T3.5" or "T7.5" => "Phi tượng cuộc",
            "M2.3" or "M8.7" => "Khởi mã cuộc",
            _ => "Khai cuộc tự do",
        };
    }
}
