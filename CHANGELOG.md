# Changelog / 更新日志

All notable changes to **Antigravity_DesktopPet** will be documented in this file.

## [1.0.9] - 2026-12-26

### Improved / 优化
- **Full MCP Control Tool Parity (`scripts/aibai-mcp-server.mjs`)**: Expanded `aibai_control` action enum to cover all **19** desktop pet `/control` actions — adding Multi-Project Live Monitor controls (`monitor`, `monitor_show`, `monitor_hide`, `monitor_refresh`), Side Memory & Notebook panel (`memory_status`), seasonal outfits (`outfit`), idle entertainment cycling (`play`), inline chat (`chat`), plus `skin` and `language`. Updated `aibai_speak` to automatically inherit the configured `PetName` when `title` is omitted, refreshed `aibai_status` telemetry description (Quota/Tea Energy + monitor counts), and standardized English error messages.
- **Updated Skill Guide, Plugin Metadata & Docs**: Refreshed `skills/antigravity-pet/SKILL.md`, `plugin.json`, bilingual `README.md` / `README_ZH.md` (adding `📡 Mon` / `📡屏` & `☕ Coffee/Tea` to the hover quick bar list), and `docs/CUSTOM_SKIN_SPEC.md` (`v1.0.x` wording + Quota/Tea Energy alignment).

## [1.0.8] - 2026-12-26

### Added / 新增
- **Multi-Project Live Process Monitor Screen (`ProjectMonitorWindow` + `AntigravityMonitorService`)**: Added a zero-spawn native C# floating dashboard that polls all active & recent Antigravity conversations across projects (`ConversationService` + tail-reading each conversation's `transcript.jsonl`), displaying each project's live status, active model badge, latest tool/step progress, and priority-pinned alerts (**`🔴 Model Unavailable / Rate Limited`**, **`🟠 Retrying / Error`**, **`🔴 Error Stopped`**, **`🟡 Quiet / Stalled`**).
- **Proactive Error Alerting & Multi-Project Auto-Open**: Even when closed, silently checks every 12s (5s when open + instant refresh on `hook-bridge.mjs` events); pops an urgent pet bubble + highlights the monitor screen (without stealing focus) on new model-unavailable or conversation errors, displays a red `📡!N` badge on the hover bar, and optionally auto-expands when `2+` projects run simultaneously. Supports dragging the header to pin anywhere + `🧲` snap-back beside the pet.
- **Completed-Card Auto-Clear, Single Dismiss (`✕`), Bulk Clear (`🧹`) & Restore (`👁️`)**: Completed (`Idle / Ready`) cards auto-clear from the monitor view after a configurable timer (`MonitorAutoHideIdleMin`: Manual / 1m / 2m / 5m default / 15m / 1h — never deletes original Antigravity conversations and never auto-hides errors/running tasks).
- **One-Click Copy Full Antigravity Report (`ReadLatestFullReport`)**: Clicking any monitor card reads the un-truncated latest `PLANNER_RESPONSE.content` (or full `ERROR_MESSAGE` log) directly from `transcript_full.jsonl` / `transcript.jsonl` to clipboard with character-count confirmation.

## [1.0.7] - 2026-12-20

### Updated / 更新
- **Added `Gemini Helium` & Refreshed Official Antigravity Model Catalog (`Section 2.1 ~ 2.3`)**: Synced the Control Panel model selector with the latest official Antigravity models (`https://antigravity.google/docs/models.md`), adding **`Gemini Helium` (`gemini-helium`)** with full `Low / Medium / High / XHigh` thinking effort support, refreshing labels & Orchestrator options (`Orchestrator Neon` / `Orchestrator Carbon`), and updating fresh-install defaults for **Chat** and **Explore** to `gemini-helium-low` (all-plan compatible, preserving existing user configs).
- **Bridge Badge & Model Normalization (`scripts/agy-ai-bridge.mjs`)**: Added `[Helium·*]` reply badges (`shortModelBadge`) and defensive `gemini-4-helium*` -> `gemini-helium*` normalization (`normalizeAgyModel`). *Section 6 External OpenAI-compatible API settings remain unchanged.*

