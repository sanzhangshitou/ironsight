using Godot;
using System.Collections.Generic;

// 游戏场景（自由射击）：搭建靶场、左右随机发射飞碟、计时计分、暂停与结算。
// 结算后把战绩写入 ScoreStore，回主菜单的计分板可见。
public partial class Game : Node3D
{
    private const string MenuScenePath = "res://scenes/MainMenu.tscn";
    private const string ModeName = "自由射击";

    private const float RoundSeconds = 60f;
    private static readonly Vector3 SpawnPoint = new(0f, 0.1f, 6f);

    // 发射节奏：开局稀疏，随时间加快
    private const float LaunchIntervalStart = 1.6f;
    private const float LaunchIntervalEnd = 0.85f;
    private const float DoubleChance = 0.25f;

    // 飞碟发射参数
    private const float TrapX = 13.4f;
    private const float TrapZMin = -16f;
    private const float TrapZMax = -3f;

    // 计分：每碟基础分 + 连击加成（漏靶清零）
    private const int BaseScore = 100;
    private const int ComboStep = 25;
    private const int ComboCap = 100;

    private Player _player = null!;
    private readonly List<Disc> _discs = new();
    private readonly RandomNumberGenerator _rng = new();
    private float _spawnTimer = 1f;
    private float _timeLeft = RoundSeconds;
    private int _score;
    private int _downed;
    private int _missed;
    private int _shots;
    private int _hits;
    private int _combo;
    private bool _running;
    private bool _paused;

    // HUD
    private Label _timeLabel = null!;
    private Label _scoreLabel = null!;
    private Label _downedLabel = null!;
    private Label _missedLabel = null!;
    private Label _accuracyLabel = null!;
    private Label _comboLabel = null!;
    private Label _toastLabel = null!;
    private float _toastTimer;
    private Control _pauseLayer = null!;
    private Control _resultLayer = null!;
    private Label _resultBody = null!;

    public override void _Ready()
    {
        BuildEnvironment();
        BuildArena();
        BuildPlayer();
        BuildHud();
        StartRound();
    }

    public override void _Process(double delta)
    {
        if (_toastTimer > 0f)
        {
            _toastTimer -= (float)delta;
            if (_toastTimer <= 0f)
            {
                _toastLabel.Visible = false;
            }
        }

        if (!_running || _paused)
        {
            return;
        }

        _timeLeft -= (float)delta;
        if (_timeLeft <= 0f)
        {
            _timeLeft = 0f;
            FinishRound();
            return;
        }

        _timeLabel.Text = $"{_timeLeft:0.0}";
        _timeLabel.AddThemeColorOverride("font_color",
            _timeLeft <= 10f ? UiTheme.Danger : UiTheme.TextMain);

        PruneDiscs();

        _spawnTimer -= (float)delta;
        if (_spawnTimer <= 0f)
        {
            LaunchDiscs();
            _spawnTimer = CurrentInterval();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("pause"))
        {
            if (_running)
            {
                TogglePause();
            }
            else if (_resultLayer.Visible)
            {
                BackToMenu();
            }
        }
    }

