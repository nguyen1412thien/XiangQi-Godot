namespace ChineseChess.Core;

public static class InitialPosition
{
    public const int Rows = 10;
    public const int Columns = 9;

    public static string?[,] Create() => new string?[Rows, Columns]
    {
        { "bR", "bH", "bE", "bA", "bK", "bA", "bE", "bH", "bR" },
        { null, null, null, null, null, null, null, null, null },
        { null, "bC", null, null, null, null, null, "bC", null },
        { "bP", null, "bP", null, "bP", null, "bP", null, "bP" },
        { null, null, null, null, null, null, null, null, null },
        { null, null, null, null, null, null, null, null, null },
        { "rP", null, "rP", null, "rP", null, "rP", null, "rP" },
        { null, "rC", null, null, null, null, null, "rC", null },
        { null, null, null, null, null, null, null, null, null },
        { "rR", "rH", "rE", "rA", "rK", "rA", "rE", "rH", "rR" },
    };
}
