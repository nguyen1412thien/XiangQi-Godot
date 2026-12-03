using System.Text;

namespace ChineseChess.Core;

/// <summary>
/// Bộ máy luật Cờ Tướng (Xiangqi) chuẩn, port từ web/js/xiangqi.js.
/// </summary>
public static class XiangqiRules
{
    public const int Rows = 10;
    public const int Cols = 9;

    private static readonly (int Dr, int Dc)[] OrthogonalDirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];
    private static readonly (int Dr, int Dc)[] DiagonalDirs = [(1, 1), (1, -1), (-1, 1), (-1, -1)];
    private static readonly (int Dr, int Dc)[] ElephantDirs = [(2, 2), (2, -2), (-2, 2), (-2, -2)];
    private static readonly (int Dr, int Dc, int LegR, int LegC)[] HorseJumps =
    [
        (-2, -1, -1, 0), (-2, 1, -1, 0),
        (2, -1, 1, 0), (2, 1, 1, 0),
        (-1, -2, 0, -1), (1, -2, 0, -1),
        (-1, 2, 0, 1), (1, 2, 0, 1),
    ];

    public static Piece?[,] CreateInitialBoard()
    {
        var b = new Piece?[Rows, Cols];

        string[] backRankBlack = ["bR", "bH", "bE", "bA", "bK", "bA", "bE", "bH", "bR"];
        for (int c = 0; c < Cols; c++)
            b[0, c] = Piece.FromCode(backRankBlack[c]);

        b[2, 1] = Piece.FromCode("bC");
        b[2, 7] = Piece.FromCode("bC");
        for (int c = 0; c < Cols; c += 2)
            b[3, c] = Piece.FromCode("bP");

        string[] backRankRed = ["rR", "rH", "rE", "rA", "rK", "rA", "rE", "rH", "rR"];
        for (int c = 0; c < Cols; c++)
            b[9, c] = Piece.FromCode(backRankRed[c]);

        b[7, 1] = Piece.FromCode("rC");
        b[7, 7] = Piece.FromCode("rC");
        for (int c = 0; c < Cols; c += 2)
            b[6, c] = Piece.FromCode("rP");

        return b;
    }

    public static Piece?[,] CloneBoard(Piece?[,] board)
    {
        var next = new Piece?[Rows, Cols];
        Array.Copy(board, next, board.Length);
        return next;
    }

    public static bool InBounds(int r, int c) => r >= 0 && r < Rows && c >= 0 && c < Cols;

    public static bool InPalace(int r, int c, Side side)
    {
        if (c < 3 || c > 5) return false;
        return side == Side.Red ? r >= 7 && r <= 9 : r >= 0 && r <= 2;
    }

    public static List<Move> GetPseudoMovesForPiece(Piece?[,] board, int r, int c)
    {
        var moves = new List<Move>();
        var piece = board[r, c];
        if (piece is null) return moves;

        var side = piece.Value.Side;
        var type = piece.Value.Type;

        void AddIfValid(int tr, int tc)
        {
            if (!InBounds(tr, tc)) return;
            var target = board[tr, tc];
            if (target is null || target.Value.Side != side)
                moves.Add(new Move(r, c, tr, tc));
        }

        switch (type)
        {
            case PieceType.King:
                foreach (var (dr, dc) in OrthogonalDirs)
                {
                    int nr = r + dr, nc = c + dc;
                    if (InPalace(nr, nc, side)) AddIfValid(nr, nc);
                }
                break;

            case PieceType.Advisor:
                foreach (var (dr, dc) in DiagonalDirs)
                {
                    int nr = r + dr, nc = c + dc;
                    if (InPalace(nr, nc, side)) AddIfValid(nr, nc);
                }
                break;

            case PieceType.Elephant:
                foreach (var (dr, dc) in ElephantDirs)
                {
                    int nr = r + dr, nc = c + dc;
                    if (!InBounds(nr, nc)) continue;
                    // Không qua sông
                    if (side == Side.Red && nr < 5) continue;
                    if (side == Side.Black && nr > 4) continue;
                    // Kiểm tra cản mắt Tượng
                    int eyeR = r + dr / 2, eyeC = c + dc / 2;
                    if (board[eyeR, eyeC] is null) AddIfValid(nr, nc);
                }
                break;

            case PieceType.Horse:
                foreach (var (dr, dc, legR, legC) in HorseJumps)
                {
                    int lr = r + legR, lc = c + legC;
                    if (InBounds(lr, lc) && board[lr, lc] is null)
                        AddIfValid(r + dr, c + dc);
                }
                break;

            case PieceType.Rook:
                foreach (var (dr, dc) in OrthogonalDirs)
                {
                    int nr = r + dr, nc = c + dc;
                    while (InBounds(nr, nc))
                    {
                        var target = board[nr, nc];
                        if (target is null)
                        {
                            moves.Add(new Move(r, c, nr, nc));
                        }
                        else
                        {
                            if (target.Value.Side != side)
                                moves.Add(new Move(r, c, nr, nc));
                            break;
                        }
                        nr += dr;
                        nc += dc;
                    }
                }
                break;

            case PieceType.Cannon:
                foreach (var (dr, dc) in OrthogonalDirs)
                {
                    int nr = r + dr, nc = c + dc;
                    bool jumped = false;
                    while (InBounds(nr, nc))
                    {
                        var target = board[nr, nc];
                        if (!jumped)
                        {
                            if (target is null)
                                moves.Add(new Move(r, c, nr, nc));
                            else
                                jumped = true;
                        }
                        else
                        {
                            if (target is not null)
                            {
                                if (target.Value.Side != side)
                                    moves.Add(new Move(r, c, nr, nc));
                                break;
                            }
                        }
                        nr += dr;
                        nc += dc;
                    }
                }
                break;

            case PieceType.Pawn:
                int forward = side == Side.Red ? -1 : 1;
                AddIfValid(r + forward, c);
                bool crossedRiver = side == Side.Red ? r <= 4 : r >= 5;
                if (crossedRiver)
                {
                    AddIfValid(r, c - 1);
                    AddIfValid(r, c + 1);
                }
                break;
        }

        return moves;
    }

    public static (int R, int C)? FindKing(Piece?[,] board, Side side)
    {
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 3; c <= 5; c++)
            {
                var p = board[r, c];
                if (p is not null && p.Value.Side == side && p.Value.Type == PieceType.King)
                    return (r, c);
            }
        }
        return null;
    }

    public static bool KingsFacing(Piece?[,] board)
    {
        var rk = FindKing(board, Side.Red);
        var bk = FindKing(board, Side.Black);
        if (rk is null || bk is null || rk.Value.C != bk.Value.C) return false;

        for (int r = bk.Value.R + 1; r < rk.Value.R; r++)
        {
            if (board[r, rk.Value.C] is not null) return false;
        }
        return true;
    }

    public static bool IsInCheck(Piece?[,] board, Side side)
    {
        if (KingsFacing(board)) return true;
        var king = FindKing(board, side);
        if (king is null) return true;

        var opp = side == Side.Red ? Side.Black : Side.Red;
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                var p = board[r, c];
                if (p is not null && p.Value.Side == opp)
                {
                    var moves = GetPseudoMovesForPiece(board, r, c);
                    foreach (var m in moves)
                    {
                        if (m.ToR == king.Value.R && m.ToC == king.Value.C)
                            return true;
                    }
                }
            }
        }
        return false;
    }

    public static Piece?[,] ApplyMove(Piece?[,] board, Move move)
    {
        var next = CloneBoard(board);
        next[move.ToR, move.ToC] = next[move.FromR, move.FromC];
        next[move.FromR, move.FromC] = null;
        return next;
    }

    public static List<Move> GetLegalMoves(Piece?[,] board, Side side)
    {
        var legal = new List<Move>();
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                var p = board[r, c];
                if (p is not null && p.Value.Side == side)
                {
                    foreach (var m in GetPseudoMovesForPiece(board, r, c))
                    {
                        var next = ApplyMove(board, m);
                        if (!IsInCheck(next, side))
                            legal.Add(m);
                    }
                }
            }
        }
        return legal;
    }

    public static List<Move> GetLegalMovesForSquare(Piece?[,] board, int r, int c)
    {
        var p = board[r, c];
        if (p is null) return [];
        var side = p.Value.Side;
        var legal = new List<Move>();
        foreach (var m in GetPseudoMovesForPiece(board, r, c))
        {
            var next = ApplyMove(board, m);
            if (!IsInCheck(next, side))
                legal.Add(m);
        }
        return legal;
    }

    public static int ColToNumber(int c, Side side) => side == Side.Red ? 9 - c : c + 1;

    public static string ToNotation(Piece?[,] boardBefore, Move move)
    {
        var piece = boardBefore[move.FromR, move.FromC]
            ?? throw new InvalidOperationException("No piece at source square.");
        var meta = piece.Metadata;
        var side = piece.Side;
        int fromCol = ColToNumber(move.FromC, side);
        int toCol = ColToNumber(move.ToC, side);

        string prefix = $"{meta.Abbr}{fromCol}";
        if (piece.Type is PieceType.Rook or PieceType.Horse or PieceType.Cannon or PieceType.Pawn)
        {
            var sameColRows = new List<int>();
            for (int r = 0; r < Rows; r++)
            {
                if (boardBefore[r, move.FromC] == piece)
                    sameColRows.Add(r);
            }
            if (sameColRows.Count == 2)
            {
                bool isFirst = side == Side.Red
                    ? move.FromR == sameColRows.Min()
                    : move.FromR == sameColRows.Max();
                prefix = $"{meta.Abbr}{(isFirst ? 't' : 's')}";
            }
        }

        if (move.FromR == move.ToR)
            return $"{prefix}-{toCol}";

        bool advancing = side == Side.Red ? move.ToR < move.FromR : move.ToR > move.FromR;
        char op = advancing ? '.' : '/';
        bool straightPiece = piece.Type is PieceType.Rook or PieceType.Cannon or PieceType.King or PieceType.Pawn;
        int target = straightPiece ? Math.Abs(move.ToR - move.FromR) : toCol;
        return $"{prefix}{op}{target}";
    }

    public static string ToFEN(Piece?[,] board, Side turn)
    {
        var rows = new string[Rows];
        for (int r = 0; r < Rows; r++)
        {
            var sb = new StringBuilder();
            int empty = 0;
            for (int c = 0; c < Cols; c++)
            {
                var p = board[r, c];
                if (p is null)
                {
                    empty++;
                }
                else
                {
                    if (empty > 0)
                    {
                        sb.Append(empty);
                        empty = 0;
                    }
                    sb.Append(p.Value.Metadata.FenChar);
                }
            }
            if (empty > 0) sb.Append(empty);
            rows[r] = sb.ToString();
        }
        return $"{string.Join('/', rows)} {(turn == Side.Red ? 'w' : 'b')} - - 0 1";
    }

    public static string DetectOpening(IReadOnlyList<MoveRecord> history)
    {
        if (history.Count == 0) return "Chưa xác định";
        string m1 = history[0].Notation;
        string m2 = history.Count > 1 ? history[1].Notation : string.Empty;

        if (m1 is "P2-5" or "P8-5")
        {
            if (m2 is "M8.7" or "M2.3") return "Pháo đầu đối Bình phong mã";
            if (m2 == m1) return "Thuận pháo (đối công mạnh)";
            if ((m1 == "P2-5" && m2 == "P8-5") || (m1 == "P8-5" && m2 == "P2-5"))
                return "Nghịch pháo";
            return "Pháo đầu";
        }
        if (m1 is "B3.1" or "B7.1") return "Tiên nhân chỉ lộ";
        if (m1 is "T3.5" or "T7.5") return "Phi tượng cuộc";
        if (m1 is "M2.3" or "M8.7") return "Khởi mã cuộc";
        return "Khai cuộc tự do";
    }
}