## [1.0.6] - 2026-12-13

### Added & Improved / 新增与优化
- **Dual-Mode Compatible Session Manager + Auto `/compact` (`scripts/agy-ai-bridge.mjs`)**: When `agy` CLI is available and signed in on `PATH`, reuses a single persistent pet conversation (`--conversation`, tracked in `pet-session.json`), triggers `/compact` automatically upon reaching `CompactThreshold`, and seamlessly rolls over with local `session-context.json` + `knowledge-notebook.md` if context limits are hit. Automatically falls back to the Antigravity App HTTP `ConversationService` (with a 10-minute cooldown cache) when `agy` CLI is unavailable or unsigned.
- **Automatic Cleanup of Stale Archived Pet Sessions (`cleanupOldArchivedPetConversations`)**: Throttled background cleanup removes archived conversations tagged `antigravity-pet-ephemeral` / `aibai-pet-ephemeral` older than 2 minutes via `ListConversations(includeArchived: true)` + `DeleteConversation`, preserving user chats and all local pet memory.

### Fixed / 修复
- **Zero False Celebration After Screen Roast / Explore / Chat**: Tracked ephemeral pet conversations in `ephemeral-convs.json`, filtered them out cleanly in `scripts/hook-bridge.mjs` (`isEphemeralPetHook`), and added a 6-second `/roast` post-bubble guard in `AntigravityPet.cs` so ephemeral background completions never trigger false `🏆 Done!` (`PetState.Ready`) celebrations or duplicate quota deductions.
- **Task-Safe Auto-Roast Suppression (`CheckPeriodicAutoRoast`)**: Timed periodic screen roasts now detect active Antigravity tasks (`_agentTaskActive`), in-flight bridge calls (`_petBridgeInFlight`), and open busy UI panels — skipping and resetting `_lastAutoAiRoastUtc` cleanly if the timer elapses during a task.

## [1.0.5] - 2026-12-13

### Added / 新增
- **Custom Pet Name & Custom AI Persona with One-Click Copy Template (`Section 1.3`)**: Added a Pet Name input (`PetName`) and multi-line Custom AI Persona box (`CustomPersona`) in the Control Panel, along with a structured bilingual/skin-aware starter persona template (`BuildPersonaTemplate`) and three action buttons: **📋 Copy Persona Template** (one-click clipboard copy), **📝 Fill Template**, and **🧹 Reset Default**.
- **End-to-End Name & Persona Prompt Injection**: Wired `PetName` and `CustomPersona` into startup greetings, fallback bubble titles, HTTP `/health` telemetry (`customPersonaEnabled`), and all `scripts/agy-ai-bridge.mjs` AI prompts (`getPersonaProfile`) plus chat reply headers.
- **Side-Docked Scrollable Memory & Notebook Panel (`MemoryStatusWindow`)**: Upgraded **🧠 Memory Status** (`/memory`) from a tiny overhead bubble into a spacious floating card docked left or right beside the pet based on available `WorkArea` space, showing full non-truncated overview metrics, compacted memory, active turns, and Knowledge Notebook with scrollable text selection and header actions (**🔄 Refresh**, **📋 Copy**, **✕ / Esc**).

### Improved & Fixed / 优化与修复
- **Auto-Idle After Celebration (`PetState.Ready`)**: Added automatic expiration (`EnterReadyState`) so celebration poses smoothly return to `Idle` after **12 seconds** on task completion or Pomodoro completion and **8 seconds** after feeding coffee/tea (explicit manual `Ready` pose lock still stays active until unlocked).

## [1.0.4] - 2026-12-06

