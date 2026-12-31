# Xefww ConfigEditor (Apex Legends PC)

A native Windows desktop app (C# / WinForms, .NET 8 — **no browser, no Electron**) for applying, locking, and auto-loading a clean competitive Apex Legends config.

- **Repository:** https://github.com/Cg231/Xefww-ConfigEditor
- **Download (Release `Apex`):** https://github.com/Cg231/Xefww-ConfigEditor/releases/tag/Apex
- **Icon:** Blue background with a white `X` (see `assets/`).

---

## Download & One-File Install (Share This One EXE)

**The single `XefwwConfigEditor.exe` IS both the installer wizard and the app.** It is self-contained (.NET 8 runtime bundled inside the EXE) — friends do **not** need to install .NET or copy any DLLs beside it.

1. Download `XefwwConfigEditor.exe` from the **Release `Apex`** page.
2. Double-click it. Because it is not installed yet, the **Xefww ConfigEditor - Installer** wizard opens:
   - **Install location:** defaults to `%LOCALAPPDATA%\XefwwConfigEditor` (changeable via Browse).
   - **Shortcuts:** optional Desktop and Start Menu shortcuts (both point directly to the installed EXE with the blue `X` icon).
   - **Install:** copies the EXE to the install folder, writes `installed.marker`, creates shortcuts, and opens the app.
   - **Run Once (No Install):** opens the app immediately without copying files or making shortcuts. (Portable mode writes `installed.marker` beside that EXE so double-clicking that copy afterwards opens the app directly.)
3. Once installed, launching from the Desktop shortcut, Start Menu shortcut, or `%LOCALAPPDATA%\XefwwConfigEditor\XefwwConfigEditor.exe` opens the **main app directly** — no installer prompt.

> **Tip:** Keep your shareable/downloaded installer EXE wherever you like (for example `Downloads\XefwwConfigEditor.exe`) as long as there is no `installed.marker` beside it. Double-clicking it always opens the installer wizard, while your installed copy and shortcuts always open the app.

---

## User Interface (9 Tabs, One Row, Zero Overlaps)

Left sidebar for game detection, launch args, Auto-load/Lock toggles, Apply/Launch/Backup/Restore tools, plus **9 fixed tabs** on a single row:

| Tab | What it controls |
|---|---|
| **1. Display** (`Display & Resolution`) | Resolution mode (Native / Stretched / Custom), Stretched aspect (4:3, 5:4, 16:10), Display Mode (Fullscreen / Borderless / Windowed), Adaptive Resolution + target FPS, FPS Cap (`+fps_max 0` / 300 / 240 / 190 / 165 / 144 / 120 / 60), V-Sync, Backbuffer Count, Gamma, NVIDIA Reflex (Off / On / On + Boost) |
| **2. FOV & View** | Field of View up to 120°+ (beyond the 110 in-game menu limit) and Sprint View Shake (Minimal / Low / Default / High) |
| **3. Textures** | Texture Streaming Budget (None–8GB+), Texture Detail, Anisotropic Filtering, Trilinear, Dynamic Texture Streaming |
| **4. Shadows** | Sun Shadow Coverage, Sun Shadow Resolution/Detail, Dynamic Shadows, Shadow Quality, Spot Shadow Detail |
| **5. Effects** | All **15** effect settings: SSAO, Volumetric Lighting, Volumetric Fog, Anti-Aliasing, Particle Detail, Particle Fallback Base, Particle Fallback Multiplier, Decal Limit, Surface Decals, Impact Marks, Breakable Debris, Ragdoll Count, Ragdoll Self Collision, LOD Distance Scale / Model Detail / Fade Distance |
| **6. Performance** | Potato/competitive extra toggles, NVIDIA low-latency/Potato notes, adaptive target info |
| **7. HUD & QoL** | Hide HUD hotkey (F10), Reticle color (`R G B` presets or custom), Background audio, Damage numbers, UI layout mode, Chain-heal HUD style (Off / Single / Auto), Telemetry & PIN privacy opt-out |
| **8. Input & Launch** | Mouse Sensitivity (editable text box — type any value), Mouse Acceleration, Launch Options Mode (Steam / EA App), Config Lock mode |
| **9. Extras** | Settings grid plus four full-width tool panels below it: **Saved Profiles**, **Vibrance / Display Colors**, **True Sens cm/360**, **Restore Original Backups** |

Every ComboBox is **editable** — pick a preset value or type your own custom number/text. **Read Game Config** (sidebar) reads existing values back from Apex's files into the UI.

---

## Real Apex Config Files & Keys Written

Apex paths used automatically:
- `videoconfig.txt` and `settings.cfg` → `%USERPROFILE%\Saved Games\Respawn\Apex\local\`
- `profile.cfg` → `%USERPROFILE%\Saved Games\Respawn\Apex\profile\profile.cfg`
- `<game>\cfg\autoexec.cfg` → inside the detected Apex install (`cfg` folder next to `r5apex.exe` / `r5apex_dx12.exe`, or directly inside the selected config folder)

### Mapping highlights (Season 29 compatible keys)
| Setting | Where & exact key |
|---|---|
| **FOV** | `cl_fovScale = FOV / 70` (e.g. `120` → `"1.714286"`) written to `profile.cfg`, `<local>\autoexec.cfg`, and the managed block in `<game>\cfg\autoexec.cfg` |
| **Sprint View Shake** | `sprint_view_shake_style` (`0` or `1`) + `cl_bob_lower_amt`, `cl_bobamt_lat`, `cl_bobamt_vert`, `cl_viewmodel_shift_*` in `autoexec.cfg` |
| **Stretched resolution (no black bars)** | `videoconfig.txt`: `setting.defaultres`, `setting.defaultresheight`, `setting.last_display_width`, `setting.last_display_height`; plus `mat_letterbox_aspect_goal "0"` and `mat_letterbox_aspect_threshold "0"` in `autoexec.cfg` |
| **Display mode** | `setting.fullscreen` / `setting.nowindowborder` (Fullscreen = `1/0`, Borderless = `0/1`, Windowed = `0/0`) and `r_fullscreen` |
| **FPS cap** | `fps_max` in `settings.cfg` / `autoexec.cfg` (`0` for unlimited / `+fps_max 0`) |
| **V-Sync** | `setting.mat_vsync_mode` |
| **Backbuffer count** | `setting.mat_backbuffer_count` (the real Source/Apex key, not `backbufferCount`) |
| **Adaptive resolution** | `setting.dvs_enable`, `setting.dvs_supersample_enable`, `setting.dvs_gpuframetime_min` / `max` (frame-time budget in microseconds, min always < max) |
| **NVIDIA Reflex** | `gfx_nvnUseLowLatency` and `gfx_nvnUseLowLatencyBoost` (`On + Boost` = `1`/`1`, `On` = `1`/`0`, `Off` = `0`/`0`) |
| **Textures** | `setting.mat_picmip` (Low = `4`, Medium = `2`, High = `0`), `setting.mat_forceaniso`, `setting.mat_mip_linear`, `setting.stream_memory` (KB: `GB × 1,000,000`, e.g. `4GB` = `4000000`), `stream_drop_unused` / dynamic streaming keys |
| **Shadows** | `setting.shadow_enable`, `setting.shadow_maxdynamic`, `setting.csm_enabled`, `setting.csm_coverage`, `setting.csm_cascade_res`, `setting.new_shadow_settings`, `shadow_depth_dimen_min`, `shadow_depth_upres_factor_max` |
| **Effects (15)** | `ssao_enabled`/`ssao_quality`/`ssao_downsample`, `volumetric_lighting`/`r_volumetric_lighting_enabled`, `volumetric_fog`/`fog_enable`, `mat_antialias_mode` (None=`0`, TSAA=`12` in `videoconfig.txt`) / `mat_antialias`, `particle_cpu_level`, `cl_particle_fallback_base`, `cl_particle_fallback_multiplier`, `r_decals`, `r_createmodeldecals`, `r_drawmodeldecals`, `r_maxmodeldecal`, `cl_gib_allow`, `cl_ragdoll_maxcount`, `cl_ragdoll_self_collision`, `r_lod_switch_scale`, `map_detail_level`, `fadeDistScale` / `fadeDistScale` |
| **Potato extras** | `mat_reduceparticles`, `mat_disable_bloom`, `r_forcecheapwater`, etc. (Competitive/Potato only) |
| **HUD & QoL** | `hud_setting_damageTextStyle`, `hud_setting_chainHeal` (`0` Off, `1` Single, `2` Auto), `reticle_color "R G B"` (e.g. `"0 255 100"`), `sound_without_focus`, `ui_layout_mode`, `hud_setting_showButtonHints` / `hud_setting_accolades_hudState` / `hud_setting_showTips` / `hud_setting_showWeaponFlyouts` |
| **Privacy** | `pin_opt_in "0"`, `pin_plat_id "0"`, `telemetry_client_enable "0"` |
| **Input** | `mouse_sensitivity` (clean numeric string), `m_acceleration` / `m_customaccel`, `m_rawinput "1"`, `m_filter "0"` |

Existing `bind` lines in `settings.cfg`, gamepad/controller settings in `profile.cfg`, and non-managed user lines are **preserved** — Xefww updates keys in place (`SetKv`) or replaces only its marked block rather than wiping files.

---

## How Auto-Load & Config Lock Work (Any Launch Method)

With **Auto-load & apply before Apex starts** ON:
1. **App startup:** `PreloadAndEnsureConfigsOnStartup()` applies config and locks `videoconfig.txt` **before** Apex ever runs.
2. **3-second process watcher:** monitors for `r5apex` / `r5apex_dx12`:
   - When Apex is detected starting (launched from Steam, EA App, a desktop shortcut, or the app itself), it re-applies and re-locks immediately.
   - When Apex exits, it re-applies and re-locks so the clean config is already waiting for the next launch.
3. **`videoconfig.txt` read-only lock:** prevents Apex's menus from reverting your video settings. Can be turned off anytime with the **Config Lock** dropdown or **Unlock Config** button.
4. **Three-layer cvar coverage so load order never conflicts:**
   - Full generated file written to `<local>\autoexec.cfg`.
   - An **ASCII-only, marker-delimited block** merged into `<game>\cfg\autoexec.cfg`:
     ```cfg
     // >>> Xefww ConfigEditor BEGIN
     ...managed cvars...
     // <<< Xefww ConfigEditor END
     ```
     Re-applying replaces that block cleanly — exactly one BEGIN and one END marker, user lines outside the markers untouched, and ASCII-only text so ANSI/Source readers never show encoding mojibake.
   - Critical cvars also written to `profile.cfg` (`cl_fovScale`, `hud_setting_chainHeal`, `reticle_color`, etc.) and `settings.cfg` (`fps_max`, `mouse_sensitivity`, Reflex, `pin_opt_in`, etc.).

### Recommended Launch Options (Steam / EA App)
```txt
+fps_max 0 -novid -dev +exec autoexec.cfg
```
Editable in the sidebar; **Reset Launch Args** restores the generated default. **Sync Steam Launch Args (Steam closed)** writes them to Steam `localconfig.vdf` (`LaunchOptions` for AppID `1172470` only, keeping a `.xefww.bak` backup once) — Steam must be fully closed while writing, so the button handles prompting/closing/restarting Steam safely.

### Launching Apex from the App
- **Steam installs:** launches via `steam://rungameid/1172470` (`UseShellExecute=true`) so Steam overlay and Steam services work normally.
- **Non-Steam / EA App installs:** launches `r5apex_dx12.exe` or `r5apex.exe` directly with your launch arguments.

---

## Presets

- **Competitive / Potato (Recommended):** max visibility & FPS — Low textures/shadows/effects, no shadows/SSAO/volumetrics, minimal view shake, unlimited FPS, Reflex On + Boost, FOV 120, Neon Green reticle, telemetry/PIN opt-out.
- **Balanced:** keeps latency-focused display settings but raises textures (Medium, anisotropic, streaming), LOD/fade distance, model detail, and select shadows for better visuals while staying smooth.
- **Ultra:** high textures/shadows/effects, TSAA, volumetrics & SSAO on, higher ragdoll/particle detail. Looks great, heavier on GPU — not aimed at competitive play.

---

## Backups & Restore (Protected `.original` Backups)

Backups live in `%APPDATA%\XefwwConfigEditor\backups\` and are **never deleted by the app** when you update settings.

1. **Immutable pre-Xefww originals (`.original`)**: the very first time Xefww touches a file, it saves that file's clean pre-Xefww state as `<key>.original` (seeded from the earliest clean snapshot / existing `.backup` if available). Subsequent applies and snapshots **never overwrite `.original`**.
2. **`.absent` markers**: if a file (for example `<game>\cfg\autoexec.cfg`) did **not** exist before Xefww created it, Xefww writes a `.absent` marker so restoring originals **deletes** that Xefww-created file instead of leaving junk behind.
3. **Timestamped snapshots (`yyyyMMdd_HHmmss`)**: deduplicated snapshots taken before applying (skipped when nothing changed) so you can roll back to intermediate points too.
4. **Legacy `.backup` files**: recognized and shown in the picker as well.

### Restore tools
- **Restore Backup** (sidebar or Extras): opens the **Backup Restore Picker** listing:
  - `PROTECTED ORIGINAL (.original)` (pre-Xefww files)
  - Legacy `.backup` files
  - All dated snapshots, newest first
  Select one to restore it (files are unlocked first; a safety snapshot is taken first).
- **Restore Original (.original) / Restore Original Backups**: asks for confirmation, unlocks files, copies every `.original` back (and deletes Xefww-created files that have `.absent`), **turns Config Lock OFF and Auto-load OFF** so Xefww does not immediately overwrite the restored originals, saves settings, and refreshes the UI. You can re-enable Auto-load or click **Apply** whenever you want Xefww managing configs again.

---

## Extras Tools

### 1. Saved Profiles
Save/load named profiles (stored under `%APPDATA%\XefwwConfigEditor\profiles\`) or export/import standalone **JSON profile files** (`Save Profile` / `Load Profile` in sidebar and Extras panel) — handy for switching between competitive, stretched, or high-visibility setups and sharing setups with friends.

### 2. Vibrance & Display Colors
Two complementary mechanisms, clearly separated in the UI:
- **Display Brightness %, Contrast %, Gamma, Color Temperature (K):** applied **immediately and live** via the Windows GPU gamma ramp (`SetDeviceGammaRamp`). Resetting restores the exact linear identity ramp. Also re-applied silently during Apply Config / startup so your color profile sticks.
- **Digital Vibrance %:** NVIDIA's Digital Vibrance lives in the **NVIDIA driver Control Panel**, not the gamma ramp. The app keeps the target % in sync with your preset (`Vibrance 50%` default, `60/70/80/100%`), and the **Open NVIDIA Vibrance Panel** button launches NVIDIA Control Panel (`nvcplui.exe`, CPL, or Microsoft Store NVIDIA app) with on-screen instructions for entering the exact Digital Vibrance %.

### 3. True Sens (cm/360 Sensitivity Calculator)
Opens the **True Sens — Sensitivity & cm/360 Tools** window:
- **DPI + current sensitivity → current cm/360** (`914.4 / (sens × DPI × 0.022)` cm, using Source's `0.022` m_yaw).
- **Target cm/360 + DPI → exact `mouse_sensitivity`** (e.g. 25 cm at 800 DPI → `2.0782`).
- **Measured 360° distance calibration** for verifying your real physical mousepad distance in-game.
- **Apply Sensitivity** writes the computed value straight into the main window's `mouse_sensitivity` box (click **Apply Config to Game** to write it to Apex).
- Includes a quick reference table of common pro cm/360 distances and sensitivities at your DPI.

---

## Build from Source (Developers)

**Requirements:** Windows 10/11 and the **.NET 8 SDK**.

### Option A — Script (recommended)
```powershell
powershell -ExecutionPolicy Bypass -File .\build-release.ps1
```
Output: `release-out\XefwwConfigEditor.exe` (a single ~162 MB self-contained EXE).

### Option B — Direct `dotnet publish`
```powershell
dotnet publish .\XefwwConfigEditor\XefwwConfigEditor.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o .\publish
```
Copy `.\publish\XefwwConfigEditor.exe` — that EXE runs alone.

> **Why `-p:IncludeNativeLibrariesForSelfExtract=true` matters:** without it, single-file publishing leaves native WinForms/.NET runtime libraries as loose `.dll` files next to the `.exe` (or requires extraction). With it, all native libraries are embedded **inside** `XefwwConfigEditor.exe`, so a friend downloading only that one file gets a working installer and app with zero extra files.

### Publishing a Release on GitHub
1. Run `.\build-release.ps1` and verify `release-out\XefwwConfigEditor.exe` exists (~162 MB).
2. In GitHub → **Releases** → edit Release tag **`Apex`** → delete any old asset → upload the new `XefwwConfigEditor.exe` → publish.
3. Do **not** commit the 162 MB EXE to git (`release-out/`, `*.exe` and `installed.marker` are in `.gitignore`). Upload source files only; binaries belong in Release assets.

---

## Source Layout

```
XefwwConfigEditor/
  Program.cs               # Single-EXE entry point: installer wizard vs installed app mode
  InstallerForm.cs         # Install wizard (Install / Run Once, shortcuts, marker)
  Form1.cs                 # Main window shell, sidebar, 9-tab TabControl, presets & tab definitions
  Form1.UiHelpers.cs       # Tab/section/grid builders, tool panels, defaults, label helpers
  Form1.Config.cs          # Autoexec/profile/settings/videoconfig builders & writers, cvar maps
  Form1.Backup.cs          # .original/.absent/snapshot backups, RestoreOriginalBackups
  Form1.Features.cs        # Watcher, launch, Steam sync helpers, appsettings load/save, read config
  Form1.Steam.cs           # Steam path detection, localconfig.vdf LaunchOptions sync, Steam launch
  Form1.Extras.cs          # Profiles, Vibrance/gamma ramp, True Sens launcher, Restore Picker
  TrueSensForm.cs          # cm/360 sensitivity calculator dialog
  XefwwConfigEditor.csproj # .NET 8 WinForms project (ApplicationIcon = app_icon.ico)
  app_icon.ico             # Blue icon with white X
```

## App Data Locations

| Path | Contents |
|---|---|
| `%LOCALAPPDATA%\XefwwConfigEditor\` | Installed app EXE, `installed.marker` |
| `%APPDATA%\XefwwConfigEditor\appsettings.json` | Saved UI values, preset, Auto-load/Lock toggles, paths, launch args |
| `%APPDATA%\XefwwConfigEditor\backups\` | `.original`, `.absent`, legacy `.backup`, and timestamped snapshots |
| `%APPDATA%\XefwwConfigEditor\profiles\` | Saved named profiles |

## Safety & Fair Play

- Xefww ConfigEditor **only edits standard Apex configuration text files** (`videoconfig.txt`, `settings.cfg`, `profile.cfg`, `autoexec.cfg`), Steam's own `localconfig.vdf` launch-options text (when you sync with Steam closed), and standard Windows monitor color settings (`SetDeviceGammaRamp`) / NVIDIA Control Panel UI.
- It **never injects into or modifies game memory** and does not touch Apex binaries or anti-cheat files.
- Always creates backups before modifying your files and lets you restore original pre-Xefww files at any time.
