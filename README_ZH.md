# 🚀 Antigravity_DesktopPet (v1.0.7)

**[English](README.md) | [简体中文](README_ZH.md)**

专为 **Google Antigravity** 工作流（CLI 与桌面 IDE）打造的轻量级原生 Windows WPF 桌面伴侣：**Antigravity 四色悬浮拱门 Logo 专属休眠舱桌面宠物**。支持真透明区域鼠标穿透、双语界面与 AI 对话（中/英）、分场景独立模型选择、本地 PNG / 精灵图形象上传、自主《资料圈手账》记忆以及多通道 AI 看屏锐评。

![Antigravity 形象与七态精灵表预览](assets/antigravity_spritesheet.png)

---

## ✨ v1.0.7 核心特性

1. **全新 Antigravity 官方拱门 Logo 主形象（珠光极光白多色渐层休眠舱 + 虹彩边框 UI）**
   - **`Antigravity` 默认主形象（珠光极光舱 + 渐层渐变 UI）**：参考 **Antigravity CLI / IDE 四色悬浮拱门 Logo** 绘制，搭载**五阶近似云瓷/冰蓝/珠光白立体阴影休眠舱**与顶底**虹彩渐层镶边**，配套上方的**珠光渐变 + 四色棱镜描边消息气泡**、**极光渐层悬停快捷操作栏**、**聊天框**及**珠光极光控制台界面与现代字体**，使用**☕ 现磨咖啡 & 额度值**作为能量体系。
   - **`classic_dango` 经典琥珀小团子（复古暖茶棕舱）**：可在设置中随时切换回复古暖茶棕色休眠舱（保留 **🍵 热茶 & 茶力值** 体系），并**完整保留其原有的「🔬 示波器 + 光学透镜光路调试」专属工程动作**，与 Antigravity 形象彻底区分。
   - **7 大实时联动动作姿态**：
     - `Idle` 待机自娱自乐（喝咖啡/品茗、拧魔方、涮小火锅、戴耳机听歌、搓复古掌机）+ 可选屏幕自由漫游。
     - `Thinking` 挑眉沉思 + 与本体反差撞色的多指托腮手势 + `?` / 💡 像素思考云朵泡泡。
     - `Coding` 黑框眼镜 + 双侧青色全息代码屏与悬浮键盘（读/改文件时触发）。
     - `GeekLab` 工程安全帽实验室姿态（执行命令、新建文件 `write_file`、规划/多智能体/工作流、检索或自主探索时触发）：
       - **`Antigravity` 形象专属**：左侧**彩色乐高积木城堡** + 右侧**墨绿黑板粉笔数学公式推演**。
       - **`classic_dango` 小团子专属**：左侧**实时正弦示波器** + 右侧 **Zemax 双凸透镜光路聚焦实验**。
     - `Ready` 任务完成高举奖杯与撒星星庆祝。
     - `Blocked` 报错（或额度/茶力耗尽罢工）时冒黑烟 + 灵魂出窍 + 掀翻键盘 (`┻━┻`)。
     - `Nap` 闲置 6 分钟自动趴舱打盹 (`Zzz`)。
   - **四季穿搭装扮**：冬日红毛线帽 + 双翼围脖 + 飘雪 (`winter`，严格限位玻璃舱内不穿模)、夏日酷炫反光墨镜 (`summer`)、按月自动换装 (`auto`) 或清爽原味 (`none`)。

2. **彻底修复透明遮挡、紧凑缩放与居中控制台**
   - **真·鼠标点击穿透**：彻底清除主窗口底层半透明遮罩，休眠舱实体轮廓之外的所有透明区域 100% 穿透鼠标点击至下层软件/桌面。
   - **信息框紧贴休眠舱正上方并随尺寸同步缩放**：`0.6x ~ 2.2x` 缩放范围内占用面积大幅收紧，对话气泡紧贴舱顶天线且字体/边距随缩放同步放大缩小。
   - **控制台固定屏幕正中央最前方弹出**：打开设置时自动于屏幕工作区正中央居中置顶显示，绝不躲在桌宠背后。

3. **三大 AI 额度通道（零门槛免 Key / Google Gemini 免费 Key / 本地离线）**
   - **通道 1 · 复用本地 Antigravity 模型额度（免 Key）**：可在设置台为 `👀看屏识图`、`💬桌面聊天`、`🧭资料圈探索 & /compact` 分别选择最新 Antigravity 模型（`Gemini Helium`、`Gemini 4 Hydrogen / Neon / Carbon`、`Claude Sonnet 5.5 / Opus 5.5`、`Orchestrator`）及专属 **思考程度 (`Low / Medium / High / XHigh`)**——**看屏 (`gemini-4-hydrogen-low`) 与聊天/探索 (`gemini-helium-low`) 默认采用 `Low` 低思考档位**，兼顾全计划兼容、响应速度与省额体验（外接 API 通道不受影响）。后台临时对话默认自动 `Archived` 归档（不弹窗、不占侧边栏）。
   - **通道 2 · Google Gemini 官方免费 Key / 第三方 OpenAI 兼容 API `(测试中 · Beta)`**：完整保留独立 API 接口，填入 Google AI Studio 免费 Key（如 `gemini-2.5-flash`）或 DeepSeek / OpenRouter / 硅基流动即可 0 消耗 Antigravity 额度。
   - **通道 3 · 纯本地离线观察**：零额度消耗识别当前前台窗口并弹出趣味吐槽。

   > [!NOTE]
   > **⚠️ 测试阶段说明 (Beta)**：**通道 2（外接 API 功能）** 与 **本地自定义形象上传功能** 目前均处于**测试阶段**，可能存在偶发兼容或边缘场景 Bug，使用中如遇问题欢迎通过 Issue 反馈！

