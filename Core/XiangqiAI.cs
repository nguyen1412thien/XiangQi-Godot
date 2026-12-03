using System.Diagnostics;
using System.Text;

namespace ChineseChess.Core;

public sealed record AiTier(int Depth, int TimeMs, int Noise, bool UseBook);

public sealed record MoveQualityResult(double Drop, Move? BestMove);

/// <summary>
/// AI Cờ Tướng: Opening Book + MVV-LVA + Alpha-Beta + Quiescence Search + Iterative Deepening.
/// Port từ web/js/ai.js, hỗ trợ chạy nền bằng Task.Run.
/// </summary>
public static class XiangqiAI
{
    private const double Inf = 1e9;

    private static int PieceValue(PieceType type) => type switch
    {
        PieceType.King => 10000,
        PieceType.Rook => 900,
        PieceType.Cannon => 450,
        PieceType.Horse => 400,
        PieceType.Elephant => 200,
        PieceType.Advisor => 200,
        PieceType.Pawn => 100,
        _ => 0
    };

    private static readonly int[,] PawnPst =
    {
        { 9,  9,  9, 11, 13, 11,  9,  9,  9 },
        { 19, 24, 34, 42, 44, 42, 34, 24, 19 },
        { 19, 24, 32, 37, 37, 37, 32, 24, 19 },
        { 19, 23, 27, 29, 30, 29, 27, 23, 19 },
        { 14, 18, 20, 27, 29, 27, 20, 18, 14 },
        { 7,  0, 13,  0, 16,  0, 13,  0,  7 },
        { 7,  0,  7,  0, 15,  0,  7,  0,  7 },
        { 0,  0,  0,  0,  0,  0,  0,  0,  0 },
        { 0,  0,  0,  0,  0,  0,  0,  0,  0 },
        { 0,  0,  0,  0,  0,  0,  0,  0,  0 },
    };

    private static readonly int[,] HorsePst =
    {
        { 4,  8, 16, 12,  4, 12, 16,  8,  4 },
        { 4, 10, 28, 16,  8, 16, 28, 10,  4 },
        { 12, 14, 16, 20, 18, 20, 16, 14, 12 },
        { 8, 24, 18, 24, 20, 24, 18, 24,  8 },
        { 6, 16, 14, 18, 16, 18, 14, 16,  6 },
        { 4, 12, 16, 14, 12, 14, 16, 12,  4 },
        { 2,  6,  8,  6, 10,  6,  8,  6,  2 },
        { 4,  2,  8,  8,  4,  8,  8,  2,  4 },
        { 0,  2,  4,  4, -2,  4,  4,  2,  0 },
        { 0, -4,  0,  0,  0,  0,  0, -4,  0 },
    };

    private static readonly int[,] RookPst =
    {
        { 14, 14, 12, 18, 16, 18, 12, 14, 14 },
        { 16, 20, 18, 24, 26, 24, 18, 20, 16 },
        { 12, 12, 12, 18, 18, 18, 12, 12, 12 },
        { 12, 18, 16, 22, 22, 22, 16, 18, 12 },
        { 12, 14, 12, 18, 18, 18, 12, 14, 12 },
        { 12, 16, 14, 20, 20, 20, 14, 16, 12 },
        { 6, 10,  8, 14, 14, 14,  8, 10,  6 },
        { 4,  8,  6, 14, 12, 14,  6,  8,  4 },
        { 8,  4,  8, 16,  8, 16,  8,  4,  8 },
        { -2, 10, 6, 14, 12, 14,  6, 10, -2 },
    };

    private static readonly int[,] CannonPst =
    {
        { 6,  4,  0, -10, -12, -10,  0,  4,  6 },
        { 2,  2,  0,  -4, -14,  -4,  0,  2,  2 },
        { 2,  2,  0, -10,  -8, -10,  0,  2,  2 },
        { 0,  0, -2,   4,  10,   4, -2,  0,  0 },
        { 0,  0,  0,   2,   8,   2,  0,  0,  0 },
        { -2, 0,  4,   2,   6,   2,  4,  0, -2 },
        { 0,  0,  0,   2,   4,   2,  0,  0,  0 },
        { 4,  0,  8,   6,  10,   6,  8,  0,  4 },
        { 0,  2,  4,   6,   6,   6,  4,  2,  0 },
        { 0,  0,  2,   6,   6,   6,  2,  0,  0 },
    };

