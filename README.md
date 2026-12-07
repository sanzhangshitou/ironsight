# Iron Sight

Godot 4.7 + C# 的 3D 战术射击主界面与飞碟射击 Demo。

主界面是 3D 场景（训练场 + 展台旋转步枪）叠 2D 菜单，提供 **开始游戏 / 计分板 / 退出游戏**；
开始游戏进入 **自由射击** 模式：飞碟从左右发射台随机抛出，沿抛物线横穿靶场，在空中击落得分，
60 秒后结算战绩写回计分板。
模型全部由基础几何体程序化生成，不依赖外部美术资源，未使用任何第三方 IP 素材。

![主界面](docs/screenshots/menu.png)

| 计分板 | 自由射击 |
| --- | --- |
| ![计分板](docs/screenshots/board.png) | ![自由射击](docs/screenshots/game.png) |

## 环境要求

| 项 | 版本 |
| --- | --- |
| Godot | 4.7.2 **mono 版**（必须带 .NET 支持） |
| .NET SDK | 8.0 及以上（实测 11.0.100） |
| 渲染器 | Forward+ |

## 快速开始

用 Godot 编辑器打开 `project.godot`，按 F5 运行（主场景 `res://scenes/MainMenu.tscn`）。

命令行：

```bash
GODOT="/d/Programs/godot/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe"

# 主菜单
"$GODOT" --path D:/workspace/godot/ironsight

# 直接进自由射击
"$GODOT" --path D:/workspace/godot/ironsight res://scenes/Game.tscn

# 只编译 C#
dotnet build IronSight.csproj
```

## 操作

| 按键 | 作用 |
| --- | --- |
| W A S D / 方向键 | 移动 |
| 鼠标 | 瞄准 |
| 鼠标左键 | 射击 |
| 空格 | 跳跃 |
| Esc | 暂停 / 关闭弹层 |

主菜单支持纯键盘：方向键选按钮，回车确认。

## 功能

**主界面**

- 3D 背景：训练场 + 展台，步枪缓慢自转，镜头小幅摆动
- 昵称输入（最多 12 字符），结算时写入计分板
- 当前模式提示：自由射击
- 计分板：排名 / 玩家 / 得分 / 击落 / 命中率 / 时间，按得分降序保留前 10 名，可清空记录
- 退出游戏二次确认

**自由射击（飞碟）**

- 飞碟从左右发射台随机一侧抛出，初速度、仰角、纵深都随机，沿抛物线飞行约 2.5 秒后落地
- 发射节奏开局约 1.6 秒一发，随时间收紧到约 0.85 秒；有 25% 概率同侧连发两碟
- 每碟 **100** 分，连续击落有连击加成（每级 +25，单碟加成上限 +100）；漏靶清空连击
- 打空只记开枪数、不影响连击；命中率按"击落数 / 开枪数"计算
- 顶部 HUD：得分 / 倒计时 / 击落 / 漏靶 / 命中率 / 连击（最后 10 秒倒计时变红）
- 结算面板显示得分、击落、漏靶、命中率与历史最高分
- 暂停菜单：继续 / 重新开始 / 返回主菜单（暂停时在飞的飞碟一并冻结）

## 工程结构

```
ironsight/
├── project.godot          # 工程配置：主场景、Autoload、输入映射
├── IronSight.csproj       # C# 工程（Godot.NET.Sdk 4.7.2 / net8.0）
├── icon.svg
├── scenes/
│   ├── MainMenu.tscn      # 主菜单（根节点 + MainMenu.cs）
│   └── Game.tscn          # 自由射击（根节点 + Game.cs）
├── scripts/
│   ├── UiTheme.cs         # 颜色、中文字体、样式盒、3D 材质工厂
│   ├── WeaponModel.cs     # 程序化步枪模型（展示台与第一人称枪模共用）
│   ├── ScoreStore.cs      # 计分板数据与持久化（Autoload）
│   ├── GameSetup.cs       # 主菜单 → 游戏的昵称传参
│   ├── MenuBackdrop.cs    # 主菜单 3D 场景与待机动画
│   ├── MainMenu.cs        # 主菜单界面、计分板面板、退出确认
│   ├── Game.cs            # 自由射击：飞碟发射、计时计分、暂停与结算
│   ├── Player.cs          # 第一人称移动 / 视角 / 射击判定
│   └── Disc.cs            # 飞碟：抛物线飞行、击落碎裂、落地漏靶
├── docs/
│   ├── README.md          # 设计说明：脚本职责、数据流、验证记录
│   ├── project-spec.json  # 工程自检规格（含 1 条带理由的抑制规则）
│   └── screenshots/       # 验证截图（.gdignore，不进导入管线）
├── .gitignore
├── .gitattributes
└── .editorconfig
```

节点树全部在脚本 `_Ready` 里构建，`.tscn` 只保留根节点 + 脚本：不会有手写场景文件的坑，
代价是编辑器里看不到节点树，改布局要动 C# 代码。

## 仓库约定

| 文件 | 作用 |
| --- | --- |
| `.gitignore` | 忽略 `.godot/` 引擎缓存、Mono/IDE 本地文件、构建产物；末尾列出**必须入库**的文件 |
| `.gitattributes` | 文本统一 LF，`*.cs` 用 C# diff，图片/音频/二进制禁行尾转换 |
| `.editorconfig` | C# 4 空格 + Allman 花括号；`.tscn/.tres/.godot` 等交给 Godot 的 TAB 缩进 |
| `docs/project-spec.json` | 工程自检规格；含 1 条抑制规则（docs 截图不参与导入配对检查） |

必须入库、不要忽略：`project.godot`、`*.csproj`、`*.uid`（Godot 4.4+ 脚本 UID）、
`*.import`（资源导入设置）。丢了 `.uid` 会导致脚本引用错乱，丢了 `.import` 会按默认设置重新导入。

`docs/` 下的 `.gdignore` 让 Godot 跳过整个目录，文档截图不会被当成游戏贴图导入，
所以这些 PNG 没有也不该有 `.import` 文件——自检脚本不认 `.gdignore`，会为此报 1 条错误，
已在规格里用带理由的窄规则抑制；加 `--no-ignore` 可随时复核。

## 验证

| 项 | 方式 | 结果 |
| --- | --- | --- |
| C# 编译 | `dotnet build IronSight.csproj` | 0 警告 0 错误 |
| 资源导入 | `--headless --import` | 无报错 |
| 主菜单运行 | `--headless --quit-after 120` | 无报错 |
| 自由射击运行 | `--headless res://scenes/Game.tscn --quit-after 180` | 无报错 |
| 玩法逻辑 | 临时探针脚本 20 项断言（已删除） | 全部通过 |
| 工程结构 | `check_godot_project.py --spec docs/project-spec.json` | 0 错误（3 条建议类警告） |
| 画面 | OpenGL 渲染截图人工核对 | 见 `docs/screenshots/` |

复跑结构自检（需 Python 3，无需安装 Godot）：

```bash
python <技能包>/scripts/check_godot_project.py D:/workspace/godot/ironsight \
  --spec D:/workspace/godot/ironsight/docs/project-spec.json
```

详细断言清单与数据流见 [docs/README.md](docs/README.md)。

## 已知限制

- 中文依赖系统字体（Microsoft YaHei / SimHei / Noto Sans CJK），换机器缺字体会回退
- 计分板是本机单机存档（`user://ironsight_scores.json`），没有联机排行
- 只有飞碟一种目标，没有敌人 AI 和武器切换；飞碟只沿抛物线横穿，不会主动攻击
- 无音效与粒子特效
