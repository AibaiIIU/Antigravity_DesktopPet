# Changelog / 更新日志

All notable changes to **Antigravity_DesktopPet** will be documented in this file.

## [1.0.0] - 2026-12-01

### Added / 新增
- **Antigravity Arch Logo Default Skin & Icon**: Added a new default 4-color levitating **Antigravity Arch Logo** mascot inside the zero-gravity pod (`antigravity`), plus a matching seamless 64×64 `antigravity.ico` icon and `logo.svg`. Kept `classic_dango` selectable anytime.
- **Local Custom Skin Upload (`PNG` & `4×7` Spritesheets)**: Added skin picker, **Upload PNG** validator (`<= 5 MB`, `32..2048 px`, transparent RGBA PNG, auto-detection of `*_sheet.png` 4×7 grids), folder shortcut, and spec viewer (`docs/CUSTOM_SKIN_SPEC.md`).
- **Bilingual (`English` / `简体中文`) Support**: Full EN/ZH localization across main pet UI, hover bar, context menu, Tea Energy strike prompts, Control Panel, Node AI bridge (`agy-ai-bridge.mjs`), and hook state notifications (`hook-bridge.mjs`).
- **GitHub-Ready Open Source Packaging**: Added bilingual `README.md` / `README_ZH.md`, `ROADMAP.md`, `CUSTOM_SKIN_SPEC.md`, `LICENSE` (MIT), `.gitignore`, and portable installer `scripts/install-portable.ps1`.

### Fixed & Improved / 修复与优化
- **Transparent Area Click-Through Bug**: Removed the faint full-window overlay brush (`alpha = 2`) and marked hidden UI containers `Visibility.Hidden`/`Collapsed`, plus filtered edge alpha noise (`<= 10`) on custom skins so transparent regions pass 100% of mouse clicks to windows underneath.
- **Compact Footprint & Proportional Bubble Scaling**: Tightened scaling multipliers (`1.8 × Scale`), removed oversized minimum width/height floors (`340×370`), wrapped narrow hover bars cleanly, anchored the speech bubble directly above the capsule dome (`VerticalAlignment = Bottom`), and scaled bubble width, padding, and font sizes smoothly with `Scale`.
- **Settings Window Covered Behind Pet**: Control Panel now opens dead-center inside `WorkArea` with `Topmost = true` while temporarily lowering owner `Topmost`, preventing it from ever opening behind the desktop pet.
