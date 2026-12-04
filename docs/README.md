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
| `Game.cs` | 靶场搭建、靶子生成、计时计分、HUD、暂停与结算 |
| `Player.cs` | 第一人称移动 / 视角 / 跳跃 / 射击射线 |
| `Target.cs` | 靶子表现与命中判定（倒下、重新立起、爆头判定） |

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
    G --> I[Target.cs]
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
    participant P as Player
    participant T as Target
    participant G as Game
    participant S as ScoreStore
    P->>T: 射线命中 → TakeHit(point, out headshot, out score)
    T-->>P: 命中结果
    P->>G: Fired(hit, headshot, score)
    G->>G: 记开枪数、命中数、击杀、得分，刷新 HUD
    G->>S: 时间到 → AddScore(昵称, 得分, 击杀, 命中率)
    S->>S: 排序、截断前 10、写 JSON
```

设计要点：

- 计分只在 `Game` 一处记账，`Target` 与 `Player` 不各自加分，避免重复计分
- `Target.TakeHit` 用 `out` 参数回传爆头与得分，倒下的靶子返回 `false`，调用方不必重复判空
- 爆头判定线（局部 Y > 1.82）高于玩家平视高度（约 1.6~1.7），必须抬枪才打得到头部区
- 碰撞体关闭用 `SetDeferred`，避免在物理回调里直接改碰撞状态

## 四、验证记录

环境：Godot 4.7.2.stable.mono + .NET SDK 11.0.100，Godot.NET.Sdk 4.7.2。

| 项 | 方式 | 结果 |
| --- | --- | --- |
| C# 编译 | `dotnet build IronSight.csproj` | 0 警告 0 错误 |
| 资源导入 | `--headless --import` | 无报错 |
| 主菜单运行 | `--headless --quit-after 120` | 无报错 |
| 靶场运行 | `--headless res://scenes/Game.tscn --quit-after 180` | 无报错 |
| 玩法逻辑 | 临时探针脚本（已删除） | 14 项断言全部通过 |
| 工程结构 | `check_godot_project.py --spec docs/project-spec.json` | 0 错误 |
| 画面 | OpenGL 渲染截图人工核对 | `screenshots/` |

玩法逻辑断言覆盖：靶子数量、躯干命中 100 分、爆头 150 分、倒下不重复计分、重新立起、
未命中只记开枪数、命中率计算、结算写入计分板、历史最高分、排行榜降序与截断、JSON 落盘。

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