4. **连续上下文记忆 + 侧边可滚动手账大面板 + 双模兼容会话管理**
   - 点击 **🧭 探索**，桌宠会自主浏览桌面与设定目录中的文档并维护 `knowledge-notebook.md`；点击 **🧠 查看记忆状态**（`/memory`）可在桌宠左右空间较大一侧弹出可滚动大面板完整查阅与复制。
   - **双模会话 + 防误触发**：若检测到已登录 `agy` CLI 则复用单一会话并到上限自动 `/compact`；未登录/未安装时自动回退 Antigravity App 接口并定期自动删除 2 分钟前的旧归档桌宠临时会话（不影响本地完整记忆），同时彻底屏蔽看屏/探索误触发「任务完成」庆祝与任务执行期间的定时看屏打扰。
   - 投喂一杯咖啡/暖茶 `+10` 点能量（上限 `200`）；陪聊 `-5`、看屏 `-8`、探索 `-12`、压缩 `-4`、协同收工 `-3`，**归零立即掀桌罢工**，直到补充咖啡/热茶！

5. **自定义宠物名字与 AI 人设模板 + 中/英双语切换 + 本地传图 `(测试中 · Beta)`**
   - 控制台 `1.3` 区支持自定义**宠物名字**与多行 **AI 人设**，提供中英双语初始人设模板及 **📋 一键复制人设模板** / **📝 填入初始模板** / **🧹 恢复默认人设** 按钮（留空即沿用当前形象自带人设）。
   - 设置台首栏支持一键切换 **🇨🇳 简体中文 / 🇺🇸 English**，同步切换全部 UI 文本与 AI 回复语言。
   - 支持直接上传透明 `.png` 单图或 `4×7` 序列帧精灵图 `*_sheet.png`，详情见 **[docs/CUSTOM_SKIN_SPEC.md](docs/CUSTOM_SKIN_SPEC.md)** *（注：上传形象功能目前尚在测试中，可能存在 Bug）*。

---

## ⚡ 快速开始 (Windows 10 / 11)

### 方式一：一键便携安装并自动关联 Antigravity 插件（推荐）
1. 下载解压 Release 压缩包 `Antigravity_DesktopPet_v1.0.7_Windows.zip` 或克隆本仓库。
2. 在项目根目录执行 PowerShell 安装命令：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File ".\scripts\install-portable.ps1"
   ```
   *(若希望初次启动直接为英文界面，可加 `-Language en` 参数)*
3. 安装脚本会自动完成：
   - 在同级目录创建隔离运行环境 `../Antigravity_DesktopPet_Env/`（绝不污染 C 盘系统目录）。
   - 检测本机 Node.js（若未安装则自动下载官方免安装便携版 Node.js v22 LTS 至环境目录）。
   - 动态生成 `hooks.json` 与 `mcp_config.json` 并注册至 `~/.gemini/config/plugins.json`。
   - 调用 Windows 系统内置 `.NET Framework 4.x csc.exe` 编译 `app/AntigravityPet.exe`（无需额外安装 Visual Studio）并自动启动桌宠。

### 方式二：纯绿色独立桌面运行
- 直接双击根目录 **`Start_Antigravity_Pet.bat`** 即可运行。
- 若未打开 Antigravity 客户端，只需点开 **设置 (`⚙️`)** 将 AI 通道切换为第 2 项并填入 Google Gemini 免费 API Key 即可单独使用看屏识图与聊天记忆功能。

---

## 🎮 操作与快捷键

- **鼠标悬停底座**：呼出快捷操作栏（`👀看屏` / `💬聊` / `🧭探索` / `☕投喂` / `🔬姿` / `🍅钟` / `⚙️设置`）。
- **左键单击**：果冻 Q 弹效果 + 弹出日常语录。
- **左键按住拖拽**：真实钟摆阻尼倾斜，自动记忆摆放位置。
- **右键菜单**：快速换装、切换娱乐项目、开关漫游、切换姿态、打开设置、隐藏/退出。
- **全局显隐快捷键**：`Win + Alt + P`。
- **本地控制端口 (`http://127.0.0.1:47821`)**：支持 `/health`、`/control`、`/state`、`/roast`。

---

## 📚 配套文档导航

- **[English Documentation (README.md)](README.md)**
- **[本地自定义形象规范与上传说明 (docs/CUSTOM_SKIN_SPEC.md)](docs/CUSTOM_SKIN_SPEC.md)**
- **[未来版本更新计划图 (ROADMAP_ZH.md)](ROADMAP_ZH.md)** / **[Roadmap EN (ROADMAP.md)](ROADMAP.md)**
- **[版本更新日志 (CHANGELOG.md)](CHANGELOG.md)**

---

## 🤖 AI 辅助开发声明

> **说明**：本项目（包含像素绘图渲染引擎、Windows WPF 桌面程序、Node.js AI 桥接脚本、Hook 联动逻辑与双语文档）**借助 AI 工具（Google Antigravity）辅助开发完成**。

---

## 📄 开源协议

基于 [MIT License](LICENSE) 开源。
