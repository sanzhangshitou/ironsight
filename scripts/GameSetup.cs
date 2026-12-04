using Godot;

// 主菜单 → 游戏场景的跨场景传参。
// 场景切换会销毁节点，所以用静态字段承接，不塞进节点树。
public static class GameSetup
{
    public static string PlayerName { get; set; } = "Player";
}
