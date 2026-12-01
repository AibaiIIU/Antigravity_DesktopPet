# 🗺️ Version Roadmap & Future Release Plan

**[English](ROADMAP.md) | [简体中文](ROADMAP_ZH.md)**

```mermaid
flowchart LR
    V10["v1.0.0 Current\nAntigravity Logo + White Pod\nCoffee Quota · Local PNG Skins\nEN/ZH · Click-Through · Center Panel"] --> V11["v1.1.0 Next\nOnline Community Skin Hub\nGallery · SHA-256 One-Click Install\nCreator Share Packager"]
    V11 --> V12["v1.2.0 Planned\nGIF / APNG Animated Skins\nCozy Sound Effects (SFX)\nSwitchable Bubble Themes"]
    V12 --> V13["v1.3.0 Future\nPer-Monitor Mixed-DPI Polish\nCommunity Webhooks & Tool Cards\nMCP Extension API"]
```

---

## ✅ v1.0.0 — Initial Public Release (Current)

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
