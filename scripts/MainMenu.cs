using Godot;

// 主菜单：标题、玩家昵称、开始游戏 / 计分板 / 退出游戏，以及计分板与退出确认弹层。
// 3D 背景由 MenuBackdrop 提供，这里只管 2D 界面与跳转。
public partial class MainMenu : Node3D
{
    private const string GameScenePath = "res://scenes/Game.tscn";

    private LineEdit _nameEdit = null!;
    private Control _scoreboardLayer = null!;
    private VBoxContainer _scoreRows = null!;
    private Label _scoreEmpty = null!;
    private Control _quitLayer = null!;
    private Button _startButton = null!;

    public override void _Ready()
    {
        AddChild(new MenuBackdrop());
        BuildUi();
        RefreshScoreboard();
        _startButton.GrabFocus();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("pause"))
        {
            if (_quitLayer.Visible)
            {
                ShowQuit(false);
            }
            else if (_scoreboardLayer.Visible)
            {
                ShowScoreboard(false);
            }
        }
    }

    private void BuildUi()
    {
        var layer = new CanvasLayer { Layer = 10 };
        AddChild(layer);

        var root = new Control { Theme = UiTheme.BuildTheme() };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
        layer.AddChild(root);

        // 左侧遮罩：横向渐变压暗背景，让菜单文字更清楚，右缘自然过渡不露硬边
        var gradient = new Gradient();
        gradient.SetColor(0, new Color(0f, 0f, 0f, 0.82f));
        gradient.SetColor(1, new Color(0f, 0f, 0f, 0f));
        var shade = new TextureRect
        {
            Texture = new GradientTexture2D
            {
                Gradient = gradient,
                Width = 256,
                Height = 8,
                FillFrom = new Vector2(0f, 0f),
                FillTo = new Vector2(1f, 0f)
            },
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        shade.StretchMode = TextureRect.StretchModeEnum.Scale;
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide);
        shade.OffsetRight = 900f;
        root.AddChild(shade);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide);
        margin.AddThemeConstantOverride("margin_left", 72);
        margin.AddThemeConstantOverride("margin_top", 64);
        margin.AddThemeConstantOverride("margin_bottom", 48);
        margin.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(margin);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 12);
        margin.AddChild(column);

        column.AddChild(UiTheme.MakeLabel("IRON SIGHT", 64, UiTheme.TextMain));
        column.AddChild(UiTheme.MakeLabel("3D 战术射击训练场", 20, UiTheme.Accent));
        column.AddChild(UiTheme.MakeLabel("当前模式：自由射击 · 击落左右飞出的飞碟", 14, UiTheme.TextMuted));

        var gap = new Control { CustomMinimumSize = new Vector2(0f, 28f) };
        column.AddChild(gap);

        column.AddChild(UiTheme.MakeLabel("玩家昵称", 14, UiTheme.TextMuted));
        _nameEdit = new LineEdit
        {
            Text = "Player",
            MaxLength = 12,
            CustomMinimumSize = new Vector2(340f, 40f)
        };
        _nameEdit.AddThemeStyleboxOverride("normal", UiTheme.Box(new Color(0f, 0f, 0f, 0.5f), new Color(1f, 1f, 1f, 0.2f), 1, 10f));
        column.AddChild(_nameEdit);

        var gap2 = new Control { CustomMinimumSize = new Vector2(0f, 16f) };
        column.AddChild(gap2);

        _startButton = UiTheme.MakeMenuButton("开始游戏");
        _startButton.Pressed += OnStartPressed;
        column.AddChild(_startButton);

        var scoreButton = UiTheme.MakeMenuButton("计分板");
        scoreButton.Pressed += () => ShowScoreboard(true);
        column.AddChild(scoreButton);

        var quitButton = UiTheme.MakeMenuButton("退出游戏");
        quitButton.Pressed += () => ShowQuit(true);
        column.AddChild(quitButton);

        var footer = UiTheme.MakeLabel("WASD 移动 · 鼠标瞄准 · 左键射击 · 空格跳跃 · Esc 暂停", 14, UiTheme.TextMuted);
        footer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        footer.OffsetLeft = 72f;
        footer.OffsetTop = -40f;
        footer.OffsetBottom = -16f;
        root.AddChild(footer);

        BuildScoreboardLayer(root);
        BuildQuitLayer(root);
    }

    private void BuildScoreboardLayer(Control root)
    {
        _scoreboardLayer = BuildModalLayer(root);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _scoreboardLayer.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(760f, 460f) };
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.PanelBg, UiTheme.Accent, 2, 28f));
        center.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 12);
        panel.AddChild(box);

        var title = UiTheme.MakeLabel("计分板", 34, UiTheme.TextMain);
        box.AddChild(title);
        box.AddChild(UiTheme.MakeLabel("本机战绩 · 按得分排序 · 仅保留前 10 名", 14, UiTheme.TextMuted));

        box.AddChild(BuildScoreHeader());

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        box.AddChild(scroll);

        var listHolder = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(listHolder);

        _scoreRows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _scoreRows.AddThemeConstantOverride("separation", 6);
        listHolder.AddChild(_scoreRows);

        _scoreEmpty = UiTheme.MakeLabel("暂无战绩，先打一局吧", 18, UiTheme.TextMuted);
        _scoreEmpty.HorizontalAlignment = HorizontalAlignment.Center;
        _scoreEmpty.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _scoreEmpty.VerticalAlignment = VerticalAlignment.Center;
        listHolder.AddChild(_scoreEmpty);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        buttons.AddThemeConstantOverride("separation", 12);
        box.AddChild(buttons);

        var clearButton = UiTheme.MakeActionButton("清空记录", true);
        clearButton.Pressed += OnClearPressed;
        buttons.AddChild(clearButton);

        var closeButton = UiTheme.MakeActionButton("关闭");
        closeButton.Pressed += () => ShowScoreboard(false);
        buttons.AddChild(closeButton);
    }

    private void BuildQuitLayer(Control root)
    {
        _quitLayer = BuildModalLayer(root);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _quitLayer.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(440f, 0f) };
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.PanelBg, UiTheme.Accent, 2, 28f));
        center.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 18);
        panel.AddChild(box);

        box.AddChild(UiTheme.MakeLabel("退出游戏", 28, UiTheme.TextMain));
        box.AddChild(UiTheme.MakeLabel("确定要退出吗？未保存的进度会丢失。", 16, UiTheme.TextMuted));

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        buttons.AddThemeConstantOverride("separation", 12);
        box.AddChild(buttons);

        var cancelButton = UiTheme.MakeActionButton("取消");
        cancelButton.Pressed += () => ShowQuit(false);
        buttons.AddChild(cancelButton);

        var confirmButton = UiTheme.MakeActionButton("确定退出", true);
        confirmButton.Pressed += () => GetTree().Quit();
        buttons.AddChild(confirmButton);
    }

    /// <summary>弹层底座：全屏半透明遮罩，拦截点击防止穿透到下层按钮。</summary>
    private static Control BuildModalLayer(Control root)
    {
        var layer = new ColorRect { Color = new Color(0f, 0f, 0f, 0.6f), Visible = false };
        layer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.MouseFilter = Control.MouseFilterEnum.Stop;
        root.AddChild(layer);
        return layer;
    }

    private static Control BuildScoreHeader()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        foreach (var (text, width) in new[] { ("排名", 60f), ("玩家", 220f), ("得分", 110f), ("击落", 90f), ("命中率", 100f), ("时间", 130f) })
        {
            var label = UiTheme.MakeLabel(text, 14, UiTheme.Accent);
            label.CustomMinimumSize = new Vector2(width, 0f);
            row.AddChild(label);
        }

        return row;
    }

    private static Control BuildScoreRow(int rank, ScoreEntry entry)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.RowBg, new Color(0f, 0f, 0f, 0f), 0, 10f));

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        panel.AddChild(row);

        var color = rank == 1 ? UiTheme.Accent : UiTheme.TextMain;
        var cells = new[]
        {
            (rank.ToString(), 60f),
            (entry.Player, 220f),
            (entry.Score.ToString(), 110f),
            (entry.Downed.ToString(), 90f),
            ($"{entry.Accuracy}%", 100f),
            (entry.Date, 130f)
        };
        foreach (var (text, width) in cells)
        {
            var label = UiTheme.MakeLabel(text, 17, color);
            label.CustomMinimumSize = new Vector2(width, 0f);
            label.ClipText = true;
            row.AddChild(label);
        }

        return panel;
    }

    /// <summary>按仓库数据重绘排行榜行。</summary>
    private void RefreshScoreboard()
    {
        foreach (var child in _scoreRows.GetChildren())
        {
            child.QueueFree();
        }

        var entries = ScoreStore.Instance.Entries;
        _scoreEmpty.Visible = entries.Count == 0;
        for (var i = 0; i < entries.Count; i++)
        {
            _scoreRows.AddChild(BuildScoreRow(i + 1, entries[i]));
        }
    }

    private void ShowScoreboard(bool visible)
    {
        if (visible)
        {
            RefreshScoreboard();
        }

        _scoreboardLayer.Visible = visible;
        if (visible)
        {
            _startButton.ReleaseFocus();
        }
    }

    private void ShowQuit(bool visible)
    {
        _quitLayer.Visible = visible;
    }

    private void OnClearPressed()
    {
        ScoreStore.Instance.Clear();
        RefreshScoreboard();
    }

    private void OnStartPressed()
    {
        var player = _nameEdit.Text.Trim();
        if (string.IsNullOrEmpty(player))
        {
            player = "Player";
        }

        GameSetup.PlayerName = player;
        GetTree().ChangeSceneToFile(GameScenePath);
    }
}
