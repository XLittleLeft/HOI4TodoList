# 钢铁雄心待办指挥部 · HOI4 Todo List

![.NET](https://img.shields.io/badge/.NET-11.0-512BD4?style=flat-square&logo=dotnet)
![Platform](https://img.shields.io/badge/Platform-Windows%20Desktop%20(WinForms)-0078D6?style=flat-square&logo=windows)
![License](https://img.shields.io/badge/License-CC%20BY--NC--SA%204.0%20(Non--Commercial)-C8A858?style=flat-square)

一款致敬 **《钢铁雄心4》（Hearts of Iron IV）** 决议（Decisions）与国家焦点树（National Focus Tree）UI 及交互逻辑的 **C# 桌面待办清单（Todo List）**。

告别枯燥的传统勾选框——把日常任务变成**战略决议**，把限时 DDL 变成**红橙色倒计时使命**，把阶段性成长计划（如默认内置的**「学习一星期」**）变成**国家焦点树**，用推进国策来解锁专属行动决议与永久**国家精神**！

---

## 核心特性

### 1. 仿 Clausewitz 引擎军工金属 UI（零第三方 UI 库依赖）
- 采用 **纯 GDI+ 自绘控件 + .NET 11 原生深色模式（`SystemColorMode.Dark` & Windows 11 暗色标题栏）**。
- 还原钢四标志性的暗钢灰底板、黄铜铆钉斜面边框、程序化矢量军工徽章图标与渐变进度条。

### 2. 三类钢四决议机制（Decisions & Timed Missions）
- **限时截止任务（Timed Mission）**：解锁后立即开启红橙色倒计时进度条；在期限前完成可收获政治点数与稳定度奖励，**逾期未完成将触发超时惩罚与警告事件弹窗**（支持重置重新挑战）。
- **持续倒计时决议（Active Timed）**：点击后进入军绿色专注倒计时（如 `深度专注 25 分钟` 番茄钟、`每日沉浸学习 60 分钟`），倒计时归零自动结算完成奖励。
- **常规决议（Standard Decision）**：支持一次性待办或带冷却时间的可重复日常习惯，支持添加多条**完成子条件**逐项勾选。

### 3. 标志性的悬停实时详情浮窗（Rich Live Tooltip）
- 鼠标悬停在任意**决议、决议分类、国策节点、国家精神或顶栏资源**上，即弹出不抢焦点的钢四风格多层边框浮窗。
- **悬停期间倒计时实时跳动**，以绿色 `✓` / 红色 `✕` 清晰列出解锁与完成条件、政治点数消耗、完成效果、超时后果与背景描述。

### 4. 交互式国家焦点树（National Focus Tree）与「国策开启决议」
- 支持**拖拽平移画布、鼠标滚轮缩放、左键查看简报、双击直接启动国策**，自动绘制金色/钢灰/虚线（任一前置）树形连线。
- 内置默认国策树（含核心国策 **「学习一星期」** 及 15 秒快速体验国策 **「启动今日动员」**）：
  - 启动 **「学习一星期」** 后立即弹出**钢四战略事件弹窗**，并同步解锁 **「学习一星期 · 行动方案」** 决议分类与限时任务；
  - 支持真实 7 天计时，也支持每日点击 **`✓ 每日打卡推进 (+1天)`** 灵活推进；
  - 完成国策后解锁收官决议、下级进阶分支与永久**国家精神**（提升政治点数获取效率）。
- **完全自定义扩展**：可自由新建/编辑决议分类、决议与国策节点，并支持在新建国策时**一键绑定或顺带创建由该国策开启的专属决议**（可选“国策开始即开启”或“国策完成后开启”）。

### 5. 顶栏战略资源、五速控制器与离线持久化
- **顶栏状态**：政治点数（PP）、自律稳定度（%）、专注斗志（%）、已完成计数、当前国策迷你进度槽。
- **时间流速切换**：默认 `实时 (1x)` 按现实时间运行；同时提供 `60x` / `1时/s` / `1天/s` 演示加速挡位，方便快速预览长周期国策与倒计时机制。
- **自动存档与离线补算**：状态自动持久化至 `%LocalAppData%\HOI4TodoList\state.json`，关闭重开后自动根据真实流逝时间更新进度；支持 JSON 备份导出、导入与一键恢复默认数据。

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
└── HOI4TodoList/
    ├── Program.cs                    # 应用入口（启用 .NET 深色模式）
    ├── Form1.cs                      # 主窗体装配、计时驱动与弹窗队列
    ├── Models/                       # 核心数据模型
    │   ├── AppState.cs               # 全局存档状态
    │   ├── DecisionModels.cs         # 决议分类、决议项、子条件与枚举
    │   └── FocusModels.cs            # 国家焦点、国家精神与编年史日志
    ├── Services/                     # 逻辑引擎与持久化
    │   ├── GameEngine.cs             # 计时推进、条件判定、国策解锁联动引擎
    │   ├── DefaultDataFactory.cs     # 默认「学习一星期」国策树与示例决议数据
    │   └── StorageService.cs         # JSON 持久化、离线时间补算与导入导出
    └── UI/                           # 纯 GDI+ 钢四风格界面组件
        ├── Hoi4Theme.cs              # 配色、斜面铆钉面板、进度条与暗色标题栏
        ├── Hoi4Icons.cs              # 程序化矢量军工/效率图标绘制器
        ├── Hoi4TooltipForm.cs        # 无焦点穿透式实时倒计时悬停浮窗
        ├── Hoi4TooltipBuilder.cs     # 决议/分类/国策浮窗数据构建器
        ├── Controls/                 # 主界面视图控件
        │   ├── TopBarControl.cs      # 顶栏军旗、资源条、国策槽与五速时钟
        │   ├── DecisionsViewControl.cs # 决议分类折叠列表与右侧子条件简报栏
        │   ├── FocusTreeControl.cs   # 可平移缩放的国家焦点树画布与详情栏
        │   └── ChronicleViewControl.cs # 国家精神卡片、战绩统计与编年史日志
        └── Dialogs/                  # 钢四风格对话框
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
