# Xefww ConfigEditor (Apex Legends PC)

A real Windows desktop app (not browser) for applying a highly optimized, competitive Apex Legends config.

**Repo:** https://github.com/Cg231/Xefww-ConfigEditor

## Features
- **Desktop app** (WinForms, no browser)
- **Auto-find game & config** (detects `r5apex.exe` and `Saved Games\Respawn\Apex\local`) or manually add your game folder/exe
- **Launch Apex from the app** (applies config, then launches)
- **Auto-apply when Apex launches** (watcher detects `r5apex` and reapplies config)
- **Config lock** (sets `videoconfig.txt` to read-only after apply)
- **Backup/restore** original config files
- **Save/load profiles** (JSON)
- Presets: **Competitive / Potato (Recommended)**, **Balanced**, **Ultra**

## Quick Install (Send to Friends)
1. Download the installer package from the latest GitHub Release.
2. Run `Setup.bat`.
3. Follow the install wizard.
4. Open **Xefww ConfigEditor** from Desktop/Start Menu.

> The installer can also download the latest app from GitHub Releases automatically.

## How to Use
1. Open Xefww ConfigEditor.
2. Click **Auto-Find Game & Config** (or browse to your Apex game folder / `r5apex.exe`).
3. Choose **Competitive / Potato** preset.
4. Click **APPLY CONFIG TO GAME**.
5. Click **LAUNCH APEX LEGENDS** (or keep auto-apply ON and launch normally).
6. Keep **Auto-apply config when Apex launches** enabled.

## Recommended Launch Options (Steam / EA App)
```txt
+fps_max 0 -novid -dev +exec autoexec.cfg
```

## Competitive Preset (Xefww) — All Settings Explicit

### Display & Resolution
- **Resolution mode:** Native (options: Native / Stretched / Custom)
- **Stretched resolution support:** Off by default (options: 4:3, 5:4, 16:10 e.g. 1440x1080, 1280x1024, 1680x1050)
- **Display Mode:** Fullscreen (options: Fullscreen / Borderless / Windowed)
- **Adaptive Resolution / Dynamic Resolution:** Off
- **Target FPS / Adaptive Resolution FPS Target:** 0
- **FPS Cap:** Unlimited / `+fps_max 0`
- **V-Sync:** Disabled
- **Backbuffer Count:** 1
- **Gamma:** 1.0 (tune per monitor)
- **NVIDIA Reflex:** On + Boost (options: Off / On / On + Boost)

### Field of View & View
- **Field of View (FOV):** 120° (beyond in-game 110 menu cap; via `cl_fovScale`)
- **Sprint View Shake:** Minimal

### Textures
- **Texture Streaming Budget:** 4GB (options: None / 2GB / 3GB / 4GB / 6GB / 8GB; match VRAM)
- **Texture Detail:** Low
- **Anisotropic Filtering:** Bilinear / 1x
- **Trilinear Filtering:** Off
- **Dynamic Texture Streaming:** Off

### Shadows
- **Sun Shadow Coverage:** Off (options: Off / Low / High)
- **Sun Shadow Resolution / Sun Shadow Detail:** Low
- **Dynamic Shadows:** Off
- **Shadow Quality:** Low
- **Spot Shadow Detail:** Disabled

### Effects & Lighting
- **SSAO / Ambient Occlusion Quality:** Off
- **Volumetric Lighting:** Disabled
- **Volumetric Fog:** Disabled
- **Anti-Aliasing:** None (options: None / TSAA / etc.)
- **Particle Detail:** Low
- **Particle Fallback Base:** 0
- **Particle Fallback Multiplier:** 0
- **Surface Decals / Decal Limit:** Off / 0
- **Impact Marks:** Disabled
- **Breakable Debris:** Disabled
- **Ragdoll Count:** 0
- **Ragdoll Self Collision:** Off
- **LOD Distance Scale:** 0.5
- **Map Detail / Model Detail:** Low
- **Fade Distance Scale:** 0.5

### Performance / Potato Options
- **Full Competitive / Potato preset:** Enabled (max FPS, minimum distractions)
- **Balanced preset:** Included
- **Ultra preset:** Included
- **NVIDIA Potato Graphics mode:** Optional (Transparency Supersampling + LOD Bias for NVIDIA cards)

### HUD & Quality of Life
- **Hide HUD hotkey:** F10 (bindable)
- **Reticle / Crosshair Color:** Neon Green (0, 255, 100) / custom
- **Background Audio (sound without focus):** Enabled
- **Damage Numbers:** On / Stacking
- **UI Layout Mode:** Default (Clean)
- **Chain Healing related options:** Enabled (if present)
- **Telemetry / PIN opt-out (privacy):** Opt-out / Disabled

### Input & Launch
- **Mouse Sensitivity:** Set your own (True Sens recommended)
- **Mouse Acceleration:** Off
- **Launch Options support:** Steam / EA App
- **Config lock (read-only videoconfig.txt):** ON after apply

### Extras
- **Saved Profiles system:** Enabled (save/load JSON profiles)
- **Vibrance / Digital Vibrance:** Supported (color, contrast, brightness, temperature)
- **True Sens / measured sensitivity tools:** Supported (calibrate cm/360)
- **Restore original config files backup system:** Backup before apply + Restore Backup

## Balanced / Ultra Notes
- **Balanced:** Keep latency-focused display settings; raise Texture Detail to Medium, Anisotropic 4x-8x, Trilinear On, LOD/Fade 0.8, Model Detail Medium, Sun Shadows Low/Off.
- **Ultra:** High textures/shadows/effects, TSAA, volumetrics/SSAO on, ragdolls on. Not recommended for competitive.

## Build (Developers)
Requires .NET 8 SDK (Windows).

```powershell
dotnet build .\XefwwConfigEditor\XefwwConfigEditor.csproj -c Release
dotnet publish .\XefwwConfigEditor\XefwwConfigEditor.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish
```

## Safety
- The app only writes Apex config files when you click **Apply** or **Launch** (or when auto-apply on launch is enabled).
- It creates backups before applying. Use **Restore Backup** to revert.

## Icon
Blue background with white `X` (see `assets/`).
