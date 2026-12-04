using Godot;
using System.Collections.Generic;

// 主菜单 3D 背景：程序化搭建的战术训练场，中央展台缓慢旋转展示步枪。
// 只负责画面，不接收输入；界面逻辑在 MainMenu.cs。
public partial class MenuBackdrop : Node3D
{
    private Node3D _pivot = null!;
    private Node3D _weapon = null!;
    private float _time;

    public override void _Ready()
    {
        BuildEnvironment();
        BuildArena();
        BuildDisplay();
        BuildCamera();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        // 展台缓慢自转，镜头小幅左右摆动，营造待机画面感
        _weapon.RotateY((float)delta * 0.45f);
        _weapon.Position = new Vector3(0f, 1.45f + Mathf.Sin(_time * 1.2f) * 0.03f, 0f);
        _pivot.Rotation = new Vector3(0f, Mathf.Sin(_time * 0.25f) * 0.22f, 0f);
    }

    private void BuildEnvironment()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.03f, 0.04f, 0.06f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.42f, 0.48f, 0.58f),
            AmbientLightEnergy = 0.55f,
            FogEnabled = true,
            FogLightColor = new Color(0.05f, 0.07f, 0.10f),
            FogDensity = 0.035f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            GlowEnabled = true,
            GlowIntensity = 0.6f
        };

        AddChild(new WorldEnvironment { Environment = env });

        var sun = new DirectionalLight3D
        {
            LightColor = new Color(0.75f, 0.82f, 1f),
            LightEnergy = 0.7f,
            ShadowEnabled = true,
            RotationDegrees = new Vector3(-48f, -35f, 0f)
        };
        AddChild(sun);
    }

    private void BuildArena()
    {
        var floorMat = UiTheme.Mat(new Color(0.10f, 0.11f, 0.13f), 0.85f, 0.05f);
        AddChild(Solid(new Vector3(40f, 1f, 40f), new Vector3(0f, -0.5f, 0f), floorMat));

        var wallMat = UiTheme.Mat(new Color(0.13f, 0.15f, 0.18f), 0.9f, 0.05f);
        AddChild(Solid(new Vector3(40f, 8f, 1f), new Vector3(0f, 4f, -14f), wallMat));
        AddChild(Solid(new Vector3(1f, 8f, 40f), new Vector3(-14f, 4f, 0f), wallMat));
        AddChild(Solid(new Vector3(1f, 8f, 40f), new Vector3(14f, 4f, 0f), wallMat));

        // 掩体箱：左右错落摆放，给画面加层次
        var crateMat = UiTheme.Mat(new Color(0.20f, 0.22f, 0.20f), 0.8f, 0.1f);
        var crateDark = UiTheme.Mat(new Color(0.14f, 0.16f, 0.18f), 0.8f, 0.1f);
        AddChild(Solid(new Vector3(1.6f, 1.6f, 1.6f), new Vector3(-4.2f, 0.8f, -3.4f), crateMat));
        AddChild(Solid(new Vector3(1.2f, 1.2f, 1.2f), new Vector3(-4.0f, 2.2f, -3.5f), crateDark));
        AddChild(Solid(new Vector3(1.8f, 1.8f, 1.8f), new Vector3(4.4f, 0.9f, -4.0f), crateDark));
        AddChild(Solid(new Vector3(1.4f, 1.0f, 3.2f), new Vector3(4.6f, 0.5f, -1.2f), crateMat));
        AddChild(Solid(new Vector3(2.4f, 2.4f, 2.4f), new Vector3(-6.5f, 1.2f, -7.5f), crateDark));
        AddChild(Solid(new Vector3(2.4f, 2.4f, 2.4f), new Vector3(6.8f, 1.2f, -8.2f), crateMat));
    }

    private void BuildDisplay()
    {
        // 展台：底座 + 发光边环
        AddChild(Solid(new Vector3(1.5f, 0.25f, 1.5f), new Vector3(0f, 0.125f, 0f),
            UiTheme.Mat(new Color(0.12f, 0.13f, 0.15f), 0.5f, 0.6f)));
        // 展台发光边环：四条细边围一圈，不盖住台面
        var rim = UiTheme.Glow(UiTheme.Accent, 1.2f);
        AddChild(Solid(new Vector3(1.56f, 0.04f, 0.05f), new Vector3(0f, 0.27f, 0.78f), rim));
        AddChild(Solid(new Vector3(1.56f, 0.04f, 0.05f), new Vector3(0f, 0.27f, -0.78f), rim));
        AddChild(Solid(new Vector3(0.05f, 0.04f, 1.56f), new Vector3(0.78f, 0.27f, 0f), rim));
        AddChild(Solid(new Vector3(0.05f, 0.04f, 1.56f), new Vector3(-0.78f, 0.27f, 0f), rim));

        _weapon = WeaponModel.Create();
        _weapon.Scale = new Vector3(1.8f, 1.8f, 1.8f);
        _weapon.Position = new Vector3(0f, 1.45f, 0f);
        // 侧身展示：枪身横过来更好看
        _weapon.RotationDegrees = new Vector3(0f, 90f, 8f);
        AddChild(_weapon);

        var keyLight = new OmniLight3D
        {
            LightColor = new Color(1f, 0.88f, 0.66f),
            LightEnergy = 3.6f,
            OmniRange = 8f,
            Position = new Vector3(1.8f, 2.8f, 2.4f)
        };
        AddChild(keyLight);

        var rimLight = new OmniLight3D
        {
            LightColor = new Color(0.35f, 0.6f, 1f),
            LightEnergy = 2.2f,
            OmniRange = 9f,
            Position = new Vector3(-2.6f, 2.2f, -2.4f)
        };
        AddChild(rimLight);
    }

    private void BuildCamera()
    {
        _pivot = new Node3D { Name = "CameraPivot" };
        AddChild(_pivot);

        var camera = new Camera3D
        {
            Fov = 52f,
            Position = new Vector3(-2.4f, 1.9f, 4.6f),
            Current = true
        };
        _pivot.AddChild(camera);
        // 看向展台左侧，让枪落在画面右半区，避开左侧菜单遮罩
        camera.LookAt(new Vector3(-1.6f, 1.3f, 0f), Vector3.Up);
    }

    /// <summary>带碰撞的静态方块：地面、墙、掩体都用它。</summary>
    private static StaticBody3D Solid(Vector3 size, Vector3 position, Material material)
    {
        var body = new StaticBody3D { Position = position };
        var mesh = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = material
        };
        body.AddChild(mesh);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        return body;
    }
}