### Improved & Fixed / 优化与修复
- **Skin-Aligned AI Persona & Idle Quotes**: Added `getPersonaProfile` in `scripts/agy-ai-bridge.mjs` and `GetIdleQuotes()` in `AntigravityPet.cs` so AI system prompts (Explore, Screen Roast, Desktop Chat, and External API), fallback notices, startup bubbles, and idle click quotes dynamically match the active skin (`Antigravity` pearlescent aurora pod + coffee & Quota persona vs. `classic_dango` retro warm-tea brown pod + warm tea & Tea Energy persona).
- **Unified Champagne Celebration on Task Completion**: Unified the task-completion celebration message (`Ready` / `Stop` hook in `hook-bridge.mjs` and `AntigravityPet.cs`) to raising a trophy & **champagne** (`🥂✨`) across both skins.

## [1.0.3] - 2026-12-02

### Improved / 优化
- **Updated Antigravity Model List & Thinking Effort Controls (Antigravity Channel Only)**: Updated the Control Panel model catalog to match live Antigravity CLI models (`Gemini 4 Hydrogen`, `Gemini 4 Neon`, `Gemini 4 Carbon`, `Claude Sonnet 5.5`, `Claude Opus 5.5`, and `Orchestrator Neon/Argon/Carbon`) and added a dedicated **Thinking Effort** (`Low / Medium / High / XHigh`) selector beside each scenario (`2.1 Vision`, `2.2 Chat`, `2.3 Explore & /compact`). *External OpenAI-compatible API settings in Section 6 remain unchanged.*
- **Low Thinking Defaults & Bridge Upgrades**: Defaulted Vision (`gemini-4-hydrogen-low`), Chat (`gemini-4-neon-low`), and Explore (`gemini-4-neon-low`) to `Low` thinking effort for snappy replies and lower quota burn; updated `agy-ai-bridge.mjs` with legacy model migration (`gemini-4-hydrogen-tiered-high` / `gemini-4-argon-high` -> `Low`), `Effort`-aware reply badges (e.g., `[Hydrogen·Low]`, `[Neon·Low]`), and `xhigh` clamping (`Carbon / Claude 5.5` cap at `High`, `Orchestrator` disables custom effort).

## [1.0.2] - 2026-12-02

### Improved / 优化
- **Pearlescent Aurora Stasis Pod Multi-Tone Shading**: Upgraded the Antigravity stasis capsule pixel palette (`AibaiSpriteRenderer`) from flat white to a sculpted 5-step analogous pearlescent ramp (twilight sapphire outline, glacier periwinkle bevel shadow, cloud porcelain midtone, luminous pearl-ice highlight, and pure-white specular rim) plus iridescent cyan-periwinkle-orchid-mint trim strips along the cap seam and base rim.
- **Prism-Gradient Outer Borders & Layered UI Surfaces**: Upgraded the Antigravity UI (`AuroraTheme`) with pearl-lavender diagonal/horizontal gradient fills and colorful prism-aurora outer borders (`#38BDF8 -> #6366F1 -> #A855F7 -> #34D399`) across the speech bubble, hover quick action bar & buttons, inline chat input box & Send button, and the Control Panel (status header card, window surface, buttons, and inputs). Added live theme refresh when switching skins via HTTP `/control`.

## [1.0.1] - 2026-12-02

### Improved / 优化
- **Unified Antigravity White UI Theme & Typography**: Unified the clean light/white Antigravity theme across all floating surfaces when using the `antigravity` (or custom) skin — including the **speech bubble** (pearl white `#F8FFFFFF` card, Google Blue `#1A73E8` title, slate `#202124` body, soft shadow), **hover quick action bar** & buttons (`#F1F3F4` surface, `#DADCE0` border), **inline chat input bar** (white shell, Google Blue border & Send button), **context menu font**, and the **Control Panel** (`#F8F9FA` background, white header card, light textboxes, Google Blue accent labels & Save button, and `Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI` typography).
- **Live Skin-Switch Preview in Control Panel**: Switching between `Antigravity` and `Classic Dango` in Settings dynamically previews either the pure-white Antigravity Control Panel or the original retro warm-tea dark brown Control Panel without losing the classic theme for `classic_dango`.

