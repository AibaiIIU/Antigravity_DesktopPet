# 🎨 Custom Skin Specification & Upload Guide / 自定义形象规格与上传说明

**Antigravity_DesktopPet (`v1.0.x`)** supports importing custom local desktop pet skins directly from the Control Panel, and lays the standard format foundation for the **v1.1.0 Online Community Skin Sharing Hub**.

> [!NOTE]
> **⚠️ Beta / Testing Notice / 测试阶段说明**
> - Local custom skin upload is currently in **Beta testing** and may contain edge-case rendering, scaling, or click-through bugs. Feedback and bug reports are welcome!
> - **本地自定义形象上传功能目前尚处于测试阶段 (Beta)**，在不同分辨率缩放或特殊 PNG 透明通道下可能存在兼容性 Bug，欢迎使用后反馈改进！

---

## 1. File Limits & Requirements / 文件限制与硬性规格

| Rule / 规则项 | Specification / 规格要求 | Notes / 说明 |
| --- | --- | --- |
| **File Format / 文件格式** | `.png` (32-bit RGBA strongly recommended) | JPG / BMP / GIF are rejected in `v1.0.x` so transparent click-through stays intact without opaque boxes.<br>仅支持透明通道 PNG；为防止矩形黑底/白底阻挡下层鼠标点击，当前版本暂拒收 JPG/BMP。 |
| **File Size / 文件体积** | `<= 5 MB` (`5,242,880 bytes`) | Ensures instant UI loading and low memory usage.<br>确保毫秒级加载与极低内存占用。 |
| **Dimensions / 分辨率** | `32 × 32 px` to `2048 × 2048 px` | Larger dimensions are blocked cleanly with a validation prompt.<br>宽与高均须处于 `32~2048 px` 区间内。 |
| **Alpha Noise Filtering / 边缘穿透明度阈值** | Pixels with `Alpha <= 10` are zeroed automatically | Prevents nearly-invisible drop shadows from catching mouse clicks around your character.<br>系统会自动将 `Alpha <= 10` 的极淡阴影噪点归零，保证角色周围透明区域 100% 穿透点击。 |
| **Pixel Art Scaling / 渲染采样** | Auto-detected by frame size | Frames `<= 160 × 160` render crisp (`NearestNeighbor`); larger illustrations (`> 160 px`) use smooth `HighQuality` scaling.<br>单帧 `<=160×160` 自动采用像素锐利放大，高清插画自动开启平滑抗锯齿渲染。 |

---

## 2. Two Supported Skin Modes / 支持的两种形象模式

### Mode A: Single Static Avatar (`*.png`) / 模式 A：单张静态透明形象
- **Filename / 文件命名**: Any `.png` filename NOT ending in `_sheet.png` or `_spritesheet.png` (e.g., `my_pet.png`, `cat_capsule.png`).
- **Recommended Canvas Size / 推荐尺寸**: `160 × 152 px` to `512 × 512 px` with generous transparent padding trimmed closely around the character.
- **Built-in Animation / 自动赋予动效**: Even a single static PNG automatically inherits the pet engine's **30 FPS hover floating, drag pendulum tilt, click jelly-bounce physics, screen roaming, and speech bubbles**!

---

### Mode B: Multi-State Animated Spritesheet (`*_sheet.png` or `*_spritesheet.png`) / 模式 B：7态动态序列帧精灵表
If you want your custom character to change poses across AI coding, thinking, errors, sleeping, and celebrating, export a uniform grid PNG:

- **Required Suffix / 必须命名后缀**: Filename MUST end with **`_sheet.png`** or **`_spritesheet.png`** (e.g., `cyber_fox_sheet.png`).
- **Grid Layout / 网格行列结构**: Strictly **4 Columns × 7 Rows** (**28 equal frames**):
  - Image **width** MUST be divisible by **4** and `>= 128 px` (`FrameWidth = Width / 4`).
  - Image **height** MUST be divisible by **7** and `>= 224 px` (`FrameHeight = Height / 7`).
  - **Recommended Reference Template**: `320 × 532 px` (each cell = `80 × 76 px`, exact match to [assets/antigravity_spritesheet.png](../assets/antigravity_spritesheet.png)!) or `512 × 896 px` (each cell = `128 × 128 px`).

| Row Index (Top to Bottom) | Pet State / 对应状态 | When Triggered / 触发时机 |
| --- | --- | --- |
| **Row 0** (Top) | `Idle` (待机) | Default cozy standby / screen roaming |
| **Row 1** | `Thinking` (思考) | AI thinking / chat / vision roast processing |
| **Row 2** | `Coding` (编码) | Reading or editing workspace files |
| **Row 3** | `GeekLab` (调试) | Running commands / workspace search / explore |
| **Row 4** | `Ready` (完成) | Task finished / tea fed celebration |
| **Row 5** | `Blocked` (报错/罢工) | Tool error OR Quota / Tea Energy depleted (`0 pts`) |
| **Row 6** (Bottom) | `Nap` (打盹) | Sleep mode after 6 minutes of idle |

Across each row, Columns `0 → 1 → 2 → 3` play sequentially to animate breathing, blinking, or prop motion!

---

## 3. How to Upload & Switch Skins / 如何上传并启用本地形象

1. Hover or right-click the pet and open **⚙️ Control Panel / 打开控制台**.
2. Go to Section **1. Character Skin & Local Custom Upload / 角色形象选择 & 本地自定义形象上传**.
3. Click **📤 Upload PNG / 上传 PNG** and pick your `.png` file.
4. The validator immediately checks format, file size, dimensions, and (for `*_sheet.png`) 4×7 divisibility:
   - On success, your file is copied to `<EnvRoot>/appdata/skins/<filename>.png` and auto-selected in the dropdown.
   - Click **💾 Save & Apply / 保存并应用** — the pet updates immediately!
5. Advanced tip: You can also drop files manually into **📂 Folder / 打开形象目录** (`../Antigravity_DesktopPet_Env/appdata/skins/`).

---

## 4. Coming in v1.1.0: Online Community Skin Hub / v1.1.0 预告：网络共享形象商店

The local `.png` & `*_sheet.png` standard above will serve directly as the portable manifest format for the upcoming **Online Community Skin Sharing Hub (`v1.1.0`)**, allowing creators to package skins with metadata + previews and users to browse, preview, and install community skins in one click. See [ROADMAP.md](../ROADMAP.md) for version milestones.
