using System.Collections.Generic;
using System.Linq;
using ChineseChess.Core;
using Godot;

namespace ChineseChess;

public partial class ClassicBoard : Control
{
    private static readonly Color Ink = new("#4e3518");
    private static readonly Color CoordinateInk = new("#5c3d19");
    private static readonly Vector2 Canvas = new(540, 600);
    private const float PieceRadius = 25.92f;
    private static readonly Square[] Marks =
    [
        new(2, 1), new(2, 7), new(7, 1), new(7, 7),
        new(3, 0), new(3, 2), new(3, 4), new(3, 6), new(3, 8),
        new(6, 0), new(6, 2), new(6, 4), new(6, 6), new(6, 8),
    ];

    private readonly Dictionary<string, Texture2D> glyphs = new();
    private readonly SystemFont riverFont = new()
    {
        FontNames = ["Kaiti TC", "BiauKaiHK", "STKaiti", "Songti TC"],
        FontWeight = 700,
    };
    private readonly StyleBoxFlat wood = new()
    {
        BgColor = new Color("#e7c083"),
        BorderColor = new Color("#8a5e2c"),
        BorderWidthBottom = 2, BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2,
        CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
        CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
        ShadowColor = new Color(0, 0, 0, 0.45f),
        ShadowSize = 12, ShadowOffset = new Vector2(0, 8),
    };

    private string?[,] position = InitialPosition.Create();
    private Move? lastMove;
    private Square? selected;
    private Square? hovered;
    private Move[] hints = [];
    private Vector2 pressedAt;
    private Vector2 pointer;
    private Square? pressedPiece;
    private int? touchIndex;
    private bool dragging;
    private bool interactive;
    private char turn;
    private bool flipped;
    private MoveRecord? slide;
    private Tween? slideTween;
    private float progress;
    public event System.Action? Impact;

    public event System.Action<Move, bool>? MoveRequested;

    public override void _Ready()
    {
        foreach (char side in "rb")
        foreach (char type in "KAEHRCP")
        {
            string key = $"{side}{type}";
            var source = GD.Load<Texture2D>($"res://assets/calligraphy/{key}.png").GetImage();
            if (source.IsCompressed())
                source.Decompress();
            source.Convert(Image.Format.Rgba8);
            var color = new Color(side == 'r' ? "#b91c1c" : "#1f2937");
            for (int y = 0; y < source.GetHeight(); y++)
            for (int x = 0; x < source.GetWidth(); x++)
            {
                color.A = source.GetPixel(x, y).A;
                source.SetPixel(x, y, color);
            }
            glyphs[key] = ImageTexture.CreateFromImage(source);
        }
        Resized += QueueRedraw;
        MouseExited += () =>
        {
            hovered = null;
            QueueRedraw();
        };
    }

    public void Present(string?[,] board, char sideToMove, Move? previous, bool allowInput, bool flip, MoveRecord? animated = null)
    {
        slideTween?.Kill();
        slideTween = null;
        slide = animated;
        progress = 0;
        if (slide is not null)
        {
            slideTween = CreateTween();
            slideTween.TweenMethod(Callable.From<float>(value =>
            {
                progress = value;
                QueueRedraw();
            }), 0f, 1f, 0.58);
            slideTween.TweenCallback(Callable.From(() =>
            {
                slide = null;
                slideTween = null;
                QueueRedraw();
                Impact?.Invoke();
            }));
        }
        position = board;
        turn = sideToMove;
        lastMove = previous;
        interactive = allowInput;
        flipped = flip;
        pressedPiece = null;
        touchIndex = null;
        dragging = false;
        Select(null);
    }

    private float BoardScale
    {
        get
        {
            var viewport = GetViewportRect().Size;
            float boardWidth = viewport.X >= 1025
                ? Mathf.Min(Size.X, (viewport.Y - 290) * 0.85f)
                : Size.X;
            return Mathf.Max(0.001f, Mathf.Min((boardWidth - 20) / Canvas.X, (Size.Y - 48) / Canvas.Y));
        }
    }
    private Vector2 Origin => (Size - Canvas * BoardScale) / 2;
    private static Vector2 Point(Square square) => new(30 + 60 * square.Column, 30 + 60 * square.Row);
    private Vector2 Project(Square square) => Point(flipped ? Rules.Flip(square) : square);
    private Vector2 ToBoard(Vector2 positionInControl) => (positionInControl - Origin) / BoardScale;

    public override void _Draw()
    {
        var scale = BoardScale;
        var origin = Origin;
        DrawStyleBox(wood, new Rect2(origin - new Vector2(10, 24), Canvas * scale + new Vector2(20, 48)));
        DrawSetTransform(origin, 0, Vector2.One * scale);
        DrawGrid();
        DrawPieces();
        DrawSetTransform(Vector2.Zero);

        for (int column = 0; column < InitialPosition.Columns; column++)
        {
            float x = origin.X + scale * (30 + column * 60);
            string topLabel = (column + 1).ToString();
            string bottomLabel = (InitialPosition.Columns - column).ToString();
            CenterText(new Vector2(x, origin.Y - 6), topLabel,
                ThemeDB.FallbackFont, 12, CoordinateInk);
            CenterText(new Vector2(x, origin.Y + Canvas.Y * scale + 17), bottomLabel,
                ThemeDB.FallbackFont, 12, CoordinateInk);
        }
    }

