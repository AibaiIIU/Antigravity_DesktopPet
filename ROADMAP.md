# 🗺️ Version Roadmap & Future Release Plan

**[English](ROADMAP.md) | [简体中文](ROADMAP_ZH.md)**

```mermaid
flowchart LR
    V10["v1.0.0 Release\nAntigravity Logo + White Pod\nCoffee Quota · Local PNG Skins\nEN/ZH · Click-Through · Center Panel"] --> V101["v1.0.1 Release\nUnified Antigravity White Theme\nSpeech Bubble · Hover Bar · Chat Box\nControl Panel & Modern Typography"]
    V101 --> V102["v1.0.2 Release\nPearlescent Aurora Multi-Tone Pod\nIridescent Cap & Base Trim Strips\nPrism-Gradient Outer UI Borders"]
    V102 --> V103["v1.0.3 Release\nUpdated Antigravity Model List\nPer-Scenario Thinking Effort Picker\nVision & Chat Default to Low"]
    V103 --> V104["v1.0.4 Release\nSkin-Aligned AI Persona Prompts\nCoffee vs Tea Quotes · Champagne Ready"]
    V104 --> V105["v1.0.5 Release\nCustom Pet Name & AI Persona Box\nOne-Click Copy Starter Template\nSide Memory Panel & Ready Timeout"]
    V105 --> V106["v1.0.6 Release\nZero False Celebration on Roast/Explore\nDual-Mode Session + Auto-Archive Cleanup\nTask-Safe Auto-Roast Suppression"]
    V106 --> V107["v1.0.7 Release\nAdded Gemini Helium Model\nUpdated Official Model Catalog\nAll-Plan Low-Effort Defaults"]
    V107 --> V108["v1.0.8 Release\nMulti-Project Live Monitor Screen\nModel-Unavailable Auto-Alert & Auto-Clear\nClick Card to Copy Full Antigravity Report"]
    V108 --> V109["v1.0.9 Current\nFull 19-Action MCP Control Parity\nUpdated Skill Guide & Plugin Metadata\nBilingual Docs & Skin Spec Alignment"]
    V109 --> V11["v1.1.0 Next\nOnline Community Skin Hub\nGallery · SHA-256 One-Click Install\nCreator Share Packager"]
    V11 --> V12["v1.2.0 Planned\nGIF / APNG Animated Skins\nCozy Sound Effects (SFX)\nSwitchable Bubble Themes"]
    V12 --> V13["v1.3.0 Future\nPer-Monitor Mixed-DPI Polish\nCommunity Webhooks & Tool Cards\nMCP Extension API"]
```

---

## ✅ v1.0.9 — Full MCP Control Parity, Skill Guide & Docs Polish (Current)

Aligned companion tooling, agent skills, and documentation with every capability introduced through `v1.0.8`:

- **Full 19-Action MCP Server (`scripts/aibai-mcp-server.mjs`)**: Added `monitor` / `monitor_show` / `monitor_hide` / `monitor_refresh`, `memory_status`, `outfit`, `play`, and `chat` to `aibai_control` alongside `skin` / `language`; `aibai_speak` now defaults to the configured `PetName` when `title` is omitted.
- **Skill Guide, Plugin Manifest & Bilingual Docs**: Updated `skills/antigravity-pet/SKILL.md`, `plugin.json`, `README.md` / `README_ZH.md` hover-bar docs (`📡 Mon` / `☕ Coffee/Tea`), and `docs/CUSTOM_SKIN_SPEC.md`.

---

## ✅ v1.0.8 — Multi-Project Live Monitor Screen & Model-Unavailable Alerts

Added real-time visibility across parallel Antigravity projects so silent model-unavailable or API errors are never missed:

- **Zero-Spawn Live Project Monitor (`ProjectMonitorWindow` + `AntigravityMonitorService`)**: Directly polls active/recent Antigravity conversations (`ConversationService` + `transcript.jsonl`), pins errors (**`🔴 Model Unavailable`**, **`🟠 Retrying`**, **`🔴 Error Stopped`**, **`🟡 Stalled`**) to the top, auto-alerts via pet bubble + highlighted floating screen even while minimized, and supports draggable positioning + `🧲` re-docking.
- **Smart Completed-Item Cleanup & Full Report Copy**: Configurable auto-clear timer for completed cards (`Manual / 1m / 2m / 5m / 15m / 1h`), per-card `✕` / bulk `🧹` clear + `👁️` restore (keeps original chats intact), and click-to-copy of the **full un-truncated latest Antigravity reply or error log** from `transcript_full.jsonl`.

---

## ✅ v1.0.7 — Gemini Helium & Updated Antigravity Model Catalog

Synced the Antigravity-channel model catalog with the latest official release (`https://antigravity.google/docs/models.md`, leaving Section 6 External API unchanged):

