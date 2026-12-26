# 🚀 Antigravity_DesktopPet (v1.0.9)

**[English](README.md) | [简体中文](README_ZH.md)**

A lightweight, native Windows WPF desktop companion built for **Google Antigravity** (CLI & IDE workflows) — featuring the levitating 4-color **Antigravity Arch Logo** mascot inside a zero-gravity retro capsule, pixel-accurate transparent click-through, per-task AI model routing, autonomous workspace notebook memory, and custom local PNG / spritesheet skin uploads.

![Antigravity Logo Preview](assets/antigravity_spritesheet.png)

---

## ✨ Key Features (v1.0.9)

1. **Official Antigravity Logo Skin & Separate Theme Worlds**
   - **`Antigravity` Default Skin (Pearlescent Aurora Pod & Prism UI)**: Inspired by the **Antigravity CLI / IDE 4-color levitating arch** inside a sculpted **5-tone pearlescent stasis capsule** with iridescent aurora cap/base trim, paired with soft pearl-lavender gradients and **prism-aurora outer borders** across the speech bubble, hover quick bar, inline chat box, and Control Panel, powered by **☕ Coffee** & **Quota Energy**.
   - **`Classic Amber Dango` Skin (Warm-Tea Brown Pod)**: Switchable anytime in Settings — retro brown pod powered by **🍵 Warm Tea** & **Tea Energy**, while keeping its original exclusive **🔬 Oscilloscope & Zemax Optical Lens Lab** engineering pose!
   - **7 Reactive States**:
     - `Idle` — Rotating mini-activities (sipping coffee/tea, solving a Rubik's cube, cyber hotpot, headphones music, retro handheld) + optional desktop roaming.
     - `Thinking` — Ponder brows + expressive eyes + contrasting multi-finger chin-stroking hand (`🤔` style) with `?` / 💡 thought cloud bubbles.
     - `Coding` — Holo-glasses + dual floating cyan code terminals & keyboard (triggers on `read_file` / `edit_file`).
     - `GeekLab` — Triggers on commands, file creation (`write_file`), planning, subagents, workflows, MCP tools, search, and workspace explore:
       - **`Antigravity` Skin**: Hard hat + **colorful building-block castle** + **green chalkboard chalk formula analysis**.
       - **`Classic Dango` Skin**: Hard hat + **live sine oscilloscope + dual-convex optical lens ray-tracing**.
     - `Ready` — Trophy & celebration stars on task completion.
     - `Blocked` — Smoke, mini-ghost, and flipped keyboard (also triggered automatically when Quota/Tea Energy hits `0`!).
     - `Nap` — Cozy sleep (`Zzz`) after 6 minutes of idle.
   - **Seasonal Outfits**: Knit winter beanie + scarf + snowfall (`winter`, neatly bounded inside glass), cool shades (`summer`), calendar auto (`auto`), or clean (`none`).

2. **True Transparent Click-Through & Proportional Bubble Layout**
   - True zero-alpha DWM click-through outside the pet silhouette — transparent margins never block mouse clicks to underlying windows.
   - Speech bubbles stay anchored directly above the capsule and scale proportionally with the `0.6x ~ 2.2x` pet slider.
   - Settings Control Panel always opens dead-center on screen and strictly above the pet (`Topmost`).

3. **Zero-Key Antigravity Model Routing OR Free Gemini / Custom OpenAI API**
   - **Channel 1 — Reuse Local Antigravity Quota (Keyless)**: Independently choose exact Antigravity models (`Gemini Helium`, `Gemini 4 Hydrogen / Neon / Carbon`, `Claude Sonnet 5.5 / Opus 5.5`, `Orchestrator`) **and Thinking Effort (`Low / Medium / High / XHigh`)** per scenario inside Settings (`Vision Roast`, `Desktop Chat`, `Workspace Explore & /compact`), with **Vision (`gemini-4-hydrogen-low`) and Chat/Explore (`gemini-helium-low`) defaulting to `Low` thinking** for fast, quota-friendly, all-plan-compatible responses. Ephemeral sessions default to `archive` cleanup (zero sidebar clutter).
   - **Channel 2 — Google AI Studio Free Gemini Key / OpenAI-Compatible Endpoints `(Beta Testing)`**: Plug in a free Google Gemini API key (`gemini-2.5-flash`), DeepSeek, OpenRouter, or any OpenAI-compatible API without consuming Antigravity quota.
   - **Channel 3 — Offline Local Mode**: Instant window-title awareness with 0 quota usage.

   > [!NOTE]
   > **🧪 Beta Features Notice (May Contain Bugs)**: Both **Channel 2 (External / Custom OpenAI-Compatible API)** and **Local Custom Skin Upload** below are currently in **Beta testing** — occasional compatibility quirks or bugs may occur. Issues and PR feedback are warmly welcome!

4. **Multi-Project Live Monitor Screen, Memory Panel & Compatible Session Reuse**
   - Click **📡 Mon** (or auto-expand when `2+` projects run) to view every running/recent Antigravity project in one floating screen — proactively alerting on **🔴 Model Unavailable / Quota / API errors** and **🟡 Stalled** runs, with configurable auto-clear for completed items (`Manual / 1m / 2m / 5m / 15m / 1h`), per-card `✕` / bulk `🧹` clear, draggable positioning + `🧲` snap-back, and click-to-copy of the **full latest Antigravity reply/error report** directly from `transcript_full.jsonl`.
   - Click **🧭 Explore** so the pet autonomously browses your configured folders (`Desktop` + workspace roots) and maintains `knowledge-notebook.md`, and open **🧠 Memory Status** (`/memory`) for a spacious left/right side-docked scrollable panel.
   - Prefers single-conversation reuse + auto `/compact` when `agy` CLI is signed in, automatically falls back to Antigravity App `ConversationService` (auto-cleaning old archived ephemeral pet sessions without affecting local memory), and suppresses timed Auto-Roast while active tasks are running.
   - Use `/compact` (manually or automatically every `N` turns), `/explore`, `/memory`, `/clear` in the inline chat box.

5. **Custom Pet Name & AI Persona Template + Bilingual UI (`EN / 中文`)**
   - Customize your pet's **Name** and **AI Persona** in Settings (`Section 1.3`), complete with a structured starter template and one-click **📋 Copy Persona Template** / **📝 Fill Template** / **🧹 Reset Default** buttons (leaving empty uses the built-in skin persona).
   - Max `200` Energy (`+10` per cup of Coffee in Antigravity theme, or Warm Tea in Classic Dango theme). Spent by interactions (`Chat -5`, `Screen Roast -8`, `Explore -12`, `/compact -4`, `Co-work Ready -3`). Hits `0` -> enters `Blocked` strike state until refilled!
   - Instant English / Simplified Chinese UI & AI prompt switching in Settings.

6. **Local Custom Skin Upload (`PNG` & `4×7` Spritesheets) `(Beta Testing)`**
   - Upload your own transparent `.png` single image OR `*_sheet.png` (`4 cols × 7 rows`) directly in Settings! See **[docs/CUSTOM_SKIN_SPEC.md](docs/CUSTOM_SKIN_SPEC.md)** for full rules *(currently in Beta testing and may have edge-case bugs)*.

---

## ⚡ Quick Start (Windows 10 / 11)

### Option A: One-Click Portable Install (Recommended for Antigravity IDE/CLI Integration)
1. Download and unzip the latest release package (`Antigravity_DesktopPet_v1.0.9_Windows.zip`), or clone this repository.
2. Run in PowerShell:
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File ".\scripts\install-portable.ps1"
   ```
   *(Pass `-Language en` to start directly in English mode: `.\scripts\install-portable.ps1 -Language en`)*
3. The installer automatically:
   - Creates a clean sibling data folder `../Antigravity_DesktopPet_Env/` (keeps your `C:\` clean).
   - Detects Node.js or downloads portable Node.js v22 LTS into `Antigravity_DesktopPet_Env/nodejs/`.
   - Registers hooks & MCP server into `~/.gemini/config/plugins.json`.
   - Compiles `app/AntigravityPet.exe` with `assets/antigravity.ico` using Windows built-in `.NET Framework 4.x csc.exe` (no Visual Studio required!) and launches the pet.

### Option B: Standalone Desktop Launch (No Antigravity Plugin Hooks)
- Double-click **`Start_Antigravity_Pet.bat`** (or run `.\build.ps1 -Launch -SkipTask`).
- If you don't run Antigravity IDE locally, open **Settings (`⚙️`)**, switch Channel to **Custom / Google Gemini Free API Key**, and paste a free Google AI Studio key!

---

## 🎮 Controls & Shortcuts

- **Hover over pod**: Reveals quick bar (`👀 Screen`, `💬 Chat`, `🧭 Explore`, `📡 Mon`, `☕ Coffee/Tea`, `🔬 Pose`, `🍅 Pomo`, `⚙️ Settings`).
- **Left Click**: Jelly bounce & cozy quote.
- **Left Drag**: Smooth physics pendulum tilt & reposition.
- **Right Click**: Quick menu (outfits, mini-activities, roaming toggle, poses, settings, hide, quit).
- **Global Hotkey**: `Win + Alt + P` toggles visibility anytime.
- **HTTP Local API (`127.0.0.1:47821`)**: `/health`, `/control`, `/state`, `/roast`.

---

## 📚 Documentation

- **[简体中文说明书 (README_ZH.md)](README_ZH.md)**
- **[Custom Skin Upload Specification / 自定义形象上传规格 (docs/CUSTOM_SKIN_SPEC.md)](docs/CUSTOM_SKIN_SPEC.md)**
- **[Future Version Roadmap (EN)](ROADMAP.md)** / **[未来更新计划图 (ZH)](ROADMAP_ZH.md)**
- **[Changelog / 更新日志 (CHANGELOG.md)](CHANGELOG.md)**

---

## 🤖 AI-Assisted Development Notice

> **Note**: This project (including pixel-art rendering code, WPF desktop companion, Node.js bridge scripts, hooks, and documentation) was designed and implemented with the assistance of AI tools (**Google Antigravity**).

---

## 📄 License

Released under the [MIT License](LICENSE).