    private static readonly Dictionary<string, string[]> OpeningBook = new()
    {
        [""] = ["P2-5", "P8-5", "B3.1", "B7.1", "T3.5", "M2.3"],
        ["P2-5"] = ["M8.7", "M2.3", "P8-5", "P2-5"],
        ["P8-5"] = ["M2.3", "M8.7", "P2-5", "P8-5"],
        ["B3.1"] = ["P8-5", "B7.1", "T3.5", "M8.7"],
        ["B7.1"] = ["P2-5", "B3.1", "T7.5", "M2.3"],
        ["T3.5"] = ["P8-5", "M8.7", "B7.1"],
        ["T7.5"] = ["P2-5", "M2.3", "B3.1"],
        ["M2.3"] = ["B7.1", "P8-5", "M8.7"],
        ["M8.7"] = ["B3.1", "P2-5", "M2.3"],
        ["P2-5 M8.7"] = ["M2.3", "X1-2", "B3.1"],
        ["P8-5 M2.3"] = ["M8.7", "X9-8", "B7.1"],
        ["P2-5 M8.7 M2.3"] = ["X9-8", "B7.1", "M2.3"],
        ["P8-5 M2.3 M8.7"] = ["X1-2", "B3.1", "M8.7"],
    };

    public static readonly Dictionary<int, AiTier> AiTiers = new()
    {
        [1] = new(1, 80, 120, false),
        [2] = new(2, 110, 65, false),
        [3] = new(2, 150, 30, false),
        [4] = new(3, 180, 18, true),
        [5] = new(3, 220, 8, true),
        [6] = new(4, 260, 3, true),
        [7] = new(4, 360, 0, true),
        [8] = new(5, 520, 0, true),
        [9] = new(6, 850, 0, true),
    };

    private static int PstBonus(PieceType type, int r, int c, Side side)
    {
        int row = side == Side.Red ? r : 9 - r;
        return type switch
        {
            PieceType.Pawn => PawnPst[row, c],
            PieceType.Horse => HorsePst[row, c],
            PieceType.Rook => RookPst[row, c],
            PieceType.Cannon => CannonPst[row, c],
            _ => 0
        };
    }

    public static string BoardKey(Piece?[,] board, Side side)
    {
        var sb = new StringBuilder(110);
        sb.Append(side == Side.Red ? 'r' : 'b').Append('|');
        for (int r = 0; r < XiangqiRules.Rows; r++)
        {
            for (int c = 0; c < XiangqiRules.Cols; c++)
            {
                var p = board[r, c];
                sb.Append(p is null ? "." : p.Value.Code);
            }
            sb.Append('/');
        }
        return sb.ToString();
    }

    public static double EvaluateBoard(Piece?[,] board, Side aiSide)
    {
        double score = 0;
        int redAdvisors = 0, blackAdvisors = 0;
        int redElephants = 0, blackElephants = 0;

        for (int r = 0; r < XiangqiRules.Rows; r++)
        {
            for (int c = 0; c < XiangqiRules.Cols; c++)
            {
                var p = board[r, c];
                if (p is null) continue;

                var side = p.Value.Side;
                var type = p.Value.Type;
                int val = PieceValue(type) + PstBonus(type, r, c, side);

                if (type == PieceType.Pawn)
                {
                    bool crossed = side == Side.Red ? r <= 4 : r >= 5;
                    if (crossed) val += 75;
                }
                else if (type == PieceType.Rook)
                {
                    bool ownPawnOnCol = false;
                    for (int rr = 0; rr < XiangqiRules.Rows; rr++)
                    {
                        var rp = board[rr, c];
                        if (rp is not null && rp.Value.Side == side && rp.Value.Type == PieceType.Pawn)
                        {
                            ownPawnOnCol = true;
                            break;
                        }
                    }
                    if (!ownPawnOnCol) val += 16;
                }
                else if (type == PieceType.Cannon && c == 4)
                {
                    val += 18;
                }
                else if (type == PieceType.Advisor)
                {
                    if (side == Side.Red) redAdvisors++;
                    else blackAdvisors++;
                }
                else if (type == PieceType.Elephant)
                {
                    if (side == Side.Red) redElephants++;
                    else blackElephants++;
                }

                score += side == aiSide ? val : -val;
            }
        }

        int redShield = (redAdvisors == 2 ? 25 : redAdvisors == 0 ? -30 : 0) + (redElephants == 2 ? 20 : 0);
        int blackShield = (blackAdvisors == 2 ? 25 : blackAdvisors == 0 ? -30 : 0) + (blackElephants == 2 ? 20 : 0);
        score += aiSide == Side.Red ? redShield - blackShield : blackShield - redShield;

        return score;
    }

