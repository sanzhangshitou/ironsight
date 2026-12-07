using Godot;

// 飞碟：从左右发射房随机抛出，沿抛物线横穿靶场，被击落后碎裂消失。
// 命中判定由 Player 用射线-球解析计算（飞碟速度快，不依赖物理帧同步），
// 这里只负责飞行、表现与存活状态。
public partial class Disc : Node3D
{
    /// <summary>命中判定半径：比模型略大，手感更宽容。</summary>
    public const float Radius = 0.6f;

    private const float Gravity = 6.0f;
    private const float GroundY = 0.15f;
    private const float BoundX = 14.5f;
    private const float BoundY = 14f;

    private Node3D _visual = null!;

    /// <summary>当前速度（世界坐标）。</summary>
    public Vector3 Velocity { get; private set; }

    /// <summary>是否仍在飞行中；被击落或落地后置 false。</summary>
    public bool IsAlive { get; private set; }

    /// <summary>未被击落就落地/出界时回调，Game 据此记漏靶。</summary>
    public System.Action? Escaped;

    public override void _Ready()
    {
        _visual = new Node3D();
        AddChild(_visual);

        // 碟身：扁圆柱，橙色微自发光，暗背景下好辨认
        _visual.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh
            {
                TopRadius = 0.44f,
                BottomRadius = 0.5f,
                Height = 0.1f,
                RadialSegments = 20
            },
            MaterialOverride = UiTheme.Glow(new Color(1f, 0.46f, 0.12f), 1.1f)
        });

        // 碟心：深色圆片，给碟身一点层次
        _visual.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh
            {
                TopRadius = 0.2f,
                BottomRadius = 0.2f,
                Height = 0.12f,
                RadialSegments = 16
            },
            MaterialOverride = UiTheme.Mat(UiTheme.Polymer, 0.7f, 0.1f)
        });
    }

    /// <summary>
    /// 设定出生位置与初速度，开始飞行。
    /// </summary>
    /// <param name="position">发射点世界坐标</param>
    /// <param name="velocity">初速度（世界坐标）</param>
    public void Launch(Vector3 position, Vector3 velocity)
    {
        Position = position;
        Velocity = velocity;
        IsAlive = true;
    }

    public override void _Process(double delta)
    {
        if (!IsAlive)
        {
            return;
        }

        var d = (float)delta;
        Velocity = new Vector3(Velocity.X, Velocity.Y - Gravity * d, Velocity.Z);
        Position += Velocity * d;

        // 自旋 + 碟面随飞行方向轻微倾斜
        _visual.RotateY(d * 7f);
        _visual.Rotation = new Vector3(Mathf.Clamp(Velocity.Z * 0.06f, -0.4f, 0.4f), _visual.Rotation.Y, 0f);

        if (Position.Y <= GroundY || Mathf.Abs(Position.X) >= BoundX || Position.Y >= BoundY)
        {
            IsAlive = false;
            Escaped?.Invoke();
            QueueFree();
        }
    }

    /// <summary>
    /// 被射线命中时调用。
    /// </summary>
    /// <returns>是否有效命中（已落地/已碎裂返回 false）</returns>
    public bool TakeHit()
    {
        if (!IsAlive)
        {
            return false;
        }

        IsAlive = false;

        // 碎裂表现：瞬间放大后消失
        var tween = CreateTween();
        tween.TweenProperty(_visual, "scale", Vector3.One * 2.4f, 0.1f);
        tween.TweenCallback(Callable.From(QueueFree));
        return true;
    }
}
