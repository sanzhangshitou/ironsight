using Godot;
using System.Collections.Generic;

// 第一人称玩家：移动、视角、跳跃、射击。
// 射击分两步：先对场景做射线检测拿到遮挡距离，再对飞碟做射线-球解析求交，
// 取最近的命中；计分统一由 Game 记账。
public partial class Player : CharacterBody3D
{
    private const float WalkSpeed = 6.0f;
    private const float JumpVelocity = 5.2f;
    private const float Gravity = 14.0f;
    private const float MouseSensitivity = 0.0024f;
    private const float FireInterval = 0.16f;
    private const float FireRange = 120f;
    private const float MaxPitch = 1.45f;

    /// <summary>枪模静止位置；后坐力在此基础上沿 Z 轴回弹。</summary>
    private static readonly Vector3 GunRest = new(0.2f, -0.19f, -0.42f);

    private Node3D _head = null!;
    private Camera3D _camera = null!;
    private Node3D _gun = null!;
    private float _pitch;
    private float _fireCooldown;
    private float _recoil;

    /// <summary>是否允许操作（暂停 / 结算时置 false）。</summary>
    public bool Active { get; set; } = true;

    /// <summary>当前在飞的飞碟，由 Game 注入。</summary>
    public List<Disc> Discs { get; set; } = new();

    /// <summary>开火回调：参数为本次是否击落飞碟。</summary>
    public System.Action<bool>? Fired;

    public override void _Ready()
    {
        var shape = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.4f, Height = 1.8f } };
        shape.Position = new Vector3(0f, 0.9f, 0f);
        AddChild(shape);

        _head = new Node3D { Position = new Vector3(0f, 1.6f, 0f) };
        AddChild(_head);

        _camera = new Camera3D { Fov = 75f, Current = true };
        _head.AddChild(_camera);

        _gun = WeaponModel.Create();
        _gun.Scale = new Vector3(0.5f, 0.5f, 0.5f);
        _gun.Position = GunRest;
        _camera.AddChild(_gun);

        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Active)
        {
            return;
        }

        if (@event is InputEventMouseMotion motion)
        {
            RotateY(-motion.Relative.X * MouseSensitivity);
            _pitch = Mathf.Clamp(_pitch - motion.Relative.Y * MouseSensitivity, -MaxPitch, MaxPitch);
            _head.Rotation = new Vector3(_pitch, 0f, 0f);
        }
        else if (@event is InputEventMouseButton button && button.ButtonIndex == MouseButton.Left && button.Pressed)
        {
            Shoot();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Active)
        {
            Velocity = Vector3.Zero;
            return;
        }

        var d = (float)delta;

        if (!IsOnFloor())
        {
            Velocity = new Vector3(Velocity.X, Velocity.Y - Gravity * d, Velocity.Z);
        }
        else if (Input.IsActionJustPressed("jump"))
        {
            Velocity = new Vector3(Velocity.X, JumpVelocity, Velocity.Z);
        }

        var input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        var direction = (Transform.Basis * new Vector3(input.X, 0f, input.Y)).Normalized();
        Velocity = new Vector3(direction.X * WalkSpeed, Velocity.Y, direction.Z * WalkSpeed);

        MoveAndSlide();

        // 后坐力回弹
        _recoil = Mathf.MoveToward(_recoil, 0f, d * 0.6f);
        _gun.Position = GunRest + new Vector3(0f, 0f, _recoil);
        _fireCooldown -= d;
    }

    /// <summary>重开一局时回到出生点。</summary>
    public void ResetPlayer(Vector3 position)
    {
        Position = position;
        Velocity = Vector3.Zero;
        _pitch = 0f;
        Rotation = Vector3.Zero;
        _head.Rotation = Vector3.Zero;
    }

    private void Shoot()
    {
        if (_fireCooldown > 0f)
        {
            return;
        }

        _fireCooldown = FireInterval;
        _recoil = 0.06f;

        var from = _camera.GlobalPosition;
        var dir = -_camera.GlobalTransform.Basis.Z;

        // 场景遮挡距离：飞碟在掩体/墙后面时打不到
        var query = PhysicsRayQueryParameters3D.Create(from, from + dir * FireRange);
        query.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        var nearest = hit.Count > 0 ? from.DistanceTo(hit["position"].AsVector3()) : FireRange;

        Disc? target = null;
        foreach (var disc in Discs)
        {
            if (!IsInstanceValid(disc) || !disc.IsAlive)
            {
                continue;
            }

            var t = RaySphere(from, dir, disc.GlobalPosition, Disc.Radius);
            if (t >= 0f && t < nearest)
            {
                nearest = t;
                target = disc;
            }
        }

        if (target != null && target.TakeHit())
        {
            Fired?.Invoke(true);
            return;
        }

        Fired?.Invoke(false);
    }

    /// <summary>
    /// 射线与球求交，返回最近交点距离；未相交返回 -1。
    /// </summary>
    /// <param name="origin">射线起点</param>
    /// <param name="dir">单位方向向量</param>
    /// <param name="center">球心</param>
    /// <param name="radius">球半径</param>
    private static float RaySphere(Vector3 origin, Vector3 dir, Vector3 center, float radius)
    {
        var oc = center - origin;
        var tca = oc.Dot(dir);
        var d2 = oc.LengthSquared() - tca * tca;
        var r2 = radius * radius;
        if (d2 > r2)
        {
            return -1f;
        }

        var thc = Mathf.Sqrt(r2 - d2);
        var t = tca - thc;
        if (t < 0f)
        {
            // 起点落在球内，取远侧交点
            t = tca + thc;
        }

        return t < 0f ? -1f : t;
    }
}
