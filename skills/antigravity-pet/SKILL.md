---
name: antigravity-pet
description: >-
  Control and interact with Antigravity Desktop Pet (levitating Antigravity logo pod with
  real-time IDE pose syncing, Tea Energy, screen vision roast, autonomous workspace exploration,
  and custom PNG skin support). Activate when the user asks to control the desktop pet, switch
  poses, feed tea, or trigger screen comments.
---

# Antigravity Desktop Pet Control Guide

- **Local HTTP Control Port**: `http://127.0.0.1:47821`
- **Global Show/Hide Hotkey**: `Win + Alt + P`
- **Isolated Data Folder**: Sibling `<PluginFolder>_Env/`

## Common Control Commands (PowerShell)

1. **Check Status (`GET /health`)**:
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/health" -Method Get
   ```
2. **Switch Pose (`auto` | `idle` | `thinking` | `coding` | `geek` | `ready` | `blocked` | `nap`)**:
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"mode","value":"geek"}' -ContentType "application/json; charset=utf-8"
   ```
3. **Feed Tea / Screen Roast / Explore / Open Settings**:
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"feed"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"roast"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"explore"}' -ContentType "application/json; charset=utf-8"
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"settings"}' -ContentType "application/json; charset=utf-8"
   ```
4. **Show Custom Speech Bubble (`POST /roast`)**:
   ```powershell
   Invoke-RestMethod -Uri "http://127.0.0.1:47821/roast" -Method Post -Body '{"title":"🚀 Antigravity","text":"Hello from your desktop pet!"}' -ContentType "application/json; charset=utf-8"
   ```
