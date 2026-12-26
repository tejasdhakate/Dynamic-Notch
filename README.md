# DynamicNotch

<p align="center">
  <img src="assets/app-icon.jpg" alt="Dynamic Notch App Icon" width="128" />
</p>

<p align="center">
  <img src="assets/screenshot.jpg" alt="Dynamic Notch Desktop Showcase" width="100%" />
</p>

Combined workspace containing separate **Windows** and **macOS** versions of DynamicNotch:

- **`windows/`** — Windows C# (WinForms/WPF) + HTML/CSS/JS + Electron desktop overlay ([`windows/README.md`](windows/README.md)).
- **`mac/`** — Native macOS SwiftUI + AppKit Xcode project (`DynamicNotch.xcodeproj`, macOS 14.6+, [`mac/README.md`](mac/README.md)).

---

## Install & Run on Windows (`windows/`)

### Option 1: Native Windows Overlay (`DynamicNotch.exe`)
1. Open the `windows` folder.
2. Run **`DynamicNotch.exe`** directly (or run **`Launch_DynamicNotch.bat`** to start both `DynamicNotch.exe` and `index.html`).
3. *(Optional)* To rebuild `DynamicNotch.exe` from `windows\src\windows\NativeDynamicNotch.cs` using the built-in Windows `.NET Framework v4.0.30319` compiler (`csc.exe`):
   ```powershell
   cd windows
   .\build.bat
   ```
4. **Windows SmartScreen / Smart App Control note**: Because `DynamicNotch.exe` is unsigned, Windows Defender SmartScreen may show *"Windows protected your PC"* (click **More info → Run anyway** if you trust the build, or right-click `DynamicNotch.exe` → **Properties** → check **Unblock**). If Windows 11 **Smart App Control** is switched **On**, it blocks unsigned `.exe` files unless the executable is code-signed or Smart App Control is disabled in **Windows Security → App & browser control → Smart App Control settings**.

### Option 2: Electron Desktop Window
1. Install [Node.js](https://nodejs.org/).
2. Install Electron and start the app from the `windows` folder:
   ```powershell
   cd windows
   npm install electron --save-dev
   npm start
   ```

### Option 3: Browser / Local Dev Server
- Double-click `windows\index.html` to open it in Edge, Chrome, or Firefox, or serve it locally:
  ```powershell
  cd windows
  npx serve .
  ```

---

## Install & Run on macOS (`mac/`)

**Requirements:** macOS 14.6 or later (works on notched MacBooks as well as non-notched Macs/external monitors as a floating Dynamic Island capsule).

### Option 1: Install Pre-Built Release (DMG)
1. Download the latest `.dmg` from the [DynamicNotch Releases](https://github.com/jackson-storm/DynamicNotch/releases) page.
2. Open the `.dmg` and drag **DynamicNotch** into your **Applications** folder.
3. Launch **DynamicNotch** from Applications.
4. If macOS blocks the first launch, allow it under **System Settings → Privacy & Security**.
5. Grant the permissions required for the features you use (Accessibility, Bluetooth, Screen Recording, and Media/Now Playing access as needed).

### Option 2: Build from Source with Xcode
1. Ensure **Xcode** is installed on macOS 14.6+.
2. Open the Xcode project from the `mac` folder:
   ```bash
   open mac/DynamicNotch.xcodeproj
   ```
3. Wait for Swift Package Manager dependencies to finish resolving.
4. Select the **`DynamicNotch`** scheme and press **Run** (`⌘R`).