## [1.0.0] - 2026-12-01

### Added / 新增
- **Antigravity Arch Logo Default Skin, White Stasis Pod & Coffee Quota Theme**: Added a dedicated pure-white sci-fi capsule with the 4-color levitating **Antigravity Arch Logo** mascot, powered by **Coffee & Quota Energy** (`antigravity`), kept cleanly separated from the retro brown pod (`Warm Tea & Tea Energy`) of `classic_dango`. Generated matching seamless 64×64 `antigravity.ico` and `logo.svg`.
- **Upgraded Thinking Hand & Distinct Skin Engineering Poses**: Redesigned `Thinking` pose with asymmetric pondering brows and a contrasting multi-finger chin-stroking hand; introduced the colorful levitating building-block castle + green chalkboard chalk formula analysis `GeekLab` for `antigravity`, while keeping the original **Oscilloscope + Optical Lens Lab** `GeekLab` exclusive to `classic_dango` (with expanded hook triggers so building/creating/planning also activate it).
- **Local Custom Skin Upload (`PNG` & `4×7` Spritesheets)**: Added skin picker, **Upload PNG** validator (`<= 5 MB`, `32..2048 px`, transparent RGBA PNG, auto-detection of `*_sheet.png` 4×7 grids), folder shortcut, and spec viewer (`docs/CUSTOM_SKIN_SPEC.md`).
- **Bilingual (`English` / `简体中文`) Support**: Full EN/ZH localization across main pet UI, hover bar, context menu, Quota/Tea strike prompts, Control Panel, Node AI bridge (`agy-ai-bridge.mjs`), and hook state notifications (`hook-bridge.mjs`).
- **GitHub-Ready Open Source Packaging**: Added bilingual `README.md` / `README_ZH.md` (with explicit AI-assisted development attribution), `ROADMAP.md` / `ROADMAP_ZH.md`, `CUSTOM_SKIN_SPEC.md`, `LICENSE` (MIT), `.gitignore`, and portable installer `scripts/install-portable.ps1`.

### Fixed & Improved / 修复与优化
- **Summer Sunglasses vs. Raised Cup/Trophy Layering**: Moved held foreground props (raised `Ready` golden trophy shifted clear to `cx + 9`, `Idle` coffee/tea cup + rising steam, Rubik's cube, hotpot, headphones, GameBoy, and `Thinking` multi-finger hand) into a post-outfit foreground pass (`DrawForegroundHeldProps`) so summer sunglasses and scarves never overlap or block them.
- **Beta Testing Notices (UI & Docs)**: Marked **Local Custom Skin Upload** and **External API / Custom OpenAI-Compatible Endpoint (`Channel 2`)** as **Beta / Testing** across Settings UI, `README.md`, `README_ZH.md`, and `docs/CUSTOM_SKIN_SPEC.md`.
- **Winter Hat Top-Cap Clipping**: Clamped the knit winter beanie, pom-pom, and engineering hard hat strictly inside the glass chamber headroom (`>= glassY + 2`).
- **Transparent Area Click-Through Bug**: Removed the faint full-window overlay brush (`alpha = 2`) and marked hidden UI containers `Visibility.Hidden`/`Collapsed`, plus filtered edge alpha noise (`<= 10`) on custom skins so transparent regions pass 100% of mouse clicks to windows underneath.
- **Compact Footprint & Proportional Bubble Scaling**: Tightened scaling multipliers (`1.8 × Scale`), removed oversized minimum width/height floors (`340×370`), wrapped narrow hover bars cleanly, anchored the speech bubble directly above the capsule dome (`VerticalAlignment = Bottom`), and scaled bubble width, padding, and font sizes smoothly with `Scale`.
- **Settings Window Covered Behind Pet**: Control Panel now opens dead-center inside `WorkArea` with `Topmost = true` while temporarily lowering owner `Topmost`, preventing it from ever opening behind the desktop pet.
