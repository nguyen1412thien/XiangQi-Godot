namespace ChineseChess.Core;

public readonly record struct Move(int FromR, int FromC, int ToR, int ToC);

public sealed record MoveRecord(Move Move, string Notation, bool InCheck);
