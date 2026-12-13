# 钢铁雄心待办指挥部 · HOI4 Todo List

![Version](https://img.shields.io/badge/Version-v2.0.0-E8C670?style=flat-square)
![.NET](https://img.shields.io/badge/.NET-11.0-512BD4?style=flat-square&logo=dotnet)
![Platform](https://img.shields.io/badge/Platform-Windows%20Desktop%20(WinForms)-0078D6?style=flat-square&logo=windows)
![License](https://img.shields.io/badge/License-CC%20BY--NC--SA%204.0%20(Non--Commercial)-C8A858?style=flat-square)

一款致敬 **《钢铁雄心4》（Hearts of Iron IV）** 剧本选国（Interesting Countries）、决议（Decisions）与国家焦点树（National Focus Tree）UI 及交互逻辑的 **C# 桌面待办清单（Todo List）**。

告别枯燥的传统勾选框——在仿钢四的**「选择国家与战略剧本」**大屏中执掌你的指挥部（内置**原版通用国家「自律联合阵线」**与**定制备考国家「齐鲁护理升本兵团」**，还支持**自由建立新国家**），把日常任务变成**战略决议**，把限时 DDL 变成**红橙色倒计时使命**，用推进**国家焦点树**来解锁专属行动决议与永久**国家精神**！

---

## 界面预览（Screenshots）

### 1. 仿《钢铁雄心4》重点国家与战略剧本选择大屏
![选择国家与战略剧本](./docs/screenshots/01-country-select.png)

### 2. 国家焦点树与 `◄ 互斥 ►` 战略路线抉择
![国家焦点树与互斥国策](./docs/screenshots/03-focus-tree.png)

### 3. 专升本国家「齐鲁护理升本兵团」—— 每日 1 小时四科轮换与高数Ⅱ考纲决议
![专升本国家决议面板](./docs/screenshots/02-decisions-zsb.png)

### 4. 原版通用国家「自律联合阵线」—— 日常番茄钟与限时截止任务
![原版通用国家决议面板](./docs/screenshots/04-decisions-general.png)

---

## 核心特性

### 1. 仿《钢铁雄心4》重点国家与战略剧本选择大屏（Interesting Countries）
- 启动即进入经典的**钢四风格选国界面**：战术坐标雷达底图、重点国家立绘卡片、专属矢量军旗（赤红斜钢金星旗、碧海白衣医疗十字旗等）、剧本历史背景以及底部三栏式预览控制台（悬停即可预览各国家的**初始国家精神**与**核心国策**）。
- **多国家完全独立存档（`nations/*.json`）**：
  - **原版通用国家「自律联合阵线」**：经典日常自律与番茄钟待办体系，围绕核心国策「学习一星期」展开；
  - **专升本国家「齐鲁护理升本兵团」**：专为 2026 级山东统招专升本（101101 护理学）打造的四科 400 分战役国家；
  - **支持 `+ 建立新国家`**：可随时自定义创建任意数量的新国家（如“期末周战区”“健身兵团”等），各国家国策、决议与离线计时互不干扰，在指挥部内点击左上角军旗或 **`⚑ 切换国家`** 即可随时无损切换！

### 2. 仿 Clausewitz 引擎军工金属 UI + 程序化钢四音效（零第三方库依赖）
- 采用 **纯 GDI+ 自绘控件 + .NET 11 原生深色模式（`SystemColorMode.Dark` & Windows 11 暗色标题栏）**，还原暗钢灰底板、黄铜铆钉斜面边框、矢量军工徽章与渐变倒计时条。
- **内置零外部音频依赖的 PCM 合成钢四风格音效系统**：包含机械按钮咔哒声、卷宗翻页声、钢印颁布决议声、任务达成勋章和弦、战鼓启动国策音以及国策完成的**铜管号角 Fanfare**（顶栏支持一键 `🔊 音效:开/关` 切换，档案页支持试听）。

### 3. 三类钢四决议机制（Decisions & Timed Missions）
- **限时截止任务（Timed Mission）**：解锁后立即开启红橙色倒计时进度条；在期限前完成可收获政治点数与稳定度奖励，**逾期未完成将触发超时惩罚与警告事件弹窗**（支持重置重新挑战）。
- **持续倒计时决议（Active Timed）**：点击后进入军绿色专注倒计时（如 `深度专注 25 分钟` 番茄钟、`每日沉浸学习 60 分钟`），倒计时归零自动结算完成奖励。
- **常规决议（Standard Decision）**：支持一次性待办或带冷却时间的可重复日常习惯，支持添加多条**完成子条件**逐项勾选。

### 4. 标志性的悬停实时详情浮窗（Rich Live Tooltip）
- 鼠标悬停在任意**决议、决议分类、国策节点、国家精神或顶栏资源**上，即弹出不抢焦点的钢四风格多层边框浮窗。
- **悬停期间倒计时实时跳动**，以绿色 `✓` / 红色 `✕` 清晰列出解锁与完成条件、政治点数消耗、完成效果、超时后果与背景描述。

### 5. 交互式国家焦点树、互斥路线编辑（`◄ 互斥 ►`）与山东专升本战役剧本
- 支持**拖拽平移画布、鼠标滚轮缩放、左键查看简报、双击直接启动国策**，自动绘制金色/钢灰/虚线（任一前置）纵向连线，以及标志性的红金 **`◄ 互斥 ►` 互斥国策路线标识**。
- **完整的互斥国策双向编辑**：在新建/编辑国策窗口中可自由勾选前置国策与互斥国策，保存后自动双向同步互斥锁定逻辑（启动其一后另一条路线自动锁定）。
- **内置「2026级山东护理统招专升本」专属预设档案**：
  - **每日 1 小时四科轮换引擎**：紧扣山东统招专升本护理学（101101）四门统考公共课（总分 400 分），默认配置**每天必学 40 分钟短板《高等数学Ⅱ》 + 20 分钟按日自动轮换「大学语文 → 专升本英语 → 计算机」**（自动在顶栏预告今日排班、高亮 `★ [今日轮值]` 决议，并在单科完成后自动勾选每日 1 小时总令条件！）；
  - **严格对照山东《高等数学Ⅱ》最新考纲拆解五大模块**（函数极限连续、一元微分学、一元积分学、多元微积分与直角坐标二重积分、常微分方程，精准剔除数一超纲内容）；
  - 包含**「学习一星期：专升本启航」**核心国策与**「保校荐筑基流 ◄互斥► 公办高分强攻」**双路线战略抉择，兼顾护理大一专业课综测前 60% 校荐资格与高数二攻坚。
- **完全自定义扩展**：可自由新建/编辑/重置任意决议分类、决议与国策节点，也支持一键绑定或顺带创建由国策开启的专属决议。

### 6. 顶栏战略资源、五速控制器与多国离线持久化
- **顶栏状态**：专属国家军旗、政治点数（PP）、自律稳定度（%）、专注斗志（%）、已完成计数、当前国策迷你进度槽。
- **时间流速切换**：默认 `实时 (1x)` 按现实时间运行；同时提供 `60x` / `1时/s` / `1天/s` 演示加速挡位，方便快速预览长周期国策与倒计时机制。
- **多国自动存档与离线补算**：每个国家独立持久化至 `%LocalAppData%\HOI4TodoList\nations\<nation_id>.json`，关闭重开或切换国家后自动根据真实流逝时间补算进度；支持 JSON 备份导出、导入与单国进度重置。

---

## 环境要求与运行方式

### 环境要求
-操作系统：**Windows 10 / Windows 11**
- SDK / 运行时：**.NET 11 SDK**（`net11.0-windows`）
- IDE（可选）：**Visual Studio 2026 / Insiders**（支持 `.slnx` 解决方案）

### 编译与启动
使用 Visual Studio 打开根目录下的 `HOI4TodoList.slnx`，按 **F5** 即可编译运行；或使用命令行：

```powershell
# 编译项目
dotnet build HOI4TodoList.slnx

# 直接运行
dotnet run --project HOI4TodoList/HOI4TodoList.csproj
```

---

## 项目结构

```text
HOI4TodoList/
├── HOI4TodoList.slnx                 # 解决方案文件
├── README.md                         # 项目说明文档
├── LICENSE                           # CC BY-NC-SA 4.0 非商业开源协议全文
├── NOTICE                            # 原作者强制署名与版权归属声明
├── docs/screenshots/                 # 程序实机运行截图
└── HOI4TodoList/
    ├── Program.cs                    # 应用入口（启用 .NET 深色模式）
    ├── Form1.cs                      # 主窗体装配、计时驱动与弹窗队列
    ├── Models/                       # 核心数据模型
    │   ├── AppState.cs               # 全局存档状态
    │   ├── DecisionModels.cs         # 决议分类、决议项、子条件与枚举
    │   └── FocusModels.cs            # 国家焦点、国家精神与编年史日志
    ├── Services/                     # 逻辑引擎、音效合成与持久化
    │   ├── GameEngine.cs             # 计时推进、条件判定、每日轮换排班与国策联动引擎
    │   ├── Hoi4SoundService.cs       # 零依赖 PCM 钢四风格音效合成器（点击/钢印/铜管号角）
    │   ├── DefaultDataFactory.cs     # 2026级山东护理专升本国策树与高数Ⅱ考纲决议预设
    │   └── StorageService.cs         # JSON 持久化、离线时间补算与导入导出
    └── UI/                           # 纯 GDI+ 钢四风格界面组件
        ├── Hoi4Theme.cs              # 配色、斜面铆钉面板、进度条与暗色标题栏
        ├── Hoi4Icons.cs              # 程序化矢量军工/效率图标绘制器
        ├── Hoi4TooltipForm.cs        # 无焦点穿透式实时倒计时悬停浮窗
        ├── Hoi4TooltipBuilder.cs     # 决议/分类/国策浮窗数据构建器
        ├── Controls/                 # 主界面视图控件
        │   ├── CountrySelectControl.cs # 仿钢四重点国家与战略剧本选择大屏
        │   ├── TopBarControl.cs      # 顶栏军旗、资源条、国策槽与五速时钟
        │   ├── DecisionsViewControl.cs # 决议分类折叠列表与右侧子条件简报栏
        │   ├── FocusTreeControl.cs   # 可平移缩放的国家焦点树画布与详情栏
        │   └── ChronicleViewControl.cs # 国家精神卡片、战绩统计与编年史日志
        └── Dialogs/                  # 钢四风格对话框
            ├── CustomNationDialog.cs   # 建立自定义新国家与军旗选择对话框
            ├── DecisionEditorDialog.cs # 新建/编辑决议对话框
            ├── FocusEditorDialog.cs    # 新建/编辑国策（支持顺带创建联动决议）
            ├── CategoryEditorDialog.cs # 新建/编辑决议分类对话框
            └── Hoi4EventPopupDialog.cs # 钢四风格战略事件/新闻弹窗
```

---

## 版权与开源许可声明（License & Attribution）

本项目原版由 **[XLittleLeft](https://github.com/XLittleLeft)** 原创发起与主导维护（官方主仓库：[https://github.com/XLittleLeft/HOI4TodoList](https://github.com/XLittleLeft/HOI4TodoList)）。

本项目采用 **[CC BY-NC-SA 4.0（知识共享 署名-非商业性使用-相同方式共享 4.0 国际）](./LICENSE)** 许可协议公开源码，并附加以下明确约定：

1. **严禁任何商业盈利行为（Non-Commercial）**  
   未经原作者 **XLittleLeft** 书面授权，任何人或组织**不得**将本项目源码、编译产物或其修改衍生版本用于任何商业或盈利目的（包括但不限于直接售卖、付费下载、会员/赞赏解锁、商业软件捆绑、收费代装或广告变现）。
2. **强制显著署名，以原作者为主（Mandatory Prominent Attribution）**  
   任何复刻（Fork）、二次开发、打包分发、视频/图文展示或衍生作品，**必须在项目首页（如 README 顶部）、保留的 [NOTICE](./NOTICE) 文件、软件显著位置以及分发页面中明确提及原作者 `XLittleLeft` 并附上本原仓库链接（`https://github.com/XLittleLeft/HOI4TodoList`）**。衍生版本须明确标注“基于原作者 XLittleLeft 项目的修改版”，不得抹去原作者信息，亦不得喧宾夺主或暗示替代原官方仓库。
3. **相同方式共享（ShareAlike）**  
   基于本项目修改后的任何公开或分发版本，必须继续沿用本 `CC BY-NC-SA 4.0` 非商业、强制署名许可协议，不得转为闭源商业发布或更改为允许商用的协议。

> 注：《钢铁雄心4》（Hearts of Iron IV）相关游戏概念灵感归属 Paradox Interactive，本项目仅为个人学习与效率工具向的独立仿 UI 编程作品，不包含任何原版游戏美术或音频资源文件。
