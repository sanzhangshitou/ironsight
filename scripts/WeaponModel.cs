using Godot;

// 程序化步枪模型：主菜单展示台与游戏内第一人称枪模共用。
// 枪口朝 -Z，全部由基础几何体拼装，不依赖外部美术资源。
public static class WeaponModel
{
    public static Node3D Create()
    {
        var root = new Node3D { Name = "WeaponModel" };

        var metal = UiTheme.Mat(UiTheme.Steel, 0.35f, 0.85f);
        var polymer = UiTheme.Mat(UiTheme.Polymer, 0.75f, 0.1f);
        var accent = UiTheme.Glow(UiTheme.Accent, 2.2f);

        // 机匣
        root.AddChild(Box(new Vector3(0.09f, 0.13f, 0.52f), Vector3.Zero, metal));
        // 护木
        root.AddChild(Box(new Vector3(0.075f, 0.095f, 0.34f), new Vector3(0f, 0.005f, -0.42f), polymer));
        // 枪管
        root.AddChild(Cylinder(0.022f, 0.46f, new Vector3(0f, 0.015f, -0.72f), metal));
        // 消焰器
        root.AddChild(Cylinder(0.032f, 0.09f, new Vector3(0f, 0.015f, -0.96f), polymer));
        // 枪托
        root.AddChild(Box(new Vector3(0.07f, 0.12f, 0.32f), new Vector3(0f, -0.015f, 0.42f), polymer));
        // 握把
        root.AddChild(Box(new Vector3(0.06f, 0.18f, 0.08f), new Vector3(0f, -0.14f, 0.13f), polymer,
            new Vector3(18f, 0f, 0f)));
        // 弹匣
        root.AddChild(Box(new Vector3(0.055f, 0.2f, 0.1f), new Vector3(0f, -0.16f, -0.08f), metal,
            new Vector3(-10f, 0f, 0f)));
        // 瞄具
        root.AddChild(Box(new Vector3(0.05f, 0.06f, 0.16f), new Vector3(0f, 0.1f, 0.04f), metal));
        root.AddChild(Box(new Vector3(0.02f, 0.03f, 0.02f), new Vector3(0f, 0.15f, 0.04f), accent));
        // 侧面强调条
        root.AddChild(Box(new Vector3(0.094f, 0.018f, 0.4f), new Vector3(0f, 0.03f, -0.06f), accent));

        return root;
    }

    private static MeshInstance3D Box(Vector3 size, Vector3 position, Material material, Vector3? rotationDegrees = null)
    {
        var mesh = new BoxMesh { Size = size };
        return Build(mesh, position, material, rotationDegrees);
    }

    private static MeshInstance3D Cylinder(float radius, float height, Vector3 position, Material material)
    {
        var mesh = new CylinderMesh
        {
            TopRadius = radius,
            BottomRadius = radius,
            Height = height,
            RadialSegments = 16
        };
        // 圆柱默认沿 Y 轴，转 90° 让它沿 Z 轴成为枪管
        return Build(mesh, position, material, new Vector3(90f, 0f, 0f));
    }

    private static MeshInstance3D Build(Mesh mesh, Vector3 position, Material material, Vector3? rotationDegrees)
    {
        var instance = new MeshInstance3D
        {
            Mesh = mesh,
            MaterialOverride = material,
            Position = position
        };
        if (rotationDegrees.HasValue)
        {
            instance.RotationDegrees = rotationDegrees.Value;
        }

        return instance;
    }
}