    private void BuildEnvironment()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.05f, 0.07f, 0.10f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.55f, 0.6f, 0.7f),
            AmbientLightEnergy = 0.7f,
            FogEnabled = true,
            FogLightColor = new Color(0.06f, 0.08f, 0.11f),
            FogDensity = 0.012f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic
        };
        AddChild(new WorldEnvironment { Environment = env });

        AddChild(new DirectionalLight3D
        {
            LightColor = new Color(1f, 0.95f, 0.86f),
            LightEnergy = 1.1f,
            ShadowEnabled = true,
            RotationDegrees = new Vector3(-52f, -30f, 0f)
        });
    }

    private void BuildArena()
    {
        var floorMat = UiTheme.Mat(new Color(0.20f, 0.21f, 0.23f), 0.9f, 0.05f);
        AddChild(Solid(new Vector3(30f, 1f, 40f), new Vector3(0f, -0.5f, -5f), floorMat));

        var wallMat = UiTheme.Mat(new Color(0.16f, 0.18f, 0.21f), 0.9f, 0.05f);
        AddChild(Solid(new Vector3(30f, 8f, 1f), new Vector3(0f, 4f, -25f), wallMat));
        AddChild(Solid(new Vector3(30f, 8f, 1f), new Vector3(0f, 4f, 15f), wallMat));
        AddChild(Solid(new Vector3(1f, 8f, 40f), new Vector3(-15f, 4f, -5f), wallMat));
        AddChild(Solid(new Vector3(1f, 8f, 40f), new Vector3(15f, 4f, -5f), wallMat));

        // 左右发射台：飞碟从台面后方抛出
        var trapMat = UiTheme.Mat(new Color(0.22f, 0.24f, 0.22f), 0.8f, 0.1f);
        var trapLength = TrapZMax - TrapZMin + 3f;
        var trapCenterZ = (TrapZMax + TrapZMin) / 2f;
        AddChild(Solid(new Vector3(1.4f, 1.2f, trapLength), new Vector3(-TrapX - 0.2f, 0.6f, trapCenterZ), trapMat));
        AddChild(Solid(new Vector3(1.4f, 1.2f, trapLength), new Vector3(TrapX + 0.2f, 0.6f, trapCenterZ), trapMat));

        // 掩体：给射击位提供遮挡，也给画面加结构
        var crateMat = UiTheme.Mat(new Color(0.24f, 0.26f, 0.24f), 0.8f, 0.1f);
        AddChild(Solid(new Vector3(2f, 1.2f, 1f), new Vector3(-4f, 0.6f, 2f), crateMat));
        AddChild(Solid(new Vector3(2f, 1.2f, 1f), new Vector3(4f, 0.6f, 2f), crateMat));
        AddChild(Solid(new Vector3(6f, 1.0f, 1f), new Vector3(0f, 0.5f, -8f), crateMat));
    }

    private void BuildPlayer()
    {
        _player = new Player { Position = SpawnPoint };
        _player.Fired = OnPlayerFired;
        _player.Discs = _discs;
        AddChild(_player);
    }

    private void BuildHud()
    {
        var layer = new CanvasLayer { Layer = 10 };
        AddChild(layer);

        var root = new Control { Theme = UiTheme.BuildTheme() };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
        layer.AddChild(root);

        // 准星
        var cross = new Control();
        cross.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        cross.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(cross);
        cross.AddChild(MakeCrossLine(new Vector2(-12f, -1f), new Vector2(24f, 2f)));
        cross.AddChild(MakeCrossLine(new Vector2(-1f, -12f), new Vector2(2f, 24f)));

        // 顶部信息条
        var top = new HBoxContainer();
        top.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        top.OffsetTop = 18f;
        top.OffsetBottom = 62f;
        top.Alignment = BoxContainer.AlignmentMode.Center;
        top.AddThemeConstantOverride("separation", 32);
        top.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(top);

        _scoreLabel = MakeStatLabel("得分 0");
        top.AddChild(_scoreLabel);
        _timeLabel = MakeStatLabel("60.0");
        _timeLabel.AddThemeFontSizeOverride("font_size", 34);
        top.AddChild(_timeLabel);
        _downedLabel = MakeStatLabel("击落 0");
        top.AddChild(_downedLabel);
        _missedLabel = MakeStatLabel("漏靶 0");
        top.AddChild(_missedLabel);
        _accuracyLabel = MakeStatLabel("命中率 0%");
        top.AddChild(_accuracyLabel);
        _comboLabel = MakeStatLabel("连击 0");
        _comboLabel.AddThemeColorOverride("font_color", UiTheme.Accent);
        top.AddChild(_comboLabel);

        // 模式标签
        var mode = UiTheme.MakeLabel($"模式：{ModeName}", 14, UiTheme.TextMuted);
        mode.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        mode.OffsetLeft = 24f;
        mode.OffsetTop = 22f;
        mode.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(mode);

        _toastLabel = UiTheme.MakeLabel(string.Empty, 22, UiTheme.Accent);
        _toastLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _toastLabel.OffsetTop = 40f;
        _toastLabel.OffsetBottom = 72f;
        _toastLabel.OffsetLeft = -240f;
        _toastLabel.OffsetRight = 240f;
        _toastLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _toastLabel.Visible = false;
        _toastLabel.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(_toastLabel);

        var hint = UiTheme.MakeLabel("Esc 暂停", 14, UiTheme.TextMuted);
        hint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        hint.OffsetLeft = -140f;
        hint.OffsetTop = -36f;
        hint.OffsetRight = -24f;
        hint.OffsetBottom = -16f;
        hint.HorizontalAlignment = HorizontalAlignment.Right;
        hint.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(hint);

        BuildPauseLayer(root);
        BuildResultLayer(root);
    }

    private void BuildPauseLayer(Control root)
    {
        _pauseLayer = BuildModalLayer(root);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _pauseLayer.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(380f, 0f) };
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.PanelBg, UiTheme.Accent, 2, 28f));
        center.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 12);
        panel.AddChild(box);

        var title = UiTheme.MakeLabel("已暂停", 30, UiTheme.TextMain);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        box.AddChild(title);

        var resume = UiTheme.MakeActionButton("继续");
        resume.Pressed += TogglePause;
        box.AddChild(resume);

        var restart = UiTheme.MakeActionButton("重新开始");
        restart.Pressed += () =>
        {
            TogglePause();
            StartRound();
        };
        box.AddChild(restart);

        var quit = UiTheme.MakeActionButton("返回主菜单", true);
        quit.Pressed += BackToMenu;
        box.AddChild(quit);
    }

    private void BuildResultLayer(Control root)
    {
        _resultLayer = BuildModalLayer(root);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _resultLayer.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(460f, 0f) };
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.PanelBg, UiTheme.Accent, 2, 30f));
        center.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 14);
        panel.AddChild(box);

        var title = UiTheme.MakeLabel($"{ModeName}结束", 34, UiTheme.TextMain);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        box.AddChild(title);

        _resultBody = UiTheme.MakeLabel(string.Empty, 20, UiTheme.TextMain);
        _resultBody.HorizontalAlignment = HorizontalAlignment.Center;
        box.AddChild(_resultBody);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        box.AddChild(buttons);

        var again = UiTheme.MakeActionButton("再来一局");
        again.Pressed += StartRound;
        buttons.AddChild(again);

        var menu = UiTheme.MakeActionButton("返回主菜单");
        menu.Pressed += BackToMenu;
        buttons.AddChild(menu);
    }

    private static Control BuildModalLayer(Control root)
    {
        var layer = new ColorRect { Color = new Color(0f, 0f, 0f, 0.6f), Visible = false };
        layer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.MouseFilter = Control.MouseFilterEnum.Stop;
        layer.ProcessMode = Node.ProcessModeEnum.Always;
        root.AddChild(layer);
        return layer;
    }

    private static Label MakeStatLabel(string text)
    {
        var label = UiTheme.MakeLabel(text, 20, UiTheme.TextMain);
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        return label;
    }

    private static ColorRect MakeCrossLine(Vector2 position, Vector2 size)
    {
        return new ColorRect
        {
            Color = new Color(1f, 1f, 1f, 0.85f),
            Position = position,
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    private static StaticBody3D Solid(Vector3 size, Vector3 position, Material material)
    {
        var body = new StaticBody3D { Position = position };
        body.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = material
        });
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        return body;
    }

    /// <summary>清掉已击落 / 已落地的飞碟节点。</summary>
    private void PruneDiscs()
    {
        _discs.RemoveAll(d => !IsInstanceValid(d) || !d.IsAlive);
    }

    /// <summary>发射间隔：随本局进度从慢到快线性收紧。</summary>
    private float CurrentInterval()
    {
        var progress = Mathf.Clamp(1f - _timeLeft / RoundSeconds, 0f, 1f);
        return Mathf.Lerp(LaunchIntervalStart, LaunchIntervalEnd, progress);
    }

    /// <summary>随机选一侧发射，有一定概率同侧连发两碟。</summary>
    private void LaunchDiscs()
    {
        var side = _rng.Randf() < 0.5f ? -1 : 1;
        SpawnDisc(side);
        if (_rng.Randf() < DoubleChance)
        {
            SpawnDisc(side);
        }
    }

    /// <summary>
    /// 生成一枚飞碟。
    /// </summary>
    /// <param name="side">发射侧：-1 左侧，1 右侧</param>
    private void SpawnDisc(int side)
    {
        var disc = new Disc();
        AddChild(disc);
        disc.Launch(
            new Vector3(side * TrapX, _rng.RandfRange(1.5f, 2.1f), _rng.RandfRange(TrapZMin, TrapZMax)),
            new Vector3(-side * _rng.RandfRange(8f, 12f), _rng.RandfRange(6.5f, 8f), _rng.RandfRange(-2f, 2f)));
        disc.Escaped = OnDiscEscaped;
        _discs.Add(disc);
    }

    private void StartRound()
    {
        _timeLeft = RoundSeconds;
        _spawnTimer = 1f;
        _score = 0;
        _downed = 0;
        _missed = 0;
        _shots = 0;
        _hits = 0;
        _combo = 0;
        _running = true;
        _paused = false;

        foreach (var disc in _discs)
        {
            if (IsInstanceValid(disc))
            {
                disc.QueueFree();
            }
        }

        _discs.Clear();

        _pauseLayer.Visible = false;
        _resultLayer.Visible = false;
        _player.Active = true;
        _player.ResetPlayer(SpawnPoint);

        Input.MouseMode = Input.MouseModeEnum.Captured;
        RefreshHud();
        ShowToast($"{GameSetup.PlayerName}，{ModeName}：击落从左右飞出的飞碟", 2.5f, UiTheme.Accent);
    }

    private void FinishRound()
    {
        _running = false;
        _player.Active = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;

        var accuracy = Accuracy;
        ScoreStore.Instance.AddScore(GameSetup.PlayerName, _score, _downed, accuracy);

        _resultBody.Text =
            $"得分  {_score}\n击落  {_downed}\n漏靶  {_missed}\n命中率  {accuracy}%\n历史最高  {ScoreStore.Instance.BestScore}";
        _resultLayer.Visible = true;
        _timeLabel.Text = "0.0";
    }

    private void TogglePause()
    {
        _paused = !_paused;
        _pauseLayer.Visible = _paused;
        _player.Active = !_paused;
        Input.MouseMode = _paused ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;

        // 暂停时冻结在飞的飞碟
        foreach (var disc in _discs)
        {
            if (IsInstanceValid(disc))
            {
                disc.SetProcess(!_paused);
            }
        }
    }

    private void BackToMenu()
    {
        Input.MouseMode = Input.MouseModeEnum.Visible;
        GetTree().ChangeSceneToFile(MenuScenePath);
    }

    private void OnPlayerFired(bool hit)
    {
        _shots++;
        if (!hit)
        {
            RefreshHud();
            return;
        }

        _hits++;
        _downed++;
        _combo++;

        var score = BaseScore + Mathf.Min((_combo - 1) * ComboStep, ComboCap);
        _score += score;
        ShowToast(_combo > 1 ? $"连击 x{_combo}  +{score}" : $"击落 +{score}", 0.7f, UiTheme.Accent);
        RefreshHud();
    }

    /// <summary>飞碟没被击落就落地/出界：记漏靶并清空连击。</summary>
    private void OnDiscEscaped()
    {
        _missed++;
        _combo = 0;
        ShowToast("漏靶", 0.6f, UiTheme.Danger);
        RefreshHud();
    }

    private int Accuracy => _shots == 0 ? 0 : Mathf.RoundToInt(_hits * 100f / _shots);

    private void RefreshHud()
    {
        _scoreLabel.Text = $"得分 {_score}";
        _downedLabel.Text = $"击落 {_downed}";
        _missedLabel.Text = $"漏靶 {_missed}";
        _accuracyLabel.Text = $"命中率 {Accuracy}%";
        _comboLabel.Text = $"连击 {_combo}";
    }

    private void ShowToast(string text, float seconds, Color color)
    {
        _toastLabel.Text = text;
        _toastLabel.AddThemeColorOverride("font_color", color);
        _toastLabel.Visible = true;
        _toastTimer = seconds;
    }
}