    private void DrawGrid()
    {
        void Line(float x1, float y1, float x2, float y2, float width = 1.6f) =>
            DrawLine(new Vector2(x1, y1), new Vector2(x2, y2), Ink, width, true);

        for (int row = 0; row < InitialPosition.Rows; row++)
            Line(30, 30 + 60 * row, 510, 30 + 60 * row);
        for (int column = 0; column < InitialPosition.Columns; column++)
        {
            float x = 30 + 60 * column;
            if (column is 0 or 8)
            {
                Line(x, 30, x, 570, 2);
                continue;
            }
            Line(x, 30, x, 270);
            Line(x, 330, x, 570);
        }
        DrawRect(new Rect2(24, 24, 492, 552), Ink, false, 2.5f, true);
        foreach (int y in new[] { 30, 450 })
        {
            Line(210, y, 330, y + 120, 1.5f);
            Line(330, y, 210, y + 120, 1.5f);
        }

        foreach (var square in Marks)
        {
            var center = Point(square);
            foreach (int dx in new[] { -1, 1 })
            {
                if (square.Column + dx is < 0 or > 8)
                    continue;
                foreach (int dy in new[] { -1, 1 })
                {
                    var corner = center + new Vector2(dx * 5, dy * 5);
                    Line(corner.X + dx * 9, corner.Y, corner.X, corner.Y, 1.3f);
                    Line(corner.X, corner.Y, corner.X, corner.Y + dy * 9, 1.3f);
                }
            }
        }

        CenterText(new Vector2(150, 308), "楚 河", riverFont, 24, Ink);
        CenterText(new Vector2(390, 308), "漢 界", riverFont, 24, Ink);
    }

    private void CenterText(Vector2 baseline, string text, Font font, int size, Color color) =>
        DrawString(font, baseline - new Vector2(font.GetStringSize(text, fontSize: size).X / 2, 0),
            text, fontSize: size, modulate: color);

    private void DrawPieces()
    {
        if (lastMove is { } previous)
        {
            var from = Project(previous.From);
            var to = Project(previous.To);
            DrawDashedLine(from, to, new Color(0.15f, 0.39f, 0.92f, 0.65f), 2, 8, true);
            DrawArc(from, 8.64f, 0, Mathf.Tau, 48, new Color("#2563eb"), 2, true);
        }

        bool inCheck = Rules.InCheck(position, turn);
        for (int row = 0; row < InitialPosition.Rows; row++)
        for (int column = 0; column < InitialPosition.Columns; column++)
        {
            var square = new Square(row, column);
            if (position[row, column] is not { } piece || (dragging && pressedPiece == square))
                continue;

            if (slide is { } moving && moving.Move.To == square)
            {
                if (moving.Captured is { } captured)
                    DrawPiece(Project(square), captured, PieceRadius, Colors.Transparent);
                continue;
            }

            bool active = selected == square;
            bool hover = hovered == square;
            Color outline = active ? new Color("#f59e0b") :
                inCheck && piece[0] == turn && piece[1] == 'K' ? new Color("#ef4444") :
                lastMove?.To == square ? new Color("#2563eb") : Colors.Transparent;

            DrawPiece(Project(square) + new Vector2(0, active ? -2.1f : hover ? -1 : 0), piece,
                PieceRadius * (active ? 1.07f : hover ? 1.04f : 1), outline);
        }

        foreach (var hint in hints)
        {
            var center = Project(hint.To);
            if (position[hint.To.Row, hint.To.Column] is null)
            {
                DrawCircle(center, 9.72f, new Color(0.086f, 0.64f, 0.29f, 0.78f), true, -1, true);
                DrawArc(center, 9.72f, 0, Mathf.Tau, 48, new Color("#dcfce7"), 2, true);
                continue;
            }
            DrawCircle(center, 28.08f, new Color(0.86f, 0.15f, 0.15f, 0.16f), true, -1, true);
            for (int dash = 0; dash < 18; dash++)
                DrawArc(center, 28.08f, dash * Mathf.Tau / 18, (dash + 0.58f) * Mathf.Tau / 18,
                    7, new Color("#dc2626"), 2.5f, true);
        }

        if (slide is { } item && position[item.Move.To.Row, item.Move.To.Column] is { } movingPiece)
            DrawSlide(item.Move, movingPiece);

        if (dragging && pressedPiece is { } fromSquare && position[fromSquare.Row, fromSquare.Column] is { } dragged)
        {
            var center = ToBoard(pointer).Clamp(Vector2.Zero, Canvas);
            DrawPiece(center, dragged, PieceRadius * 1.12f, new Color("#f59e0b"));
        }
    }

