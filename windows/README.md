# 🏝️ Dynamic Notch Windows & macOS

**Dynamic Notch & Dynamic Island Desktop Overlay & Widget for Windows 10/11 and macOS**, inspired by [jackson-storm/DynamicNotch](https://github.com/jackson-storm/DynamicNotch).

Turn your screen top edge or floating desktop space into an ultra-smooth, living system surface with iOS-grade spring physics, Live Activities, synchronized lyrics, system telemetry, and temporary HUD alerts.

---

## ✨ Features

### 1. Dual Surface Placement Architecture
- **Floating Dynamic Island (Pill Mode)**: Floating squircle capsule positioned at the top center of Windows 10/11 or non-notched monitors.
- **Top Hardware Notch Mode**: Seamlessly attaches to the screen's top bezel (MacBook notch style or monitor top border) with blended outer corner wings.

### 2. Spring Physics & Elastic Morphing
- **Fluid Springs**: Jelly stretch, bounce on release, elastic squishes, and responsive cubic-bezier physics.
- **Interactive Gestures**:
  - **Drag / Pull Down**: Stretch and expand the island.
  - **Swipe Up**: Collapse back to minimal compact pill.
  - **Swipe Left / Right**: Instantly cycle between active Live Activities.
  - **Click**: Tap the pill to expand/collapse.

### 3. Rich Live Activities
- 🎵 **Now Playing & Synchronized Lyrics**:
  - Animated live audio frequency equalizer waveform on HTML5 Canvas.
  - Interactive scrub bar and seekable timeline.
  - Album artwork, lossless badge, track metadata, and volume control.
  - **Synchronized Karaoke Lyrics** with active line highlighting and jump-to-time.
- ⏱️ **Timer & Stopwatch**:
  - Live circular animated countdown ring.
  - Preset chips (+1m, +5m, +15m, Pomodoro 25m).
  - Play, pause, reset, and audible alarm chime.
- 📊 **System Telemetry**:
  - Real-time CPU usage, RAM utilization, Network throughput (download/upload), and power/battery statistics.
- 📂 **Quick Share & AirDrop Hub**:
  - Interactive drag-and-drop zone with animated transfer progress.
- 🧘 **Focus & Ambient Zen Soundscapes**:
  - Procedural Web Audio synthesis: Rainstorm, Pink Noise, Vinyl Crackle, and Campfire with independent volume sliders.

### 4. Temporary System HUD Alerts
- **Volume HUD**: Animated level bar and speaker indicator.
- **Display Brightness HUD**: Smooth solar rays and percentage.
- **65W Fast Charging Chime**: MagSafe-style power chime and pulsing lightning bolt.
- **AirPods Pro HUD**: Earbuds Left, Right, and Case battery percentages with connection ping.
- **Wi-Fi 6 Connected**: SSID name and 5GHz signal indicator.
- **Caps Lock Alert**: State feedback.

### 5. Customization Center & Studio
- **Glassmorphism Themes**: Deep OLED Black, Windows 11 Mica Acrylic, Cyberpunk Neon, Frost Titanium, and Aurora Purple.
- **Geometry Customizer**: Sliders for compact width, expanded width, corner radius, and top offset.
- **Physics Presets**: Elastic Jelly (iOS), Smooth Fluid, Snappy Fluent (Windows), and Super Bouncy.
- **Desktop Environment Simulator**: Windows 11 Bloom, Windows 11 Dark Mica, macOS Sonoma Aurora, Cyberpunk City, and OLED Black.
- **Web Audio Sound Effects**: Procedural haptic clicks, island pop, charging chime, and timer alarms.

---

## 🚀 Running the App

### Option 1: Open Directly in Browser
Simply double-click or open `index.html` in Microsoft Edge, Chrome, or Firefox.

### Option 2: Run with Vite / Local Dev Server
```bash
cd dynamic-notch-windows
npx serve .
# Or with vite:
# npx vite
```

### Option 3: Run as a Frameless Transparent Desktop Window (Electron)
```bash
npm install
npm start
```

---

## ⌨️ Keyboard Shortcuts

| Key | Action |
| --- | --- |
| `Space` | Play / Pause Music |
| `1` | Switch to Compact Idle Pill |
| `2` | Switch to Now Playing & Lyrics |
| `3` | Switch to Timer & Stopwatch |
| `4` | Switch to System Telemetry |
| `5` | Switch to AirDrop / File Hub |
| `6` | Switch to Focus & Ambient Zen |
| `H` | Trigger 65W Fast Charging Chime HUD |
| `Escape` | Collapse Island to Idle |
