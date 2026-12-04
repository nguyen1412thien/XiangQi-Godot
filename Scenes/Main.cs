using System.Linq;
using ChineseChess.Core;
using Godot;

namespace ChineseChess;

public partial class Main : MarginContainer
{
    private LocalGame game = new();
    private int? replayPly;
    private bool overlayDismissed;
    private bool showMoves = true;
    private bool showChat = true;
    private ClassicBoard board = null!;
    private Label status = null!;
    private Label opening = null!;
    private ItemList moves = null!;
    private Label count = null!;
    private Label replayStatus = null!;
    private Button play = null!;
    private Timer replayTimer = null!;
    private PanelContainer overlay = null!;
    private Label resultText = null!;
    private Button resign = null!;
    private Font font = new SystemFont { FontNames = ["Helvetica Neue", "Arial"] };

    private int CurrentPly => replayPly ?? game.History.Count;

    public override void _Ready()
    {
        var theme = new Theme { DefaultFont = font, DefaultFontSize = 14 };
        theme.SetColor("font_color", "Label", new Color("#f0ebe1"));
        theme.SetStylebox("panel", "PanelContainer", Surface("#22201c", 12, 12));
        theme.SetStylebox("normal", "Button", Surface("#2c2924", 8, 7));
        theme.SetStylebox("hover", "Button", Surface("#3d3830", 8, 7));
        theme.SetStylebox("pressed", "Button", Surface("#5c4630", 8, 7));
        theme.SetStylebox("disabled", "Button", Surface("#22201c", 8, 7));
        Theme = theme;

        var shell = new VBoxContainer();
        shell.AddThemeConstantOverride("separation", 12);
        AddChild(shell);

        var header = new VBoxContainer();
        shell.AddChild(header);
        var title = new HBoxContainer();
        var titleText = new Label { Text = "Cờ Tướng" };
        titleText.AddThemeFontSizeOverride("font_size", 24);
        title.AddChild(titleText);
        var badge = new Label { Text = "Luyện Tập & Phân Tích" };
        badge.AddThemeColorOverride("font_color", new Color("#fbbf24"));
        title.AddChild(badge);
        header.AddChild(title);
        var subtitle = new Label { Text = "Đánh với máy hoặc chơi cùng bạn bè qua phòng riêng" };
        subtitle.AddThemeColorOverride("font_color", new Color("#a69e8e"));
        header.AddChild(subtitle);

        var toolbar = new HBoxContainer();
        toolbar.AddChild(new Label { Text = "2 người chơi" });
        var newGame = ButtonFor("Ván mới", NewGame);
        newGame.AddThemeStyleboxOverride("normal", Surface("#d97706", 6, 7));
        newGame.AddThemeStyleboxOverride("hover", Surface("#f59e0b", 6, 7));
        toolbar.AddChild(newGame);
        resign = ButtonFor("Đầu hàng", () =>
        {
            StopReplay();
            game.Resign();
            replayPly = null;
            overlayDismissed = false;
            Refresh();
        });
        toolbar.AddChild(resign);
        shell.AddChild(toolbar);
        shell.AddChild(new HSeparator());

        var workspace = new SplitContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        shell.AddChild(workspace);
        var tablePanel = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        var table = new VBoxContainer();
        tablePanel.AddChild(table);
        workspace.AddChild(tablePanel);

        var banner = new PanelContainer();
        banner.AddThemeStyleboxOverride("panel", Surface("#2c2924", 8, 10));
        var bannerRow = new HBoxContainer();
        banner.CustomMinimumSize = new Vector2(0, 78);
        bannerRow.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        status = new Label
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        opening = new Label { TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        opening.AddThemeColorOverride("font_color", new Color("#fbbf24"));
        banner.AddChild(bannerRow);
        bannerRow.AddChild(status);
        bannerRow.AddChild(opening);
        table.AddChild(banner);

        var boardArea = new Control { SizeFlagsVertical = SizeFlags.ExpandFill };
        table.AddChild(boardArea);
        board = new ClassicBoard { Name = "ClassicBoard" };
        boardArea.AddChild(board);
        board.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        board.MoveRequested += MovePiece;
        board.Impact += UpdateOverlay;

        overlay = new PanelContainer { Visible = false };
        var overlayCenter = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        boardArea.AddChild(overlayCenter);
        overlayCenter.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        overlayCenter.AddChild(overlay);
        var result = new VBoxContainer();
        overlay.AddChild(result);
        resultText = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        result.AddChild(resultText);
        result.AddChild(ButtonFor("Ván mới", NewGame));
        result.AddChild(ButtonFor("Đóng", () =>
        {
            overlayDismissed = true;
            UpdateOverlay();
        }));

        var sidePanels = new VSplitContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        workspace.AddChild(sidePanels);
        var chatPanel = BuildChatPanel();
        sidePanels.AddChild(chatPanel);
        var movesPanel = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        var log = new VBoxContainer();
        movesPanel.AddChild(log);
        sidePanels.AddChild(movesPanel);
        toolbar.AddChild(ButtonFor("Chat", () =>
        {
            showChat = !showChat;
            chatPanel.Visible = showChat;
            sidePanels.Visible = showChat || showMoves;
        }));
        toolbar.AddChild(ButtonFor("Biên bản", () =>
        {
            showMoves = !showMoves;
            movesPanel.Visible = showMoves;
            sidePanels.Visible = showChat || showMoves;
        }));

        var logHeader = new HBoxContainer();
        log.AddChild(logHeader);
        logHeader.AddChild(new Label { Text = "Biên bản ván đấu", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        count = new Label();
        logHeader.AddChild(count);

        var replay = new FlowContainer();
        replay.AddChild(ButtonFor("⏮", () => Seek(0), "Về nước đầu"));
        replay.AddChild(ButtonFor("◀", () => Seek(CurrentPly - 1), "Lùi 1 nước"));
        play = ButtonFor("▶ Phát lại", ToggleReplay, "Tự động phát lại / Tạm dừng");
        replay.AddChild(play);
        replay.AddChild(ButtonFor("▶", () => Seek(CurrentPly + 1, true), "Tiến 1 nước"));
        replay.AddChild(ButtonFor("⏭", () => Seek(game.History.Count), "Về hiện tại"));
        replayStatus = new Label();
        replay.AddChild(replayStatus);
        log.AddChild(replay);

        moves = new ItemList { Name = "MoveList", SizeFlagsVertical = SizeFlags.ExpandFill };
        moves.ItemSelected += index => Seek((int)index + 1);
        log.AddChild(moves);

        replayTimer = new Timer { WaitTime = 1.2 };
        replayTimer.Timeout += AdvanceReplay;
        AddChild(replayTimer);
        void Reflow()
        {
            bool narrow = Size.X <= 720;
            if (workspace.Vertical != narrow)
                workspace.Vertical = narrow;
            badge.Visible = !narrow;
            opening.Visible = Size.X > 500;
            subtitle.Visible = !narrow;
            banner.CustomMinimumSize = new Vector2(0, narrow ? 38 : 78);
            sidePanels.SizeFlagsStretchRatio = narrow ? 0.6f : 1;
        }
        Resized += Reflow;
        Reflow();
        Refresh();
    }

    private static PanelContainer BuildChatPanel()
    {
        var panel = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.5f };
        var layout = new VBoxContainer();
        layout.AddThemeConstantOverride("separation", 8);
        panel.AddChild(layout);
        var title = new Label { Text = "Chat Huấn Luyện Viên" };
        title.AddThemeFontSizeOverride("font_size", 16);
        layout.AddChild(title);

        var messages = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        messages.AddThemeStyleboxOverride("panel", Surface("#2c2924", 8, 10));
        layout.AddChild(messages);
        var welcome = new RichTextLabel
        {
            BbcodeEnabled = true,
            Text = "Chào bạn! Bạn cứ đánh cờ ở giữa, có thể hỏi mình bất cứ lúc nào " +
                """(ví dụ: [b]"Gợi ý nước đi", "Đánh giá thế cờ"[/b], hoặc hỏi về các thế """ +
                "[b]Pháo đầu, Bình phong mã...[/b]).",
        };
        messages.AddChild(welcome);
        return panel;
    }

    private static StyleBoxFlat Surface(string color, int radius, int padding)
    {
        var style = new StyleBoxFlat { BgColor = new Color(color), BorderColor = new Color("#3d3830") };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(radius);
        foreach (var side in new[] { Side.Left, Side.Right, Side.Top, Side.Bottom })
            style.SetContentMargin(side, padding);
        return style;
    }

    private static Button ButtonFor(string title, System.Action action, string tooltip = "")
    {
        var button = new Button { Text = title, TooltipText = tooltip };
        button.Pressed += action;
        return button;
    }

    private void NewGame()
    {
        StopReplay();
        game = new LocalGame();
        replayPly = null;
        overlayDismissed = false;
        Refresh();
    }

    private void MovePiece(Move move, bool dragged)
    {
        if (replayPly is not null || !game.TryMove(move))
            return;
        Refresh(dragged ? null : game.History[^1]);
    }

    private void Seek(int ply, bool animate = false)
    {
        StopReplay();
        SetPly(ply, animate);
    }

    private void SetPly(int ply, bool animate)
    {
        int clamped = Mathf.Clamp(ply, 0, game.History.Count);
        replayPly = clamped >= game.History.Count ? null : clamped;
        Refresh(animate && clamped > 0 ? game.History[clamped - 1] : null);
    }

    private void ToggleReplay()
    {
        if (!replayTimer.IsStopped())
        {
            StopReplay();
            return;
        }
        if (game.History.Count == 0)
            return;

        overlayDismissed = true;
        if (replayPly is null)
            SetPly(0, false);
        replayTimer.Start();
        play.Text = "⏸ Tạm dừng";
        AdvanceReplay();
    }

    private void AdvanceReplay()
    {
        if (CurrentPly >= game.History.Count)
        {
            StopReplay();
            return;
        }
        SetPly(CurrentPly + 1, true);
    }

    private void StopReplay()
    {
        replayTimer.Stop();
        play.Text = "▶ Phát lại";
    }

    private void Refresh(MoveRecord? animated = null)
    {
        int ply = CurrentPly;
        char liveSide = game.Turn;
        char viewSide = ply % 2 == 0 ? 'r' : 'b';
        var position = game.Snapshot(ply);
        bool live = replayPly is null;
        board.Present(position, viewSide, ply > 0 ? game.History[ply - 1].Move : null,
            live && !game.GameOver, false, animated);

        string side = liveSide == 'r' ? "Đỏ (Người chơi 1)" : "Đen (Người chơi 2)";
        string check = Rules.InCheck(game.Snapshot(), liveSide) ? " — ĐANG BỊ CHIẾU!" : "";
        status.Text = game.GameOver
            ? game.IsDraw
                ? $"Kết thúc — Hòa cờ ({EndReasonName(game.EndReason)})"
                : $"Kết thúc — {SideName(game.Winner!.Value)} thắng ({EndReasonName(game.EndReason)})"
            : $"Lượt {side}{check}";
        opening.Text = "Khai cuộc: " + Rules.DetectOpening(game.History.Select(entry => entry.Notation).ToArray());
        resign.Disabled = game.GameOver;
        count.Text = $"{game.History.Count} nước";
        replayStatus.Text = live ? "Live" : $"{ply}/{game.History.Count}";
        play.Disabled = game.History.Count == 0;
        moves.Clear();
        for (int i = 0; i < game.History.Count; i++)
        {
            var entry = game.History[i];
            moves.AddItem($"{i / 2 + 1}. {SideName(entry.Side)}   {game.DisplayNotationAt(i)}");
        }
        if (ply > 0)
        {
            moves.Select(ply - 1);
            moves.EnsureCurrentIsVisible();
        }

        if (animated is null)
            UpdateOverlay();
        else
            overlay.Hide();
    }

    private void UpdateOverlay()
    {
        overlay.Visible = game.GameOver && replayPly is null && !overlayDismissed;
        if (overlay.Visible)
            resultText.Text = game.IsDraw ? "HÒA CỜ!" : $"{SideName(game.Winner!.Value)} thắng!";
    }

    private static string SideName(char side) => side == 'r' ? "Đỏ" : "Đen";

    private static string EndReasonName(string? reason) => reason switch
    {
        "checkmate" => "chiếu bí",
        "stalemate" => "hết nước đi hợp lệ",
        "perpetual-check-or-chase" => "chiếu/đuổi lặp liên tục",
        "repetition-draw" => "lặp lại thế cờ",
        "resign" => "đối phương đầu hàng",
        _ => "kết thúc",
    };
}
