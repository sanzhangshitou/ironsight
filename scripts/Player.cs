using Godot;
using System.Collections.Generic;

// 第一人称玩家：移动、视角、跳跃、射击。
// 射击走射线检测，命中结果通过回调交给 Game 记账。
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

    /// <summary>开火回调：参数依次为是否命中、是否爆头、得分。</summary>
    public System.Action<bool, bool, int>? Fired;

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
        var to = from + (-_camera.GlobalTransform.Basis.Z) * FireRange;

        var query = PhysicsRayQueryParameters3D.Create(from, to);
        query.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);

        if (hit.Count == 0)
        {
            Fired?.Invoke(false, false, 0);
            return;
        }

        var point = hit["position"].AsVector3();
        if (hit["collider"].AsGodotObject() is Target target && target.TakeHit(point, out var headshot, out var score))
        {
            Fired?.Invoke(true, headshot, score);
            return;
        }

        Fired?.Invoke(false, false, 0);
    }
}
