# Xefww ConfigEditor

![Xefww ConfigEditor](assets/icon.png)

**Xefww ConfigEditor** is a Windows app for **Apex Legends** that lets you set up, apply, and protect your competitive config from one clean window — no manual `.cfg` editing required.

Download one `.exe` file, install it, pick a preset (or tweak individual settings), and click one button. It writes directly to Apex's real config files, can lock them so the game can't overwrite them, and watches for Apex starting so your config is applied and locked **before the game loads** — whether you launch Apex from Steam, the EA app, a desktop shortcut, or the game executable itself.

---

## Download

**Latest release:** https://github.com/Cg231/Xefww-ConfigEditor/releases/tag/Apex

Direct download (single file, ~162 MB, self-contained — nothing else needed):
https://github.com/Cg231/Xefww-ConfigEditor/releases/download/Apex/XefwwConfigEditor.exe

- Works on **Windows 10 / 11 (64-bit)**.
- **No .NET install required** — .NET 8 is bundled inside the EXE.
- **One EXE for everything:** the downloaded file runs the installer wizard. Once installed, your Desktop and Start Menu shortcuts open the app directly.

---

## Features

### Built around real Apex config files
Xefww writes to the files Apex actually reads, while preserving the rest of your existing config and keybinds:
- `videoconfig.txt` (video settings — optional read-only lock so Apex can't reset them)
- `settings.cfg` (game cvars — your `bind` lines are kept)
- `profile.cfg` (FOV scale, reticle color, chain heal, etc. — your other profile settings are kept)
- `autoexec.cfg` (both your local config folder and the game's `cfg` folder, using a clean Xefww marker block that updates in place without duplicating lines or deleting your own commands)

### 9 tabs — all visible on one bar
All nine tabs stay visible at the top in a single row (numbered `1.` to `9.`), so nothing is hidden. Every field is editable — dropdowns accept typed custom numbers and mouse sensitivity is a simple number box.

| Tab | What you can change |
|---|---|
| **1. Display** | Resolution & display mode (fullscreen, borderless, windowed), **native or stretched** resolution (writes `defaultres`/`defaultresheight` and disables letterboxing for stretched with no black bars), adaptive resolution, FPS cap, NVIDIA Reflex, anti-aliasing, and related display settings. |
| **2. FOV & View** | Field of view **beyond the in-game 110 limit** (up to 120+). Uses `cl_fovScale = FOV / 70` written to `profile.cfg` and `autoexec.cfg`. |
| **3. Textures** | VRAM / streaming memory budget (`stream_memory`), texture detail (`mat_picmip`), anisotropic filtering (`mat_forceaniso`), trilinear filtering, and texture streaming. |
| **4. Shadows** | Sun shadow coverage & cascade resolution (`csm_cascade_res`), dynamic shadows, shadow quality, and spot shadow detail. |
| **5. Effects** | **15+ lighting & visual effects** controls — lighting, particles, decals, ragdolls, LOD, and fade distances — all wired to real Apex `videoconfig.txt` keys and cvars. |
| **6. Performance** | Performance / "Potato" tweaks for maximum FPS and clearer visibility (reduced bloom, lighter particles, cheaper water, fewer shadow updates, etc.) — **fully reversible** presets. |
| **7. HUD & QoL** | Hide HUD hotkey, **reticle color** (e.g. Neon Green `0 255 100`), background audio, damage numbers, UI layout, **chain healing mode** (`hud_setting_chainHeal`: Off / Single / Auto), and privacy options. |
| **8. Input & Launch** | **Mouse sensitivity** (clean numeric input), mouse acceleration, launch arguments, Steam launch option sync, and config read-only lock controls. |
| **9. Extras** | Named profiles, screen color / vibrance controls, **True Sens cm/360 calculator**, and **original backup restore** tools (details below). |

### Presets for different goals
Pick from the preset dropdown on the left sidebar:
- **Competitive / Potato (Max FPS & Visibility)** — lowest settings that help visibility and frame rate.
- **Balanced (Visibility + Quality)** — mix of performance and looks.
- **Ultra (Max Visual Quality)** — maxes visual quality out.

### Auto-load, lock & pre-launch protection
On the left sidebar:
- **Auto-load & apply before Apex starts** *(on by default)* — while Xefww ConfigEditor is open (you can minimize it), it detects Apex launching **no matter how you start the game**, applies your config right as it starts, and re-applies on Apex exit so the next launch is ready too. It also preloads/applies on app startup.
- **Lock videoconfig.txt (read-only after apply)** *(on by default)* — sets `videoconfig.txt` read-only after applying so Apex or config resets don't wipe your settings.
- **Unlock Config** and **Read Game Config** buttons let you unlock or pull current game values back into the app whenever you want.
- **APPLY CONFIG TO GAME** writes everything and creates backups first.
- **LAUNCH APEX LEGENDS** launches the game straight from Xefww (via Steam for Steam installs).

### Named profiles
Save your own named presets inside the app on **9. Extras** (**Save Profile**, **Load**, **Delete**), or share settings with friends as files using **Save to File...** / **Load from File...** (and **Save Profile File** / **Load Profile File** on the left sidebar).

### Screen vibrance & colors (live preview)
On **9. Extras**:
- **Brightness, Contrast, Gamma, and Color Temperature** apply **live to your monitor** through the Windows gamma ramp — great for spotting enemies in dark corners. Click **Apply Display Colors Now**, or **Reset Display Colors (Default)** anytime to go back to normal screen colors.
- **Open NVIDIA Vibrance Panel** opens NVIDIA Control Panel so you can adjust **Digital Vibrance %** on NVIDIA GPUs (the button `Apply Config + Colors` applies both config and gamma colors together).

### True Sens cm/360 calculator
Click **Open cm/360 Calculator...** on **9. Extras** to find your exact Apex sensitivity from your mouse DPI and desired turn distance (cm/360), using Apex's real yaw scale (`0.022`). One click applies the result straight into your `mouse_sensitivity` box.

### Automatic backups & safe restore
- Xefww backs up your config files **automatically on every Apply** into `%APPDATA%\XefwwConfigEditor\backups`.
- Your **first, untouched pre-Xefww files** are stored as protected `.original` backups that newer backups **never overwrite** (plus markers for files Xefww creates so they get cleaned up on restore).
- **Restore Original (.original)** (on **9. Extras**) restores your original files, removes configs Xefww added, **unlocks** `videoconfig.txt`, and **pauses Auto-load** so Xefww won't overwrite the restored files.
- **Restore Backup** (left sidebar) or **Choose Backup to Restore...** lets you pick from timestamped snapshots or `PROTECTED ORIGINAL`.

---

## How to set up

### Step 1 — Download and run
1. Download **`XefwwConfigEditor.exe`** using the link above.
2. Double-click it.
   - **Windows SmartScreen note:** because this is an independent unsigned app, Windows may show a blue *"Windows protected your PC"* screen. Click **More info** → **Run anyway**.

### Step 2 — Install
1. The **Xefww ConfigEditor - Installer** window opens.
2. Leave **Install location** as the default (`%LOCALAPPDATA%\XefwwConfigEditor`) — or click **Browse...** to pick another folder.
3. Leave **Create Desktop shortcut** and **Create Start Menu shortcut** ticked.
4. Click **INSTALL**. It installs in a few seconds and opens the app automatically.
   - *(Want to try it without installing? Click **Run Once (No Install)** instead — installing is recommended so auto-load and shortcuts work smoothly.)*

### Step 3 — Apply your config (first time)
1. Look at the **left sidebar** in the app:
   - Check that your Apex game folder and config folder (`...\Saved Games\Respawn\Apex\local`) are filled in. If not, click **Auto-Find** (or **Browse Folder** / **Browse EXE** to point to them manually).
2. Choose a preset from the dropdown at the top-left (e.g. **Competitive / Potato (Max FPS & Visibility)**).
3. Go through tabs **1. Display** to **9. Extras** and tweak anything you want. You can type custom numbers into any dropdown.
4. Make sure these two boxes are ticked on the left sidebar (they are by default):
   - **Auto-load & apply before Apex starts**
   - **Lock videoconfig.txt (read-only after apply)**
5. Click **APPLY CONFIG TO GAME**.
   - Your original config files are backed up automatically before anything is overwritten.

### Step 4 — Launch Apex
- **Keep Xefww ConfigEditor open** while playing (you can minimize it to the taskbar).
- Start Apex however you normally do — **Steam**, **EA app**, **desktop shortcut**, or click **LAUNCH APEX LEGENDS** inside Xefww.
- Xefww applies and locks your config before Apex finishes loading.

### Optional extras after setup
- **Steam launch arguments:** edit your launch args on **8. Input & Launch**, **close Steam completely**, then click **Sync Steam Launch Args (Steam closed)** on the left sidebar. It backs up Steam's `localconfig.vdf` first (`.xefww.bak`) and writes them for AppID `1172470`.
  - *Note:* you do **not** need Steam launch args for your config to load — `autoexec.cfg` and pre-launch applying already handle it, including for EA app players.
- **Brighter screen for dark areas:** on **9. Extras**, adjust Brightness / Contrast / Gamma and click **Apply Config + Colors** or **Apply Display Colors Now**.

---

## Getting your original settings back (or uninstalling)

**To revert to your original Apex configs at any time:**
1. Open Xefww → **9. Extras** → click **Restore Original (.original)** (or use **Restore Backup** on the left sidebar and choose `PROTECTED ORIGINAL`).
2. Confirm Yes. It restores your untouched originals, unlocks `videoconfig.txt`, and turns Auto-load off.
3. If you used live screen colors, click **Reset Display Colors (Default)** on **9. Extras**.

**To uninstall completely:**
1. Run **Restore Original (.original)** first (so your Apex files aren't left locked or modified).
2. Close Xefww ConfigEditor.
3. Delete the install folder (default: `%LOCALAPPDATA%\XefwwConfigEditor`) and remove its Desktop / Start Menu shortcuts.
4. Optional: delete `%APPDATA%\XefwwConfigEditor` if you also want to remove saved settings and backups.

---

## Quick answers

- **Does it work with both Steam and EA App?** Yes. Config files and auto-load work regardless of launcher. Only the optional *Sync Steam Launch Args* button is Steam-only — you don't need it.
- **Apex keeps resetting `videoconfig.txt` without Xefww — why lock it?** Apex overwrites video settings on launch. Locking `videoconfig.txt` as read-only keeps your chosen FPS, resolution, textures, and shadow settings. Untick the lock or click **Unlock Config** if you want to change video settings inside Apex's own menu.
- **Why does Xefww need to stay open for Auto-load?** Xefww watches for Apex's process (`r5apex.exe`) starting so it can apply and lock your config right before Apex loads, and re-apply after Apex closes.