    private void DrawSlide(Move move, string piece)
    {
        float travel;
        float lift;
        float scale;
        if (progress < 0.22f)
        {
            float t = Curve(progress / 0.22f, 0, 0, 0.58f, 1);
            travel = 0;
            lift = 0.18f * t;
            scale = Mathf.Lerp(1, 1.24f, t);
        }
        else if (progress < 0.82f)
        {
            float t = Curve((progress - 0.22f) / 0.6f, 0.3f, 0.1f, 0.3f, 1);
            travel = t;
            lift = Mathf.Lerp(0.18f, 0.16f, t);
            scale = Mathf.Lerp(1.24f, 1.22f, t);
        }
        else
        {
            float t = Curve((progress - 0.82f) / 0.18f, 0.42f, 0, 1, 1);
            travel = 1;
            lift = Mathf.Lerp(0.16f, 0, t);
            scale = Mathf.Lerp(1.22f, 0.97f, t);
        }

        var center = Project(move.From).Lerp(Project(move.To), travel);
        center.Y -= 2 * PieceRadius * lift;
        DrawPiece(center, piece, PieceRadius * scale, Colors.Transparent);
    }

    private static float Curve(float x, float x1, float y1, float x2, float y2)
    {
        static float Bezier(float t, float a, float b)
        {
            float u = 1 - t;
            return 3 * u * u * t * a + 3 * u * t * t * b + t * t * t;
        }

        float low = 0;
        float high = 1;
        for (int i = 0; i < 16; i++)
        {
            float mid = (low + high) / 2;
            if (Bezier(mid, x1, x2) < x) low = mid;
            else high = mid;
        }
        return Bezier((low + high) / 2, y1, y2);
    }

    private void DrawPiece(Vector2 center, string piece, float radius, Color outline)
    {
        DrawCircle(center + new Vector2(0, 3), radius + 3, new Color(0, 0, 0, 0.18f), true, -1, true);
        if (outline.A > 0)
            DrawCircle(center, radius + 3, outline, true, -1, true);
        DrawCircle(center, radius, new Color("#8c6239"), true, -1, true);
        float rim = 2 / BoardScale;
        DrawCircle(center, radius - rim, new Color("#e5cfa3"), true, -1, true);
        DrawCircle(center, radius - 1.65f * rim, new Color("#fdf3dc"), true, -1, true);
        if (glyphs.TryGetValue(piece, out var texture))
        {
            float half = (radius - rim) * 0.7f;
            DrawTextureRect(texture, new Rect2(center - Vector2.One * half, Vector2.One * half * 2), false);
        }
    }

    private Square? HitTest(Vector2 at)
    {
        var local = ToBoard(at);
        if (!new Rect2(Vector2.Zero, Canvas).HasPoint(local))
            return null;
        var square = new Square((int)(local.Y / 60), (int)(local.X / 60));
        return flipped ? Rules.Flip(square) : square;
    }

    private void Select(Square? square)
    {
        selected = square;
        hints = square is { } from ? Rules.LegalMovesAt(position, from).ToArray() : [];
        QueueRedraw();
    }

    private void Press(Vector2 at)
    {
        if (!interactive)
            return;

        pressedAt = at;
        pressedPiece = null;
        if (HitTest(at) is { } square && position[square.Row, square.Column]?[0] == turn)
            pressedPiece = square;
    }

    private void Motion(Vector2 at)
    {
        pointer = at;
        hovered = HitTest(at);
        if (!dragging && pressedPiece is { } from && pressedAt.DistanceTo(at) > 5)
        {
            dragging = true;
            Select(from);
        }
        QueueRedraw();
    }

    private void Release(Vector2 at)
    {
        if (!interactive)
            return;

        bool wasDragging = dragging;
        dragging = false;
        pressedPiece = null;
        var square = HitTest(at);
        foreach (var hint in hints)
        {
            if (hint.To == square)
            {
                MoveRequested?.Invoke(hint, wasDragging);
                QueueRedraw();
                return;
            }
        }
        if (!wasDragging)
            Select(square is { } to && position[to.Row, to.Column]?[0] == turn && selected != to ? to : null);
        else
            QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse when touchIndex is null && @event.Device != InputEvent.DeviceIdEmulation:
                if (mouse.Pressed) Press(mouse.Position);
                else Release(mouse.Position);
                break;
            case InputEventMouseMotion motion when touchIndex is null && @event.Device != InputEvent.DeviceIdEmulation:
                Motion(motion.Position);
                break;
            case InputEventScreenTouch touch when touch.Pressed && touchIndex is null:
                touchIndex = touch.Index;
                Press(touch.Position);
                break;
            case InputEventScreenTouch touch when touch.Index == touchIndex:
                touchIndex = null;
                if (touch.Canceled)
                {
                    pressedPiece = null;
                    dragging = false;
                    QueueRedraw();
                }
                else
                    Release(touch.Position);
                break;
            case InputEventScreenDrag drag when drag.Index == touchIndex:
                Motion(drag.Position);
                break;
            default:
                return;
        }
        AcceptEvent();
    }
}