    private static int MoveScoreHint(Piece?[,] board, Move m)
    {
        var victim = board[m.ToR, m.ToC];
        if (victim is not null)
        {
            var attacker = board[m.FromR, m.FromC]!.Value;
            return 10000 + PieceValue(victim.Value.Type) * 10 - PieceValue(attacker.Type);
        }
        return 0;
    }

    private static void OrderMoves(Piece?[,] board, List<Move> moves)
    {
        moves.Sort((a, b) => MoveScoreHint(board, b).CompareTo(MoveScoreHint(board, a)));
    }

    private static double Quiescence(
        Piece?[,] board, double alpha, double beta,
        bool maximizing, Side turnSide, Side aiSide, int qDepth)
    {
        double standPat = EvaluateBoard(board, aiSide);
        if (qDepth <= 0) return standPat;

        var opp = turnSide == Side.Red ? Side.Black : Side.Red;
        var captures = XiangqiRules.GetLegalMoves(board, turnSide)
            .Where(m => board[m.ToR, m.ToC] is not null)
            .ToList();
        OrderMoves(board, captures);

        if (maximizing)
        {
            if (standPat >= beta) return beta;
            if (standPat > alpha) alpha = standPat;

            foreach (var m in captures)
            {
                var next = XiangqiRules.ApplyMove(board, m);
                double val = Quiescence(next, alpha, beta, false, opp, aiSide, qDepth - 1);
                if (val > alpha) alpha = val;
                if (alpha >= beta) return beta;
            }
            return alpha;
        }
        else
        {
            if (standPat <= alpha) return alpha;
            if (standPat < beta) beta = standPat;

            foreach (var m in captures)
            {
                var next = XiangqiRules.ApplyMove(board, m);
                double val = Quiescence(next, alpha, beta, true, opp, aiSide, qDepth - 1);
                if (val < beta) beta = val;
                if (alpha >= beta) return alpha;
            }
            return beta;
        }
    }

    private static double AlphaBeta(
        Piece?[,] board, int depth, double alpha, double beta,
        bool maximizing, Side turnSide, Side aiSide, Stopwatch? timer, long deadlineMs)
    {
        if (timer is not null && deadlineMs > 0 && timer.ElapsedMilliseconds > deadlineMs)
            return EvaluateBoard(board, aiSide);

        var moves = XiangqiRules.GetLegalMoves(board, turnSide);
        if (moves.Count == 0)
            return maximizing ? -99999 - depth : 99999 + depth;

        if (depth == 0)
            return Quiescence(board, alpha, beta, maximizing, turnSide, aiSide, 4);

        var opp = turnSide == Side.Red ? Side.Black : Side.Red;
        OrderMoves(board, moves);

        if (maximizing)
        {
            double best = -Inf;
            foreach (var m in moves)
            {
                var next = XiangqiRules.ApplyMove(board, m);
                double val = AlphaBeta(next, depth - 1, alpha, beta, false, opp, aiSide, timer, deadlineMs);
                if (val > best) best = val;
                if (best > alpha) alpha = best;
                if (alpha >= beta) break;
            }
            return best;
        }
        else
        {
            double best = Inf;
            foreach (var m in moves)
            {
                var next = XiangqiRules.ApplyMove(board, m);
                double val = AlphaBeta(next, depth - 1, alpha, beta, true, opp, aiSide, timer, deadlineMs);
                if (val < best) best = val;
                if (best < beta) beta = best;
                if (alpha >= beta) break;
            }
            return best;
        }
    }

    private static Move? PickOpeningBookMove(Piece?[,] board, Side aiSide, IReadOnlyList<string>? historyNotations)
    {
        if (historyNotations is null || historyNotations.Count > 3) return null;
        string key = string.Join(' ', historyNotations);
        if (!OpeningBook.TryGetValue(key, out var candidates) || candidates.Length == 0)
            return null;

        var legal = XiangqiRules.GetLegalMoves(board, aiSide);
        var matching = new List<Move>();
        foreach (var m in legal)
        {
            string note = XiangqiRules.ToNotation(board, m);
            if (candidates.Contains(note)) matching.Add(m);
        }
        if (matching.Count == 0) return null;
        return matching[Random.Shared.Next(matching.Count)];
    }

