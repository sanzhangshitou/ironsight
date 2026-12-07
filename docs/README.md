# 设计说明

主文档在 [根目录 README](../README.md)：运行方式、操作、功能、仓库约定都在那边。
这里只放实现细节：脚本职责、节点装配方式、数据流与验证记录。

## 一、脚本职责

| 文件 | 职责 |
| --- | --- |
| `UiTheme.cs` | 颜色、中文字体（`SystemFont`）、样式盒、3D 材质工厂；所有观感常量集中在这里 |
| `WeaponModel.cs` | 程序化步枪模型，枪口朝 -Z；主菜单展台与第一人称枪模共用 |
| `ScoreStore.cs` | Autoload；计分板内存列表 + JSON 持久化（`user://ironsight_scores.json`），排序与截断 |
| `GameSetup.cs` | 主菜单 → 靶场的昵称传参；场景切换会销毁节点，所以用静态字段承接 |
| `MenuBackdrop.cs` | 主菜单 3D 场景：环境、地面墙掩体、展台、灯光、镜头摆动 |
| `MainMenu.cs` | 主菜单界面、计分板面板、退出确认、场景跳转 |
| `Game.cs` | 自由射击：靶场搭建、飞碟随机发射、计时计分、连击与漏靶、HUD、暂停与结算 |
| `Player.cs` | 第一人称移动 / 视角 / 跳跃 / 射击判定（场景遮挡射线 + 飞碟射线-球求交） |
| `Disc.cs` | 飞碟：抛物线飞行、击落碎裂、落地/出界回调漏靶 |

## 二、装配方式

```mermaid
graph TD
    A[project.godot<br/>主场景 MainMenu] --> B[scenes/MainMenu.tscn]
    A --> C[scenes/Game.tscn]
    A --> D[scripts/ScoreStore.cs<br/>Autoload]
    B --> E[MainMenu.cs]
    E --> F[MenuBackdrop.cs<br/>3D 背景]
    C --> G[Game.cs]
    G --> H[Player.cs]
    G --> I[Disc.cs]
    F --> J[WeaponModel.cs]
    H --> J
    E --> K[UiTheme.cs]
    G --> K
    I --> K
    G --> L[GameSetup.cs<br/>跨场景传参]
```

`.tscn` 里只有根节点 + 脚本，其余节点（3D 几何体、Control 布局）都在 `_Ready` 里用代码建，
所以编辑器里看不到节点树，改布局要动 C# 代码。

## 三、数据流

```mermaid
sequenceDiagram
    participant G as Game
    participant P as Player
    participant D as Disc
    participant S as ScoreStore
    G->>D: 定时发射（随机侧 / 随机初速）
    D->>D: 抛物线飞行
    P->>D: 开火 → 射线-球求交 → TakeHit()
    D-->>P: 是否有效击落
    P->>G: Fired(hit)
    G->>G: 记开枪数；命中则击落数 +1、连击 +1、算分
    D->>G: 落地/出界 → Escaped()
    G->>G: 漏靶 +1、连击清零
    G->>S: 时间到 → AddScore(昵称, 得分, 击落, 命中率)
    S->>S: 排序、截断前 10、写 JSON
```

设计要点：

- 计分只在 `Game` 一处记账，`Disc` 与 `Player` 不各自加分，避免重复计分
- 飞碟速度快，命中判定用射线-球解析求交（`Player.RaySphere`），不依赖物理帧同步；
  先对场景做一次射线拿到遮挡距离，飞碟在掩体/墙后面时打不到
- 判定半径（0.6）比模型（0.5）略大，20 米外的小目标手感更宽容
- 连击只在漏靶时清零，打空不打断连击；单碟得分 = 100 + min((连击-1)×25, 100)
- 发射节奏随本局进度线性收紧（1.6s → 0.85s），25% 概率同侧连发两碟
- 暂停时逐个 `SetProcess(false)` 冻结在飞的飞碟；重开时先清场再重置计数
- 存档字段 `kills` 改名为 `downed`，读取时对旧存档做兼容回退

## 四、验证记录

环境：Godot 4.7.2.stable.mono + .NET SDK 11.0.100，Godot.NET.Sdk 4.7.2。

| 项 | 方式 | 结果 |
| --- | --- | --- |
| C# 编译 | `dotnet build IronSight.csproj` | 0 警告 0 错误 |
| 资源导入 | `--headless --import` | 无报错 |
| 主菜单运行 | `--headless --quit-after 120` | 无报错 |
| 靶场运行 | `--headless res://scenes/Game.tscn --quit-after 180` | 无报错 |
| 玩法逻辑 | 临时探针脚本（已删除） | 20 项断言全部通过 |
| 工程结构 | `check_godot_project.py --spec docs/project-spec.json` | 0 错误 |
| 画面 | OpenGL 渲染截图人工核对 | `screenshots/` |

玩法逻辑断言覆盖：自动发射、发射侧随机性（200 次采样左右比例）、发射间隔由慢到快、
左右发射方向、抛物线轨迹（峰值高度）、落地记漏靶、漏靶清空连击、连续 6 碟的连击计分与加成上限、
击落数与命中数、打空只记开枪数、命中率、结算写入计分板、旧存档 `kills` 字段兼容。

结构自检脚本会提示"缺少 assets / resources / addons 目录"——本工程全部程序化建模，
没有外部资源与插件，属预期；保留为警告是为了日后真加美术资源时仍有提示。

## 五、自检规格与抑制规则

`docs/project-spec.json` 由脚本的 `--init-spec` 生成后人工确认，必需目录为 `docs / scenes / scripts`。

其中有 1 条抑制规则：

| 检查项 | 路径 | 理由 |
| --- | --- | --- |
| `importPairing` | `docs/screenshots/*.png` | `docs/` 带 `.gdignore`，文档截图刻意不进 Godot 导入管线，不应有 `.import` 元数据；检查器不识别 `.gdignore` 才误报 |

规则粒度限定在 `docs/screenshots/*.png` 一个目录、只作用于 `importPairing` 一项。
复核方式（会重新报出这 3 条）：

```bash
python <技能包>/scripts/check_godot_project.py D:/workspace/godot/ironsight \
  --spec D:/workspace/godot/ironsight/docs/project-spec.json --only importPairing --no-ignore
```

若截图改为游戏内资源：删掉这条规则，删掉 `docs/.gdignore`，让编辑器重新导入即可。

## 六、C# 踩坑记录

| 现象 | 处理 |
| --- | --- |
| `Environment` / `FileAccess` 与 System 命名空间冲突（CS0104） | 写全 `Godot.Environment`、`Godot.FileAccess` |
| `GetWorld3d` 不存在 | 方法名是 `GetWorld3D()` |
| 射线 `Exclude` 不接受 `Rid[]` | 用 `Godot.Collections.Array<Rid>` |
| 对象初始化器里嵌套枚举报 CS0176（如 `TextureRect.StretchModeEnum`） | 构造后单独赋值 |
| `Tween.TweenCallback(QueueFree)` 报 CS1503 | 方法组需包成 `Callable.From(QueueFree)` |
