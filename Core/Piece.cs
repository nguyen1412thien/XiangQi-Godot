namespace ChineseChess.Core;

public enum Side
{
    Red,
    Black
}

public enum PieceType
{
    King,
    Advisor,
    Elephant,
    Horse,
    Rook,
    Cannon,
    Pawn
}

public sealed record PieceMetadata(
    string TraditionalChar,
    string SimplifiedChar,
    string VietnameseName,
    char Abbr,
    char FenChar
);

public readonly record struct Piece(Side Side, PieceType Type)
{
    public Side Opponent => Side == Side.Red ? Side.Black : Side.Red;

    public string Code => $"{(Side == Side.Red ? 'r' : 'b')}{Type switch
    {
        PieceType.King => 'K',
        PieceType.Advisor => 'A',
        PieceType.Elephant => 'E',
        PieceType.Horse => 'H',
        PieceType.Rook => 'R',
        PieceType.Cannon => 'C',
        PieceType.Pawn => 'P',
        _ => throw new ArgumentOutOfRangeException()
    }}";

    public PieceMetadata Metadata => GetMetadata(Side, Type);

    public static Piece FromCode(string code)
    {
        if (string.IsNullOrEmpty(code) || code.Length != 2)
            throw new ArgumentException($"Invalid piece code: {code}", nameof(code));

        var side = code[0] switch
        {
            'r' => Side.Red,
            'b' => Side.Black,
            _ => throw new ArgumentException($"Invalid side in code: {code}", nameof(code))
        };

        var type = code[1] switch
        {
            'K' => PieceType.King,
            'A' => PieceType.Advisor,
            'E' => PieceType.Elephant,
            'H' => PieceType.Horse,
            'R' => PieceType.Rook,
            'C' => PieceType.Cannon,
            'P' => PieceType.Pawn,
            _ => throw new ArgumentException($"Invalid piece type in code: {code}", nameof(code))
        };

        return new Piece(side, type);
    }

    public static PieceMetadata GetMetadata(Side side, PieceType type) => (side, type) switch
    {
        (Side.Red, PieceType.King) => new("帥", "帅", "Tướng", 'G', 'K'),
        (Side.Red, PieceType.Advisor) => new("仕", "仕", "Sĩ", 'S', 'A'),
        (Side.Red, PieceType.Elephant) => new("相", "相", "Tượng", 'T', 'B'),
        (Side.Red, PieceType.Horse) => new("傌", "马", "Mã", 'M', 'N'),
        (Side.Red, PieceType.Rook) => new("俥", "车", "Xe", 'X', 'R'),
        (Side.Red, PieceType.Cannon) => new("砲", "炮", "Pháo", 'P', 'C'),
        (Side.Red, PieceType.Pawn) => new("兵", "兵", "Tốt", 'B', 'P'),

        (Side.Black, PieceType.King) => new("將", "将", "Tướng", 'G', 'k'),
        (Side.Black, PieceType.Advisor) => new("士", "士", "Sĩ", 'S', 'a'),
        (Side.Black, PieceType.Elephant) => new("象", "象", "Tượng", 'T', 'b'),
        (Side.Black, PieceType.Horse) => new("馬", "马", "Mã", 'M', 'n'),
        (Side.Black, PieceType.Rook) => new("車", "车", "Xe", 'X', 'r'),
        (Side.Black, PieceType.Cannon) => new("炮", "炮", "Pháo", 'P', 'c'),
        (Side.Black, PieceType.Pawn) => new("卒", "卒", "Tốt", 'B', 'p'),
        _ => throw new ArgumentOutOfRangeException()
    };
}
