---
name: antigravity-pet
description: >-
  Control and interact with Antigravity Desktop Pet (pearlescent aurora levitating Antigravity
  logo pod with Coffee & Quota Energy, or optional Classic Dango Warm Tea pod; 7-pose real-time
  IDE syncing, Multi-Project Live Monitor with error alerts, side scrollable Memory & Notebook
  panel, screen vision roast, autonomous workspace exploration, and custom PNG skin support).
  Activate when the user asks to control the desktop pet, open the project monitor or memory
  panel, switch poses/skins/language, feed coffee or tea, or trigger screen comments.
---

# Antigravity Desktop Pet Control Guide (`v1.0.9`)

- **Local HTTP Control Port**: `http://127.0.0.1:47821`
- **Global Show/Hide Hotkey**: `Win + Alt + P`
- **Isolated Data Folder**: Sibling `<PluginFolder>_Env/`
- **MCP Tools**: Prefer `aibai_status`, `aibai_control`, `aibai_speak`, `aibai_explore_dir`, `aibai_read_doc`, `aibai_get_notebook`, and `aibai_save_notebook` when available.

## Common Control Commands (PowerShell / HTTP)

1. **Check Status (`GET /health`)** (version, pet name, active skin/language, pose, Quota/Tea Energy, and live monitor counts):
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/health" -Method Get
   ```
2. **Switch Pose (`auto` | `idle` | `thinking` | `coding` | `geek` | `ready` | `blocked` | `nap`)**:
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"mode","value":"geek"}' -ContentType "application/json; charset=utf-8"
   ```
3. **Multi-Project Live Monitor (`monitor` | `monitor_show` | `monitor_hide` | `monitor_refresh`)**:
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"monitor"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"monitor_refresh"}' -ContentType "application/json; charset=utf-8"
   ```
4. **Feed Coffee/Tea · Screen Roast · Workspace Explore · Side Memory Panel · `/compact` · Settings**:
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"feed"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"roast"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"explore"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"memory_status"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"compact"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"settings"}' -ContentType "application/json; charset=utf-8"
   ```
5. **Switch Skin (`antigravity` | `classic_dango` | `<custom.png>`) / Language (`en` | `zh`) / Outfit (`auto` | `winter` | `summer` | `none`) / Inline Chat**:
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"skin","value":"antigravity"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"language","value":"en"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"outfit","value":"auto"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"chat","value":"What projects are in my notebook?"}' -ContentType "application/json; charset=utf-8"
   ```
6. **Show Custom Speech Bubble (`POST /roast`)** (omit `title` to use the configured pet name automatically):
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/roast" -Method Post -Body '{"text":"Coffee topped up and ready to co-work!"}' -ContentType "application/json; charset=utf-8"
   ```