- **Added `Gemini Helium` (`gemini-helium`)**: Full `Low / Medium / High / XHigh` thinking effort support, refreshed model labels & Orchestrator options, `[Helium·*]` reply badges, and defensive `gemini-4-helium*` normalization.
- **All-Plan Fresh-Install Defaults**: Defaulted Chat and Explore to `gemini-helium-low` while keeping Vision at `gemini-4-hydrogen-low` (existing personal `config.json` files stay untouched).

---

## ✅ v1.0.6 — Ephemeral Hook Fix, Dual-Mode Session & Task-Safe Auto-Roast

Hardened background session handling, eliminated unwanted interruptions during active coding tasks, and kept local conversation logs clutter-free:

- **Ephemeral Hook Suppression (`hook-bridge.mjs` + `agy-ai-bridge.mjs` + `/roast` guard)**: Registered ephemeral pet turns in `ephemeral-convs.json` and filtered them in `isEphemeralPetHook` so Screen Roast, Explore, Chat, and `/compact` never trigger false `🏆 Done!` (`PetState.Ready`) celebrations.
- **Dual-Mode Compatible Session Reuse & Auto-Archive Cleanup**: Prefers single-session `agy` CLI reuse with automatic `/compact` and context rollover when signed in; falls back smoothly to Antigravity App HTTP `ConversationService` while periodically purging >2-minute-old archived ephemeral pet conversations.
- **Task-Safe Auto-Roast Guard**: Timed periodic screen roasts skip and reset their cooldown timer while main Antigravity tasks or pet bridges are active.

---

## ✅ v1.0.5 — Custom Pet Name, Persona Template, Side Memory Panel & Ready Auto-Idle

Empowered users to personalize their companion's identity and browse full memory logs smoothly:

- **Custom Pet Name & Multi-Line AI Persona (`Section 1.3`)**: Added a `PetName` field and custom persona editor (`CustomPersona`) in Settings, wired into startup bubbles, chat headers, `/health` (`customPersonaEnabled`), and all `scripts/agy-ai-bridge.mjs` AI prompts (`getPersonaProfile`).
- **One-Click Copy Persona Template**: Added a structured bilingual/skin-aware starter persona template (`BuildPersonaTemplate`) with **📋 Copy Persona Template** (one-click clipboard copy), **📝 Fill Template**, and **🧹 Reset Default** actions.
- **Side-Docked Scrollable Memory Panel & Auto-Idle Timeout**: Upgraded `/memory` to a spacious side-docked scrollable `MemoryStatusWindow` and added automatic celebration timeout (`Ready -> Idle`).

---

## ✅ v1.0.4 — Skin-Aligned AI Persona & Champagne Celebration

Aligned conversational AI personality, click quotes, and celebration copy cleanly with each pod world (leaving Beta features untouched):

- **Skin-Specific AI Persona & Idle Quotes**: Split AI system prompts (`getPersonaProfile` in `scripts/agy-ai-bridge.mjs`), fallback notices, startup bubbles, and idle click quotes (`GetIdleQuotes()`) so `Antigravity` speaks with its **Pearlescent Aurora Pod + Coffee & Quota** voice while `classic_dango` retains its cozy **Warm Tea Pod + Warm Tea** voice.
- **Unified Champagne Celebration**: Unified the task-completion (`Ready` / `Stop` hook) celebration message to **champagne** (`🥂✨`) across both skins.

---

## ✅ v1.0.3 — Updated Antigravity Models & Low Thinking Defaults

Refined Antigravity-channel model selection for better speed, quota efficiency, and alignment with live `agy models`:

- **Latest Antigravity Model Families & Effort Selector**: Updated the picker to `Gemini 4 Hydrogen`, `Gemini 4 Neon`, `Gemini 4 Carbon`, `Claude Sonnet 5.5`, `Claude Opus 5.5`, and `Orchestrator` tiers, adding a dedicated **Thinking Effort (`Low / Medium / High / XHigh`)** dropdown per scenario (automatically clamped for `Carbon / Claude 5.5` and locked for fixed `Orchestrator` models).
- **Low Thinking Defaults**: Defaulted Vision (`gemini-4-hydrogen-low`), Chat (`gemini-4-neon-low`), and Explore (`gemini-4-neon-low`) to `Low` thinking effort without changing Section 6 External OpenAI-compatible API settings.

---

## ✅ v1.0.2 — Pearlescent Aurora Pod & Prism-Gradient UI

Elevated the Antigravity visual identity from flat white into an expressive **Pearlescent Aurora** multi-tone aesthetic:

