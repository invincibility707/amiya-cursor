# Q弹大肥兔 · 阿米娅（Amiya Cursor）

基于原生 Windows **C# (.NET 10 Windows) + Direct3D 11 HLSL GPU 有向距离场（SDF）** 构建的超轻量级 3D 卡通桌面宠物鼠标指针，深度参考开源项目 [`brocketdesign/cat-cursor`](https://github.com/brocketdesign/cat-cursor) 架构，零外部 NuGet 依赖，可编译发布为单一绿色便携文件 `AmiyaCursor.exe`。

**[下载 Windows 绿色单文件版 (v1.0.0)](https://github.com/invincibility707/amiya-cursor/releases/latest/download/AmiyaCursor.exe)** · Windows 10 / 11 (x64)，需 [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)

![Amiya Cursor Studio 界面预览](docs/preview-studio.png)

## 预览效果

| 四视角与双皮肤 / 叼物实拍 | 中键 / 双爪拍扁弹出巨型发光至纯源石 |
| :---: | :---: |
| ![V5 四视图对比](docs/preview-views.png) | ![拍扁弹出至纯源石序列](docs/preview-originium-bonk.png) |

![13 款内置模型 GPU 渲染图集](docs/preview-sheet.png)

## 核心特性

### 1. 独立「大肥兔」角色与双皮肤 / 三叼物
- **双皮肤实时切换**：
  - **罗德岛原皮**：紧贴浑圆梨形大肚的低垂深蓝黑连帽外套、收窄天青蓝内翻领、左袖**暗金罗德岛菱形肩章**与白色条纹标，背面露出圆润兔屁股与毛球尾。
  - **无外套纯肥兔**：采用连续加权平滑法线（Smooth Normal Blending），360° 全向呈现圆润无坑洼的软糯肥兔体态。
- **嘴部三叼物**：
  - **胡萝卜**：带三片翠绿叶的橘红胡萝卜。
  - **至纯源石**：参照 PRTS 官方设定建模的曜石黑多面体晶体 + 金橙晶核 + 发光缺口菱环。
  - **空**：还原真实兔子的**倒 Y (`人`) 抿嘴**、淡奶油色饱满吻颊、细微胡须与双高光大眼。
- **角色隔离与防删保护**：仅「Q弹大肥兔」（及其副本）展示锁定的「大肥兔」角色，其余样式自动隐藏该角色；内置「Q弹大肥兔 · 阿米娅」不可删除，编辑任意外观会自动创建可自由修改和删除的用户副本。

### 2. Q弹物理、互动彩蛋与桌面玩法
- **中键 /「双爪」彩蛋**：触发大肥兔 Q 弹拍扁麻糬效果与漫画冲击星芒，随后头顶弹出**巨型发光至纯源石**与金色光环。
- **大肥兔专属动感物理**：兔子「蹦跳步态」与肥身扑击点击、肚皮/宽袖/叼物次级果冻弹簧晃动；剧烈摇晃触发 2.6 秒**原地定身眩晕**（不可打断），恢复后带尘土烟圈和慌张汗滴全向狂奔追回鼠标。
- **完整保留 13 款内置角色**：首位为「Q弹大肥兔 · 阿米娅」，完整保留午夜黑猫、橘子酱、燕尾服、三花、暹罗、烟灰、狐狸、兔子、小熊、小狗、圣诞猫、自定义图片/Emoji 贴纸。
- **6 种静置玩具 + 3 种桌面抛掷玩具**：支持胡萝卜、至纯源石、毛线球、发条老鼠、逗猫羽毛、毛绒小鱼；右键托盘「扔桌面玩具」可直接扔出胡萝卜 / 至纯源石 / 毛线球在桌面弹跳玩耍。
- **桌面贴心细节**：默认开启阿米娅多台词轮播气泡、天青蓝「罗德岛星芒」点击光标、截屏/录屏自动隐藏（`WDA_EXCLUDEFROMCAPTURE`）、眩晕灵敏度滑条与点击一键录制全局热键。
- **高性能与崩溃保护**：DXBC 着色器磁盘缓存秒启、静置/深睡零冗余 GPU 重绘、多屏不同 DPI 平滑过渡；独立 `--guard` 守护进程确保任何异常退出均在 150ms 内自动还原 Windows 系统鼠标指针。

## 快速开始

### 方式 A：直接下载单文件运行（推荐）
1. 前往 [Releases](https://github.com/invincibility707/amiya-cursor/releases/latest) 下载 `AmiyaCursor.exe`（仅 ~1.5 MB）。
2. 双击运行即可启动 **Amiya Cursor Studio** 并将指针切换为 **Q弹大肥兔 · 阿米娅**。
3. 右键系统托盘图标可快速开关、切换角色、抛掷桌面玩具、调节音效或退出。
4. 默认全局开关热键为 **`Ctrl + Alt + Shift + C`**（可在 Studio「光标」页自由录制修改）。

### 方式 B：从源码构建
环境要求：Windows 10/11 + [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)（支持 `net10.0-windows`）。

双击根目录下的 **[启动桌面端.bat](启动桌面端.bat)**（首次会自动发布并启动）或 **[重新编译.bat](重新编译.bat)**，也可在 PowerShell 中手动执行：

```powershell
# 标准 Release 编译
dotnet build "AmiyaCursor.csproj" -c Release --no-incremental --nologo

# 发布独立绿色单文件 dist\AmiyaCursor.exe
dotnet publish "AmiyaCursor.csproj" -c Release -r win-x64 --no-self-contained `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:DebugSymbols=false -o "dist" --nologo

# 生成 360° 角色与 6 玩具 GPU 图集
Start-Process -Wait -PassThru ".\dist\AmiyaCursor.exe" -ArgumentList "--sheet", "sheet.png"

# 运行离线自动化逻辑测试（125 项）与 Studio UI 角色隔离测试（12 项）
$env:CATCURSOR_DIR = "$env:TEMP\amiya-test"
Start-Process -Wait -PassThru ".\dist\AmiyaCursor.exe" -ArgumentList "--logictest", "$env:TEMP\amiya-test\logic.txt"
Start-Process -Wait -PassThru ".\dist\AmiyaCursor.exe" -ArgumentList "--studiotest", "$env:TEMP\amiya-test\studio.txt"
```

## 项目结构

| 路径 | 说明 |
| :--- | :--- |
| `src/Rig.cs` | 骨骼与大肥兔 3D 胶囊体比例定义 |
| `src/cat.hlsl` | Direct3D 11 HLSL GPU SDF 渲染器（含 `fs` 与 `fsAmiya` 双入口及平滑法线） |
| `src/Pose.cs` | 全部动作状态机（蹦跳步态、扑击、眩晕、拍扁举源石等） |
| `src/Effects.cs` | 拍扁冲击星芒、巨型发光至纯源石、奔跑尘土/汗滴、气泡台词等特效 |
| `src/Follower.cs` | 全向指针追踪、眩晕定身、恢复冲刺与次级果冻弹簧物理 |
| `src/Renderer.cs` | D3D11 离屏渲染管线与 SHA-256 DXBC 磁盘缓存 |
| `src/Overlay.cs` | 分层透明置顶窗口、防截屏隐身、多屏 DPI 与点击星芒 |
| `src/Studio.cs` / `src/Play.cs` | WPF 自定义工坊窗口与角色隔离/防删保护 |
| `src/Style.cs` / `src/Model.cs` | 13 款内置模型预设、双皮肤/三叼物持久化与用户副本管理 |
| `src/Toys.cs` | 6 种静置互动玩具与 3 种桌面抛掷玩具 |
| `src/SelfTest.cs` / `src/Still.cs` | 离线逻辑与 Studio 自动化测试、多视角图集与图标生成 |
| `Languages/` / `Sounds/` | 5 国语言包与内置音效资源（嵌入单文件） |

## 致谢与声明

- 架构与多角色渲染设计参考开源项目 [`brocketdesign/cat-cursor`](https://github.com/brocketdesign/cat-cursor)（灵感源自 [bitan paul (@bitan_builds)](https://x.com/bitan_builds/status/2136065279038029899)）。
- 「Q弹大肥兔 · 阿米娅」与「至纯源石」造型为基于《明日方舟》（Arknights / Hypergryph）角色的爱好者二次创作，仅用于个人学习与交流，非官方作品。