    public static Move? ChooseBestMove(
        Piece?[,] board,
        Side aiSide,
        int level,
        IReadOnlyList<string>? historyNotations = null,
        IReadOnlyList<string>? recentPositions = null)
    {
        var moves = XiangqiRules.GetLegalMoves(board, aiSide);
        if (moves.Count == 0) return null;

        int tierNum = Math.Clamp(level, 1, 9);
        var tier = AiTiers[tierNum];

        if (tier.UseBook)
        {
            var bookMove = PickOpeningBookMove(board, aiSide, historyNotations);
            if (bookMove is not null) return bookMove;
        }

        var posCounts = new Dictionary<string, int>();
        if (recentPositions is not null)
        {
            foreach (var k in recentPositions)
                posCounts[k] = posCounts.GetValueOrDefault(k) + 1;
        }

        var timer = Stopwatch.StartNew();
        long deadlineMs = tier.TimeMs;
        var opp = aiSide == Side.Red ? Side.Black : Side.Red;

        OrderMoves(board, moves);
        Move globalBestMove = moves[0];

        for (int depth = 1; depth <= tier.Depth; depth++)
        {
            if (depth > 2 && timer.ElapsedMilliseconds > deadlineMs) break;

            double bestScore = -Inf;
            var bestMoves = new List<Move>();
            bool aborted = false;

            foreach (var m in moves)
            {
                if (depth > 2 && timer.ElapsedMilliseconds > deadlineMs)
                {
                    aborted = true;
                    break;
                }

                var next = XiangqiRules.ApplyMove(board, m);
                double score = AlphaBeta(next, depth - 1, -Inf, Inf, false, opp, aiSide, timer, deadlineMs);
                if (XiangqiRules.IsInCheck(next, opp)) score += 20;

                string nextKey = BoardKey(next, opp);
                int seen = posCounts.GetValueOrDefault(nextKey);
                if (seen >= 2) score -= 900;
                else if (seen == 1) score -= 280;

                if (tier.Noise > 0)
                    score += (Random.Shared.NextDouble() - 0.5) * tier.Noise;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMoves.Clear();
                    bestMoves.Add(m);
                }
                else if (Math.Abs(score - bestScore) < 1e-9)
                {
                    bestMoves.Add(m);
                }
            }

            if (!aborted && bestMoves.Count > 0)
            {
                globalBestMove = bestMoves[Random.Shared.Next(bestMoves.Count)];
                int idx = moves.IndexOf(globalBestMove);
                if (idx > 0)
                {
                    moves.RemoveAt(idx);
                    moves.Insert(0, globalBestMove);
                }
            }
        }

        return globalBestMove;
    }

    public static Task<Move?> ChooseBestMoveAsync(
        Piece?[,] board,
        Side aiSide,
        int level,
        IReadOnlyList<string>? historyNotations = null,
        IReadOnlyList<string>? recentPositions = null)
    {
        var snapshot = XiangqiRules.CloneBoard(board);
        return Task.Run(() => ChooseBestMove(snapshot, aiSide, level, historyNotations, recentPositions));
    }

    public static MoveQualityResult EvaluateMoveQuality(
        Piece?[,] boardBefore,
        Move actualMove,
        Side playerSide,
        IReadOnlyList<string>? historyNotations = null)
    {
        var moves = XiangqiRules.GetLegalMoves(boardBefore, playerSide);
        if (moves.Count == 0) return new MoveQualityResult(0, null);

        if (historyNotations is not null && historyNotations.Count <= 3)
        {
            string key = string.Join(' ', historyNotations);
            if (OpeningBook.TryGetValue(key, out var book))
            {
                string actualNote = XiangqiRules.ToNotation(boardBefore, actualMove);
                if (book.Contains(actualNote))
                    return new MoveQualityResult(0, actualMove);
            }
        }

        var opp = playerSide == Side.Red ? Side.Black : Side.Red;
        OrderMoves(boardBefore, moves);
        var timer = Stopwatch.StartNew();

        double bestScore = -Inf;
        Move bestMove = moves[0];
        foreach (var m in moves)
        {
            var next = XiangqiRules.ApplyMove(boardBefore, m);
            double score = AlphaBeta(next, 2, -Inf, Inf, false, opp, playerSide, timer, 90);
            if (score > bestScore)
            {
                bestScore = score;
                bestMove = m;
            }
        }

        var actualNext = XiangqiRules.ApplyMove(boardBefore, actualMove);
        double actualScore = AlphaBeta(actualNext, 2, -Inf, Inf, false, opp, playerSide, null, 0);
        return new MoveQualityResult(Math.Max(0, bestScore - actualScore), bestMove);
    }
}
