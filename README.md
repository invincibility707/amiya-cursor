# Q弹大肥兔 · 阿米娅（Amiya Cursor V6）

基于原生 Windows **C# (.NET 10 Windows) + Direct3D 11 HLSL GPU 有向距离场（SDF）** 构建的超轻量级 3D 卡通桌面宠物鼠标指针，参考开源项目 [`brocketdesign/cat-cursor`](https://github.com/brocketdesign/cat-cursor) 架构深度打造，零外部 NuGet 依赖，支持独立绿色单文件运行与 GitHub Actions 双版本自动发布。

- **[前往 Releases 下载最新版（轻量版 1.6MB / 免环境自包含版）](https://github.com/invincibility707/amiya-cursor/releases/latest)** · Windows 10 / 11 (x64)

![Amiya Cursor Studio 界面预览](docs/preview-studio.png)

## 预览效果

![嘴部五叼物 GPU SDF 实拍对比：胡萝卜 / 至纯源石 / PRTS 合成玉 / 120ml 理智浓缩液 / 空嘴](docs/preview-v6-mouth5.png)

![中键三款 3D 巨型掉落物（至纯源石 / 合成玉 / 120ml 理智浓缩液）与光标语义状态徽章](docs/preview-v6-row14.png)

| 3D 合成玉 & 120ml 理智浓缩液玩耍序列 | 四视角双皮肤对比 |
| :---: | :---: |
| ![3D 合成玉与理智液玩具实拍](docs/preview-v6-toys.png) | ![V5 四视图对比](docs/preview-views.png) |

![V6 完整 16 行 GPU Direct3D 11 渲染图集](docs/preview-sheet.png)

## 核心特性（V6）

- **15 态全系统光标接管 + 语义反遮挡 & 微动作**：
  - **三档接管模式**：`全状态罗德岛主题`（默认，覆盖全部 15 个 Windows `OCR_*` 光标槽位，统一为天青蓝 `#4FC4EE` 矢量主题光标并精准对齐 Hotspot）、`全状态极简`（15 态统一极简标记 + 头侧迷你语义徽章）、`仅替换箭头`（经典模式）。
  - **光标语义微动作 & 反遮挡**：悬停超链接竖耳前倾、禁止态摇头冒 `×` 徽章、帮助态歪头冒 `?`、缩放态微蹲支撑、等待态头顶旋转源石加载环；进入打字隐身、文本输入（`IBEAM`）、十字准星（`CROSS`）、应用自绘画笔或菜单避让时自动缩身并半透明避让，同时**冻结待机计时**（不触发坐下、唱歌、睡觉或追踢玩具，手动调低全局不透明度滑块则不受影响）。
- **「Q弹大肥兔 · 阿米娅」360° 精修模型 + 双皮肤 + 嘴部五叼物**：
  - **双皮肤切换**：`罗德岛原皮`（圆滚滚梨形大肚、贴合低垂外套、收窄天青翻领、左袖白色条纹 + 暗金菱形罗德岛肩章）与 `无外套纯肥兔`（连续平滑 SDF 法线 360° 光滑无坑洼背部，滚轮翻滚时加入 3D 头部深度裁剪杜绝眼睛穿模）。
  - **嘴部五叼物**：`胡萝卜`（带 3 片翠绿叶）、`至纯源石`（1:1 PRTS 非对称多面体黑边赛璐璐原石 + 内部黑棱线 + 视差炽金条纹晶核 + 发光破缺菱环 + 冰白三角高光切面）、`合成玉`（45° 削角红宝石晶柱 + 炭黑外框与 4 根金属电极柱 + 左下白双菱标）、`理智浓缩液`（炭黑缺口防护盒 + 42° 发光熔金玻璃安瓿瓶 + 医疗星与 `120ml` 标贴）、`空`（真实兔兔倒 Y `人` 字嘟嘟嘴、奶白嘴套、细腻胡须与双高光黑豆眼）。
  - **角色隔离与防删保护**：内置「Q弹大肥兔」锁定大肥兔角色且不可删除（编辑任意属性自动派生可删除的用户副本），其余 12 款内置动物保持纯净独立。
- **PRTS 30 面厚实黑边 3D 至纯源石 + 8 款同屏多玩具互撞 + 灵动待机唱歌/睡觉**：
  - **至纯源石 30 面厚实黑边重构**：静置玩具、桌面抛掷玩具、中键巨型彩蛋、嘴部叼物与缩略图全面升级为 **30 面饱满厚实（纵深≈宽度 95%）全实黑线 PRTS 非对称多面体晶石**，彻底去白边与扁平感，与 **合成玉（Orundum）**、**应急理智浓缩液 120ml（Sanity Potion）** 保持高识别度 3D 质感。
  - **8 款桌面抛掷玩具同屏共存 + 随机频次追踢 + 灵动待机轮换**：右键托盘可独立开关全部 8 种桌面玩具（每种最多 1 个、可同屏共存并具柔和弹性碰撞反弹，支持右键单个收起或一键收起全部）；待机时改为**随机间隔（约 5~18 秒）兴起追踢 1~2 下**后平静小跑回鼠标旁歇息，并自然穿插 **坐下 / 伸懒腰 / 纯视觉静音唱歌（摇头晃耳 + 飘浮音符 ♪ ♫ ♬，Studio 同步新增「唱歌」预览按钮） / 约 25~42 秒趴睡打盹**；眩晕恢复或追玩具返程途中移动/点击鼠标均保持 360° 限速狂奔并 Q 弹急停回到鼠标旁，绝不瞬移。
  - **中键彩蛋可自选掉落物**：按下中键先 Q 弹压扁冒金色冲击星芒，随后头顶弹出巨型发光 3D 掉落物，支持在 Studio 自由选择「至纯源石 / 合成玉 / 理智浓缩液 / 随机抽取」。
  - **鼠标侧键互动**：X1（后退键）触发摸头呼噜冒爱心，X2（前进键）触发语音与多台词轮播气泡。
- **自定义 `.wav` 语音导入**：
  - 在 Studio「贴纸」页支持导入任意 16-bit PCM `.wav`（≤ 5 MB，自动校验并持久化至用户目录）作为角色专属语音，缺失或损坏时无感回退内置音效，支持一键恢复默认。
- **极致性能、省电与办公/远程白名单**：
  - **64px 阶梯 GPU/GDI 纹理池 + 贴边防裁切 + 零重绘静置跳过**：缩身过渡零冗余显存重分配、屏幕四边防裁切、静置与深睡几乎零 GPU/CPU 占用。
  - **帧率上限 & 电池自动省电**：支持 `跟随屏幕 / 120 FPS / 60 FPS` 自由设定，笔记本电池供电时默认自动降至 `≤ 60 FPS`。
  - **自动暂停应用白名单**：内置远程桌面与创作软件快捷开关（`mstsc` / `ToDesk` / `SunloginClient` / `Photoshop` / `Blender`，可自由增删），切换到白名单窗口时自动隐藏宠物并还原全部 15 个系统光标。
  - **防截屏隐身 + `--guard` 崩溃还原守护**：默认开启 `WDA_EXCLUDEFROMCAPTURE` 截屏/录屏隐身与独立 `--guard` 守护进程，异常退出 150ms 内 100% 恢复全部系统光标。

## 快速开始

### 方式 A：直接下载单文件运行（推荐）
1. 前往 [Releases](https://github.com/invincibility707/amiya-cursor/releases/latest) 下载：
   - **`AmiyaCursor-win-x64-framework.exe`**：约 1.6 MB 轻量单文件（需 [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)）。
   - **`AmiyaCursor-win-x64-standalone.exe`**：自包含免环境单文件，无需安装运行库，双击即用。
2. 双击运行即可弹出 **Amiya Cursor Studio** 自定义窗口并将桌面光标切换为 **Q弹大肥兔 · 阿米娅**。
3. 右键系统托盘图标可快速开关、切换角色、独立开关 8 种桌面抛掷玩具（或一键收起全部）、开关音效或退出。

### 常用快捷键与侧键
- 默认 **`Ctrl + Alt + Shift + C`**（可在 Studio「光标」页点击录制任意组合键）：全局一键开启/暂停指针替换并瞬间恢复系统默认光标。
- **鼠标中键**：Q 弹压扁后头顶举起巨型发光 3D 掉落物（至纯源石 / 合成玉 / 理智浓缩液 / 随机）。
- **鼠标侧键**：X1（后退键）呼噜撒娇，X2（前进键）触发语音与多台词气泡。

### 方式 B：从源码构建
环境要求：Windows 10/11 + [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)（支持 `net10.0-windows`）。

双击根目录下的 **[启动桌面端.bat](启动桌面端.bat)** 或 **[重新编译.bat](重新编译.bat)**，也可在 PowerShell 中手动执行：

```powershell
# 标准 Release 编译
dotnet build "AmiyaCursor.csproj" -c Release --no-incremental --nologo

# 发布轻量单文件绿色版 dist\AmiyaCursor.exe
dotnet publish "AmiyaCursor.csproj" -c Release -r win-x64 --no-self-contained `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:DebugSymbols=false -o "dist" --nologo

# 生成 360° 角色（含五叼物与彩蛋）与 8 玩具 GPU 图集
Start-Process -Wait -PassThru ".\dist\AmiyaCursor.exe" -ArgumentList "--sheet", "v6_sheet.png"

# 运行离线自动化逻辑测试（155 项）与 Studio UI 测试（12 项）
$env:CATCURSOR_DIR = "$env:TEMP\amiya-v6-test"
Start-Process -Wait -PassThru ".\dist\AmiyaCursor.exe" -ArgumentList "--logictest", "$env:TEMP\amiya-v6-test\logic.txt"
Start-Process -Wait -PassThru ".\dist\AmiyaCursor.exe" -ArgumentList "--studiotest", "$env:TEMP\amiya-v6-test\studio"
```

## 致谢与声明

- 架构与多角色渲染设计参考开源项目 [`brocketdesign/cat-cursor`](https://github.com/brocketdesign/cat-cursor)（灵感源自 [bitan paul (@bitan_builds)](https://x.com/bitan_builds/status/2136065279038029899)）。
- 「Q弹大肥兔 · 阿米娅」「至纯源石」「合成玉」「应急理智浓缩液」造型为基于《明日方舟》（Arknights / Hypergryph）与 PRTS 资料的爱好者二次创作，仅用于个人学习与交流，非官方作品。