- **Sculpted 5-Tone Pearlescent Stasis Pod**: Replaced flat whites with twilight sapphire outlines, glacier periwinkle bevels, cloud porcelain midtones, pearl-ice highlights, and pure-white specular rims, finished with iridescent cyan-periwinkle-orchid-mint trim strips along the cap seam and base rim.
- **Prism-Gradient Outer Borders & Layered Surfaces**: Added luminous pearl-lavender gradient fills and colorful prism-aurora borders (`#38BDF8 -> #6366F1 -> #A855F7 -> #34D399`) to the speech bubble, hover quick bar & buttons, inline chat box, and Control Panel header card/surfaces, plus live skin-switch theme updates via HTTP `/control`.

---

## ✅ v1.0.1 — Unified Antigravity White UI Theme

Polished the full Antigravity visual experience so every floating widget and settings window matches the white stasis pod:

- **Unified Light/White Surfaces & Typography**: Updated speech bubbles (`#F8FFFFFF` + Google Blue titles + soft card shadow), hover quick action bar (`#F1F3F4` controls), inline chat input box, context menu, and Control Panel (`#F8F9FA` + white header card + crisp `Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI` font stack) to match the Antigravity white identity while preserving the retro warm-tea theme on `classic_dango` with live preview switching.

---

## ✅ v1.0.0 — Initial Public Release

All priority desktop UX fixes, Antigravity visual identity, local custom skin upload, and bilingual capabilities shipped together in **v1.0.0**:

- **Antigravity Arch Logo, Pure-White Pod & Coffee Quota Theme**: Default 4-color levitating **Antigravity Arch Logo** mascot inside a dedicated pearl-white stasis pod powered by **Coffee & Quota Energy** (`antigravity`), cleanly separated from the retro brown **Warm Tea & Tea Energy** pod of `classic_dango`. Includes seamless 64×64 `antigravity.ico` and `logo.svg`.
- **Upgraded Thinking Hand & Skin-Specific Engineering Poses**: Redesigned `Thinking` with asymmetric pondering brows and a contrasting multi-finger chin-stroking hand (`🤔` style); upgraded `GeekLab` for `antigravity` into a colorful levitating building-block castle + green chalkboard mathematical formula analysis, while preserving the exclusive **Oscilloscope + Optical Lens Lab** on `classic_dango` (with expanded Antigravity hook triggers on file creation, commands, search, planning, and workspace explore).
- **Zero-Blocking Click-Through (`Alpha == 0`) & Winter Hat Clearance**: Removed invisible backdrop interception, filtered custom skin alpha edge noise (`<= 10`), and clamped winter beanie / hard hat clearance strictly inside the glass chamber headroom (`>= glassY + 2`).
- **Compact Scaling & Proportional Bubble Layout**: Tightened `0.6x ~ 2.2x` footprint; speech bubbles stay pinned directly above the capsule dome with proportional font and width scaling.
- **Center-Pinned Topmost Control Panel**: Settings window opens dead-center inside `WorkArea` strictly above the pet (`Topmost`).
- **Bilingual (`EN / 中文`) UI & AI Prompts**: Instant switching between English and Simplified Chinese across controls, menus, hooks, and AI prompts.
- **Local Custom Skin Upload**: Validated `.png` single-avatar and `4×7 *_sheet.png` multi-state spritesheet import UI + full specification ([docs/CUSTOM_SKIN_SPEC.md](docs/CUSTOM_SKIN_SPEC.md)).
- **Multi-Channel AI Engine**: Independent Antigravity model pickers per task (`Vision`, `Chat`, `Explore & /compact`), plus Google AI Studio Free Gemini API / OpenAI-compatible endpoints.

---

## 🌐 v1.1.0 — Online Community Skin Sharing & Download Hub

- **In-App Community Skin Gallery**: Browse creator-shared `.png` and `4×7` spritesheets directly inside the Control Panel with preview cards, tags, and author attribution.
- **One-Click Download & Integrity Verification**: Install community `.png` skins (plus optional `.skin.json` manifest) straight into `<EnvRoot>/appdata/skins/` with size checks and SHA-256 verification.
- **Creator Share Packager**: Export a local skin with preview thumbnail and metadata ready for GitHub PR submission.

---

## 🎵 v1.2.0 — Rich Animation Packs, GIF/APNG & Sound Effects

- **Animated GIF / APNG Custom Skin Support**: Frame-accurate playback with hardware click-through masking beyond PNG spritesheets.
- **Optional Cozy SFX Packs**: Subtle chimes, coffee/tea pour audio cues, and soft key clicks on state changes (with mute toggle).
- **Custom Bubble Themes**: Switchable Cosmic White Slate, Warm Tea Parchment, and Dark Glassmorphism speech bubbles.

---

## 🧩 v1.3.0 — Multi-Monitor Polish & Extensible Plugin Ecosystem

- **Per-Monitor DPI & Multi-Screen Roaming**: Seamless dragging and edge-aware roaming across mixed-DPI multi-monitor setups.
- **Custom Webhooks & MCP Tool Cards**: Allow third-party scripts and MCP servers to register custom pet mood triggers and interactive cards.
