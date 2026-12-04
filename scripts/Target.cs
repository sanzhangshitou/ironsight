using Godot;

// 靶子：被击中后倒下，一段时间后重新立起。
// 只负责表现与命中判定，计分统一由 Game 记账。
public partial class Target : StaticBody3D
{
    private const float RespawnDelay = 1.1f;

    /// <summary>靶板中心高度与总高，用于爆头判定。</summary>
    private const float PlateCenterY = 1.25f;
    private const float PlateHeight = 1.7f;

    /// <summary>靶板局部高度超过该值算爆头：高于玩家平视高度，需抬枪才打得到。</summary>
    private const float HeadshotLineY = 1.82f;

    private Node3D _visual = null!;
    private CollisionShape3D _shape = null!;
    private float _respawnTimer;
    private bool _down;
    private Vector3 _home;

    public override void _Ready()
    {
        _home = Position;

        _shape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.8f, PlateHeight, 0.2f) } };
        _shape.Position = new Vector3(0f, PlateCenterY, 0f);
        AddChild(_shape);

        _visual = new Node3D();
        AddChild(_visual);

        // 立柱
        _visual.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.1f, 0.5f, 0.1f) },
            MaterialOverride = UiTheme.Mat(UiTheme.Polymer, 0.8f, 0.1f),
            Position = new Vector3(0f, 0.25f, 0f)
        });

        // 靶板
        _visual.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.8f, PlateHeight, 0.12f) },
            MaterialOverride = UiTheme.Mat(new Color(0.82f, 0.24f, 0.2f), 0.6f, 0.05f),
            Position = new Vector3(0f, PlateCenterY, 0f)
        });

        // 头部区：与爆头判定线对齐，抬枪打到这块算爆头
        _visual.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.34f, 0.24f, 0.14f) },
            MaterialOverride = UiTheme.Glow(UiTheme.Accent, 1.4f),
            Position = new Vector3(0f, HeadshotLineY + 0.14f, 0f)
        });
    }

    public override void _Process(double delta)
    {
        if (!_down)
        {
            return;
        }

        _respawnTimer -= (float)delta;
        if (_respawnTimer <= 0f)
        {
            Rise();
        }
    }

    /// <summary>
    /// 被射线命中时调用。
    /// </summary>
    /// <param name="hitPoint">世界坐标命中点</param>
    /// <param name="headshot">是否爆头</param>
    /// <param name="score">本次得分</param>
    /// <returns>是否有效命中（已倒下的靶子返回 false）</returns>
    public bool TakeHit(Vector3 hitPoint, out bool headshot, out int score)
    {
        headshot = false;
        score = 0;
        if (_down)
        {
            return false;
        }

        headshot = ToLocal(hitPoint).Y > HeadshotLineY;
        score = headshot ? 150 : 100;

        _down = true;
        _respawnTimer = RespawnDelay;
        _shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);

        var tween = CreateTween();
        tween.TweenProperty(_visual, "rotation_degrees:x", -88f, 0.18f);
        return true;
    }

    private void Rise()
    {
        _down = false;
        _shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);

        var tween = CreateTween();
        tween.TweenProperty(_visual, "rotation_degrees:x", 0f, 0.2f);
    }

    /// <summary>重开一局时把所有靶子恢复原位。</summary>
    public void ResetTarget()
    {
        _down = false;
        _respawnTimer = 0f;
        _visual.RotationDegrees = Vector3.Zero;
        _shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
        Position = _home;
    }
}
