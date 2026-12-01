# 🚀 Antigravity_DesktopPet (v1.0.0)

**[English](README.md) | [简体中文](README_ZH.md)**

A lightweight, native Windows WPF desktop companion built for **Google Antigravity** (CLI & IDE workflows) — featuring the levitating 4-color **Antigravity Arch Logo** mascot inside a zero-gravity retro capsule, pixel-accurate transparent click-through, per-task AI model routing, autonomous workspace notebook memory, and custom local PNG / spritesheet skin uploads.

![Antigravity Logo Preview](assets/antigravity_spritesheet.png)

---

## ✨ Key Features (v1.0.0)

1. **Official Antigravity Logo Skin & Built-In Pixel States**
   - Default character inspired by the **Antigravity CLI / IDE 4-color levitating arch** alongside a switchable **Classic Amber Dango** skin.
   - **7 Reactive States**:
     - `Idle` — Rotating mini-activities (sipping warm tea, solving a Rubik's cube, cyber hotpot, headphones music, retro handheld) + optional desktop roaming.
     - `Thinking` — Hand-on-chin daydream pose with pulsing `?` / 💡 thought cloud bubbles.
     - `Coding` — Holo-glasses + dual floating cyan code terminals & keyboard.
     - `GeekLab` — Engineering hard hat + live oscilloscope + optical lens bench.
     - `Ready` — Trophy & celebration stars on task completion.
     - `Blocked` — Smoke, mini-ghost, and flipped keyboard (also triggered automatically when Tea Energy hits `0`!).
     - `Nap` — Cozy sleep (`Zzz`) after 6 minutes of idle.
   - **Seasonal Outfits**: Knit winter beanie + scarf + snowfall (`winter`), cool shades (`summer`), calendar auto (`auto`), or clean (`none`).

2. **True Transparent Click-Through & Proportional Bubble Layout**
   - True zero-alpha DWM click-through outside the pet silhouette — transparent margins never block mouse clicks to underlying windows.
   - Speech bubbles stay anchored directly above the capsule and scale proportionally with the `0.6x ~ 2.2x` pet slider.
   - Settings Control Panel always opens dead-center on screen and strictly above the pet (`Topmost`).

3. **Zero-Key Antigravity Model Routing OR Free Gemini / Custom OpenAI API**
   - **Channel 1 — Reuse Local Antigravity Quota (Keyless)**: Independently choose exact models per scenario inside Settings (`Vision Roast`, `Desktop Chat`, `Workspace Explore & /compact`). Ephemeral sessions default to `archive` cleanup (zero sidebar clutter).
   - **Channel 2 — Google AI Studio Free Gemini Key / OpenAI-Compatible Endpoints**: Plug in a free Google Gemini API key (`gemini-2.5-flash`), DeepSeek, OpenRouter, or any OpenAI-compatible API without consuming Antigravity quota.
   - **Channel 3 — Offline Local Mode**: Instant window-title awareness with 0 quota usage.

4. **Continuous Session Memory & Autonomous Knowledge Notebook**
   - Click **🧭 Explore** so the pet autonomously browses your configured folders (`Desktop` + workspace roots) and maintains `knowledge-notebook.md`.
   - Use `/compact` (manually or automatically every `N` turns), `/explore`, `/memory`, `/clear` in the inline chat box.

5. **Tea Energy Mechanics & Bilingual UI (`EN / 中文`)**
   - Max `200` Tea Energy (`+10` per warm tea cup). Spent by interactions (`Chat -5`, `Screen Roast -8`, `Explore -12`, `/compact -4`, `Co-work Ready -3`). Hits `0` -> enters `Blocked` strike state until fed!
   - Instant English / Simplified Chinese UI & AI prompt switching in Settings.

6. **Local Custom Skin Upload (`PNG` & `4×7` Spritesheets)**
   - Upload your own transparent `.png` single image OR `*_sheet.png` (`4 cols × 7 rows`) directly in Settings! See **[docs/CUSTOM_SKIN_SPEC.md](docs/CUSTOM_SKIN_SPEC.md)** for full rules.

---

## ⚡ Quick Start (Windows 10 / 11)

### Option A: One-Click Portable Install (Recommended for Antigravity IDE/CLI Integration)
1. Download and unzip the latest release package (`Antigravity_DesktopPet_v1.0.0_Windows.zip`), or clone this repository.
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

- **Hover over pod**: Reveals quick bar (`👀 Screen`, `💬 Chat`, `🧭 Explore`, `☕ Tea`, `🔬 Pose`, `🍅 Pomo`, `⚙️ Settings`).
- **Left Click**: Jelly bounce & cozy quote.
- **Left Drag**: Smooth physics pendulum tilt & reposition.
- **Right Click**: Quick menu (outfits, mini-activities, roaming toggle, poses, settings, hide, quit).
- **Global Hotkey**: `Win + Alt + P` toggles visibility anytime.
- **HTTP Local API (`127.0.0.1:47821`)**: `/health`, `/control`, `/state`, `/roast`.

---

## 📚 Documentation

- **[简体中文说明书 (README_ZH.md)](README_ZH.md)**
- **[Custom Skin Upload Specification / 自定义形象上传规格 (docs/CUSTOM_SKIN_SPEC.md)](docs/CUSTOM_SKIN_SPEC.md)**
- **[Future Version Roadmap / 未来更新计划 (ROADMAP.md)](ROADMAP.md)**
- **[Changelog / 更新日志 (CHANGELOG.md)](CHANGELOG.md)**

---

## 📄 License

Released under the [MIT License](LICENSE).
