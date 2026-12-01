# 🗺️ Version Roadmap & Future Release Plan / 未来版本更新计划

**[English & 简体中文双语版本]**

---

## ✅ v1.0.0 — Initial Public Release (Current / 当前版本)

All priority desktop UX fixes, Antigravity branding, local custom skin upload, and bilingual capabilities shipped together in **v1.0.0**:

- **Antigravity Arch Logo Identity**: Brand-new 4-color levitating **Antigravity Logo** default pixel mascot + seamless `antigravity.ico` window/EXE icon (plus toggleable Classic Amber Dango skin).
- **Zero-Blocking Click-Through (`Alpha == 0`)**: Fixed invisible backdrop interception so mouse clicks cleanly pass through all transparent margins around the pet.
- **Compact Scaling & Proportional Bubble Layout**: Tightened `0.6x ~ 2.2x` footprint; pinned speech bubbles directly above the capsule dome with proportional font & width scaling.
- **Center-Pinned Topmost Control Panel**: Settings dialog reliably opens dead-center on screen strictly in front of the pet.
- **Bilingual (`EN / 中文`) UI & AI Prompts**: Instant switching between Simplified Chinese and English across menus, controls, hooks, and AI prompts.
- **Local Custom Skin Upload**: Validated `.png` single-avatar and `4×7 *_sheet.png` multi-state spritesheet import UI + full specification (`docs/CUSTOM_SKIN_SPEC.md`).
- **Multi-Channel AI Engine**: Per-task Antigravity model selectors (`Vision`, `Chat`, `Explore & /compact`), preserved Google AI Studio Free Gemini Key / OpenAI-compatible endpoints, continuous session context + Tea Energy mechanics.

---

## 🌐 v1.1.0 — Online Community Skin Sharing & Download Hub (Next Minor Release)

Planned features deferred cleanly from v1.0.0 core launch:

- **In-App Community Skin Gallery**: Browse creator-shared `.png` and `4×7` spritesheets directly inside the Settings Control Panel with live preview cards, tags, and author attribution.
- **One-Click Download & Verified Integrity Check**: Pull `.png` skins (plus optional `.skin.json` metadata manifest) from a GitHub-backed community index straight into `<EnvRoot>/appdata/skins/` with SHA-256 checksum & size verification.
- **Export / Share Packager**: Bundle your local custom skin + author info + preview thumbnail into a share-ready submission for GitHub PRs or community repositories.

---

## 🎵 v1.2.0 — Rich Animation Packs, GIF/APNG & Cozy Sound Effects

- **Animated GIF / APNG Custom Skin Support**: Frame-accurate playback with hardware click-through masking beyond PNG spritesheets.
- **Optional Tactile SFX Packs**: Subtle retro chimes / tea pour / gentle keyboard clicks on state changes (mute toggle in Settings).
- **Custom Bubble Themes**: Switchable Dark Cosmic Slate, Warm Tea Parchment, and Glassmorphism bubble themes.

---

## 🧩 v1.3.0 — Multi-Monitor Polish & Extensible Plugin Ecosystem

- **Per-Monitor DPI & Multi-Screen Roaming Constraints**: Seamless dragging and edge-aware roaming across mixed-DPI multi-monitor setups.
- **Community Webhook & Custom Tool Cards**: Expose custom pet mood triggers and rich hover cards for third-party scripts and Antigravity MCP extensions.
