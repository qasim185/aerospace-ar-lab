# Aerospace AR Lab

An interactive **Augmented Reality (ARCore / AR Foundation) & Desktop Engineering Inspection Lab** built with **Unity 6 (`6000.6.10f1`)** and the **Universal Render Pipeline (URP 17.6)**. Explore, explode, disassemble, and reassemble a **170-part SpaceX Raptor Engine** and an **11-module Babbage Space Station** at scale on your desk or floor in 6DoF Augmented Reality — complete with magnetic holographic ghost sockets, real-time engineering knowledge inspection, and procedural aerospace PBR alloy shaders.

![Unity](https://img.shields.io/badge/Unity-6000.6.10f1-000000?logo=unity)
![URP](https://img.shields.io/badge/URP-17.6.0-222222)
![AR Foundation](https://img.shields.io/badge/AR%20Foundation-6.6.2-00AEEF)
![ARCore](https://img.shields.io/badge/ARCore-Android%20ARM64-3DDC84?logo=android)
![C#](https://img.shields.io/badge/C%23-IL2CPP-239120?logo=csharp)

---

## Showcase Screenshots

### SpaceX Raptor Engine — Assembled Studio & Knowledge Inspector
![SpaceX Raptor Engine Assembled](docs/screenshots/01-raptor-assembled.png)

### SpaceX Raptor Engine — 170-Part Exploded Cutaway (50%)
![SpaceX Raptor Engine Exploded](docs/screenshots/02-raptor-exploded.png)

### Interactive Disassembly & Holographic Cyan Ghost Socket
![Raptor Interactive Disassembly and Ghost Socket](docs/screenshots/03-raptor-ghost-socket.png)

### Babbage Space Station — 11-Module Exploded View (38%)
![Babbage Space Station Exploded](docs/screenshots/04-babbage-station-exploded.png)

### Side-by-Side Aerospace Showcase (Clean Full-Viewport Mode)
![Side-by-Side Aerospace Showcase](docs/screenshots/05-side-by-side-showcase.png)

---

## Key Features

### Dual High-Detail Aerospace Models (181 Total Interactable Components)
- **SpaceX Raptor Engine (`Assets/Models/raptor.glb`) — 170 Parts across 8 Subsystems:**
  - Full-Flow Staged Combustion (FFSC) methalox rocket engine hierarchy covering the Thrust Chamber Assembly (Nozzle Bell, Main Combustion Chamber, Main Injector), LOX & CH4 Turbopump Assemblies, Gimbal & Thrust Mount, Thrust Vector Control (TVC) actuators, high-pressure cryogenic ducts, proportional valves, and instrumentation manifolds.
  - Intelligent radial + axial subsystem explosion vectors so core components explode vertically along the thrust axis while turbopumps, ducts, valves, and sensor harnesses expand into clean concentric shells.
- **Babbage Space Station (`Assets/Models/station.glb`) — 11 Modules across 5 Subsystems:**
  - Centrifugal deep-space orbital habitat featuring the Central Spine, Structural Conduits, Forward Hangar & Docking Hub, Primary Rotating Habitat Ring (52 m), counter-rotating Secondary Rings (Alpha & Beta), Solar Array Panels, Triangular Cargo/Science Modules, Thermal Radiator Fins, and Aft Nuclear Reactor Power Core.
  - Tailored per-module longitudinal and lateral cutaway explosion vectors anchored to the central spine.
- **Three Display Modes:** Switch instantaneously between **Raptor Engine**, **Babbage Station**, and **Side by Side** comparison mode.

### Native Mobile Augmented Reality (AR Foundation + ARCore)
- **Automatic Platform Adaptation:** Runs as a full 6DoF ARCore experience on Android devices while seamlessly yielding to the interactive Studio Orbit Camera inside the Unity Editor on desktop.
- **Horizontal Surface Scanning & Reticle Placement:** Real-time `ARPlaneManager` horizontal plane visualization (`AR_HologramPlane.prefab`) with a pulsing cyan placement ring reticle and tap-to-place `ARAnchor` real-world locking.
- **Instant Float-in-Front Mode:** Tap **FLOAT HERE** to spawn and anchor the assembly 1.45 m in front of the camera even without scanning a table/floor.
- **Multi-Touch AR Manipulation:** Walk 360° around the locked hologram, pinch with two fingers to scale (`0.04×` to `1.00×`, default `0.16×` ~1.2 m tabletop scale), two-finger twist or single-finger empty-space drag to rotate, and toggle detected plane visibility at any time.

### Hands-On Disassembly, Assembly Sequence & Holographic Ghost Sockets
- **Drag-to-Remove & Magnetic Snap-Install:** Grab any 3D component directly in AR or desktop view and pull it out of the assembly; drop it back near its glowing **green snap-zone socket** to magnetically re-seat it, or drop away to remove it.
- **Clickable Cyan Ghost Sockets:** Removed parts leave behind translucent double-sided holographic cyan silhouettes (`HoloGhost_Cyan.mat`) that dynamically track exploded positions — tap any ghost socket to snap-install the part back with an emerald confirmation pulse.
- **Step-by-Step Guided Assembly Order:** Use **- REMOVE STEP**, **+ INSTALL STEP**, **INSTALL ALL**, **DISASSEMBLE**, or per-subsystem **RMV / INS** buttons to follow real engineering build order.
- **Part vs. Subsystem Pick Granularity & Isolation:** Toggle between `PICK: PART` and `PICK: SUBSYSTEM`, or isolate any single component (`ISOLATE PART`) for unobstructed inspection.

### Engineering Knowledge Inspector
- Built-in technical encyclopedia (`PartKnowledgeDatabase.cs`) with curated entries and pattern-matched intelligence for all 181 components, displaying:
  - **Function & Overview**
  - **Technical Specifications** (pressures, alloys, shaft power, dimensions, thrust ratings)
  - **Operating Conditions** (cryogenic temperatures, thermal flux, atmospheric specs)
  - **Assembly Sequence & Step Notes**

### Procedural Aerospace PBR Material & Lighting Pipeline
- **`AerospaceMaterialUpgrader.cs`** (Editor tool under `Aerospace AR > Upgrade Raptor & Station Textures & Materials`):
  - Generates a smooth **photographic softbox `StudioEnv_Cubemap`** (128×128 RGBAHalf with Gaussian overhead, key, cool-rim, and fill lobes) for clean cylindrical metallic reflections.
  - Synthesizes UV-safe isotropic satin micro-grain textures (`BrushedSteel_Albedo.png`, `BrushedSteel_Normal.png`, `BrushedSteel_MetallicSmooth.png`) and applies **13 authentic aerospace alloys** to the Raptor Engine (Inconel nozzle, CuCrZr copper combustion chamber, machined steel injector, cryo-steel LOX pump, titanium CH4 pump, chrome TVC pistons, anodized valves, and gold sensor fittings).
  - Bakes **Sobel tangent-space normal maps** (`*_Normal.png`) from station hull, solar grid, docking bay, and habitat terrace textures and upgrades **183 URP Lit materials** across Babbage Space Station with emissive navigation lights, docking beacons, and sunlit habitat interiors.

---

## Controls & Gestures

### Mobile AR (Android ARCore)
| Gesture / Control | Action |
| :--- | :--- |
| **Move Phone & Tap Surface** | Scan horizontal plane and lock model with an `ARAnchor` |
| **FLOAT HERE** button | Anchor model 1.45 m in front of camera immediately |
| **RE-PLACE AR** button | Clear current anchor and re-enter surface scan mode |
| **Walk Around** | Full 6DoF physical inspection around the anchored assembly |
| **Tap 3D Part** | Select and inspect engineering specifications |
| **Drag 3D Part** | Pull part out to remove, or drag back into green socket to snap-install |
| **Tap Cyan Ghost Socket** | Snap-reinstall removed part (or subsystem) |
| **2-Finger Pinch / Twist** | Scale model (`0.04×–1.00×`) and rotate around vertical axis |
| **1-Finger Drag (Empty Space)** | Smoothly rotate placed model on its anchor |
| **PLANES: ON / OFF** | Toggle detected horizontal plane mesh visualization |

### Desktop Studio Preview (Unity Editor)
| Input | Action |
| :--- | :--- |
| **Left Click (Part)** | Select and inspect component |
| **Left Drag (Part)** | Pull part out to remove / drop on green ghost socket to snap-install |
| **Left Click (Cyan Ghost)** | Snap-install removed part |
| **Right Drag** | Orbit camera |
| **Middle Drag / Shift + Right Drag** | Pan camera |
| **Mouse Scroll** | Zoom in / out |
| **W / A / S / D** or **Arrow Keys** | Orbit camera |
| **`+` / `-`** | Zoom in / out |
| **`E`** | Toggle Exploded View (`0%` ↔ `85%`) |
| **`R`** | Reset camera view |
| **`X`** or **`Delete`** | Remove selected part / subsystem |
| **`I`** | Install selected part / subsystem |

---

## Architecture Overview

```mermaid
flowchart TD
    HUD["EngineeringHUD<br/>(Procedural Runtime uGUI Overlay)"]
    SM["ShowcaseManager<br/>(Display Modes & Explode Sync)"]
    AR["ARPlacementController<br/>(ARCore Raycast, Planes, Anchors, Multi-Touch)"]
    PIC["PartInteractionController<br/>(Mouse/Touch Raycast, Drag, Snap, Isolate)"]
    OC["OrbitCameraController<br/>(Desktop Studio Camera)"]
    AMC["AssemblyModelController<br/>(Raptor 170 pts / Station 11 mods)"]
    IP["InteractablePart<br/>(Lerp Explode, Ghost Sockets, Emissive Pulse)"]
    PKD["PartKnowledgeDatabase<br/>(Engineering Specs & Assembly Steps)"]

    HUD <--> SM
    HUD <--> PIC
    HUD <--> AR
    HUD --> OC
    SM --> AMC
    SM --> AR
    SM --> OC
    PIC --> IP
    PIC --> SM
    PIC <--> AR
    AMC --> IP
    AMC --> PKD
```

### Runtime Scripts (`Assets/Scripts/`)
| Script | Responsibility |
| :--- | :--- |
| [`ShowcaseManager.cs`](Assets/Scripts/ShowcaseManager.cs) | Coordinates `RaptorOnly`, `StationOnly`, and `SideBySide` display modes, explode synchronization, ghost socket visibility, and component auto-wiring. |
| [`ARPlacementController.cs`](Assets/Scripts/ARPlacementController.cs) | Manages ARCore horizontal plane scanning, pulsing placement reticle, `ARAnchor` locking, float-in-front placement, and multi-touch AR scale/twist/rotate gestures; auto-disables in Desktop Editor mode. |
| [`AssemblyModelController.cs`](Assets/Scripts/AssemblyModelController.cs) | Discovers all child meshes, resolves subsystem folders, calculates tailored explosion and staging vectors, manages assembly/disassembly order, and handles part isolation. |
| [`InteractablePart.cs`](Assets/Scripts/InteractablePart.cs) | Per-part state machine (`Installed`, `Dragging`, `Removed`), negative-scale-safe BoxCollider generation, dynamic translucent cyan/green ghost socket meshes, smooth interpolation, and `MaterialPropertyBlock` emissive highlights. |
| [`PartInteractionController.cs`](Assets/Scripts/PartInteractionController.cs) | Unified Unity Input System mouse & touch raycasting, drag plane tracking, AR-scale-aware socket snapping, ghost socket tapping, isolation, and keyboard shortcuts. |
| [`EngineeringHUD.cs`](Assets/Scripts/EngineeringHUD.cs) | Zero-prefab procedural uGUI HUD (`1920×1080` adaptive CanvasScaler) featuring top mode/AR bar, AR status pill, scrollable subsystem/part tree, Engineering Knowledge Inspector, bottom explode dock, hover tooltips, and toast notifications. |
| [`OrbitCameraController.cs`](Assets/Scripts/OrbitCameraController.cs) | Smooth damped desktop orbit/pan/zoom camera with auto-spin, focus-on-part framing, and keyboard/mouse/touch support. |
| [`PartKnowledgeDatabase.cs`](Assets/Scripts/PartKnowledgeDatabase.cs) | Complete aerospace technical database with exact specs for all 11 Babbage Station modules, core Raptor assemblies, and smart pattern-based metadata for all 170 Raptor sub-components. |

### Editor Automation Tools (`Assets/Editor/`)
| Script | Unity Menu Path | Purpose |
| :--- | :--- | :--- |
| [`ARFoundationAutoSetup.cs`](Assets/Editor/ARFoundationAutoSetup.cs) | `Aerospace AR > Setup AR Foundation & ARCore Scene` | Auto-configures URP `ARBackgroundRendererFeature`, Android IL2CPP / ARM64 / MinSDK 26 / OpenGLES3 settings, XR Plug-in Management (`ARCoreLoader`), `AR_HologramPlane.prefab`, `AR Session`, and `XR Origin (Mobile AR)`. |
| [`AerospaceMaterialUpgrader.cs`](Assets/Editor/AerospaceMaterialUpgrader.cs) | `Aerospace AR > Upgrade Raptor & Station Textures & Materials` | Procedurally generates the softbox `StudioEnv_Cubemap`, Raptor isotropic satin micro-grain maps, 13 Raptor alloy materials, Sobel normal maps for Babbage Station, and 183 upgraded URP Lit station materials. |
| [`ShowcaseScreenshotCapture.cs`](Assets/Editor/ShowcaseScreenshotCapture.cs) | `Aerospace AR > Capture Showcase Screenshots` | One-click Play Mode screenshot automation rendering 5 crisp `1920×1080` showcase frames (with MSAA + sRGB + HUD) directly into `docs/screenshots/`. |

---

## Subsystem Breakdown

### SpaceX Raptor Engine (8 Subsystems · 170 Parts)
| Subsystem | Highlights |
| :--- | :--- |
| `01 · Gimbal & Thrust Mount` | Top Thrust Mount Plate, Lower Housing Ring, Bearing Blocks, Side Interface Flanges |
| `02 · TVC Actuation System` | Dual-axis ±15° Thrust Vector Control linear actuators, truss frames, brackets, clevises |
| `03 · Thrust Chamber Assembly` | Regeneratively Cooled Nozzle Bell (~35:1), Main Combustion Chamber (300–350 bar, CuCrZr/Inconel), Coaxial Gas-Gas Main Injector |
| `04 · LOX Turbopump Assembly` | Oxygen-Rich Preburner (SX500, ~600–700 bar), LOX Turbopump Housing (>40 MW, ~500 kg/s), Main Cryogenic Inlet Duct |
| `05 · CH4 Turbopump Assembly` | CH4 Turbopump Housing (~25–30 MW, ~40,000 RPM), Fuel-Rich Drive Turbine, Fuel-Rich Preburner, Twin Hot-Gas Transfer Ducts |
| `06 · Propellant Main Ducts` | Regenerative CH4 cooling manifolds, downcomers, autogenous pressurization lines, high-pressure LOX/CH4 plumbing |
| `07 · Valves & Actuators` | Proportional throttling valves, dual spark-torch igniter valves, engine avionics controllers |
| `08 · Pneumatic & Instrumentation` | High-frequency pressure/temperature sensor bosses, pneumatic manifolds, purge/control lines |

### Babbage Space Station (5 Subsystems · 11 Modules)
| Assembly Step | Module | Subsystem |
| :---: | :--- | :--- |
| **1** | Central Spine & Primary Support Arms (74.2 m backbone) | `03 · Central Spine & Supports` |
| **2** | Structural Frames & Utility Conduits | `03 · Central Spine & Supports` |
| **3** | Forward Hangar & Docking Hub (13.8 m × 21.9 m) | `01 · Forward Hangar & Docking` |
| **4** | Secondary Ring Support Arms & Magnetic Bearing Hubs | `03 · Central Spine & Supports` |
| **5** | Primary Rotating Habitat Ring (52.0 m, ~4.2 RPM, 0.5–0.8G) | `02 · Habitat Rings` |
| **6** | Secondary Habitat Ring (Alpha, 26.2 m, 0.38G) | `02 · Habitat Rings` |
| **7** | Secondary Habitat Ring (Beta, 26.2 m, counter-rotating) | `02 · Habitat Rings` |
| **8** | Photovoltaic Solar Array Panels (33.9 m span, ~480 kW) | `04 · Power & Thermal` |
| **9** | Triangular Cargo & Science Modules | `05 · Cargo & Science Modules` |
| **10** | Thermal Radiator Rejection Fins (24.6 m span, ε > 0.92) | `04 · Power & Thermal` |
| **11** | Aft Nuclear Reactor Power Core (2.5 MWe / 8 MWth) | `04 · Power & Thermal` |

---

## Project Structure

```text
aerospace-ar-lab/
├── Assets/
│   ├── Editor/
│   │   ├── ARFoundationAutoSetup.cs        # Automated ARCore/URP/XR scene setup
│   │   ├── AerospaceMaterialUpgrader.cs    # Procedural cubemap, alloys & Sobel normal maps
│   │   └── ShowcaseScreenshotCapture.cs    # 1-click 1920x1080 showcase screenshot capture
│   ├── Materials/
│   │   ├── Pedestal_DarkMetal.mat
│   │   ├── Raptor/                         # 13 machined aerospace alloy URP materials
│   │   └── Station/                        # 183 PBR normal-mapped station materials
│   ├── Models/
│   │   ├── raptor.glb                      # SpaceX Raptor Engine (170 mesh parts)
│   │   └── station.glb                     # Babbage Space Station (11 modules)
│   ├── Prefabs/
│   │   └── AR_HologramPlane.prefab         # ARCore detected horizontal surface visualizer
│   ├── Resources/AR/
│   │   ├── AR_PlaneSurface.mat
│   │   ├── AR_ReticleRing.mat
│   │   ├── HoloGhost_Cyan.mat              # Removed-part ghost socket material
│   │   └── HoloGhost_Green.mat             # Magnetic snap-zone highlight material
│   ├── Scenes/
│   │   └── SampleScene.unity               # Main AR Foundation + Studio showcase scene
│   ├── Scripts/                            # 8 modular C# runtime controllers
│   ├── Settings/                           # URP Mobile/PC renderers & volume profiles
│   ├── Textures/
│   │   ├── StudioEnv_Cubemap.asset         # Procedural HDR softbox reflection cubemap
│   │   ├── Raptor/                         # Satin micro-grain albedo/normal/metallic maps
│   │   └── Station/                        # Hull, solar, docking, habitat textures + normals
│   └── XR/                                 # ARCore, OpenXR & XR Simulation settings
├── Packages/
│   ├── manifest.json                       # Unity UPM package dependencies
│   └── packages-lock.json
├── ProjectSettings/                        # Unity 6000.6.10f1 & Android ARM64 settings
├── docs/screenshots/                       # Full-HD showcase screenshots
├── .gitattributes
├── .gitignore
└── README.md
```

---

## Tech Stack & Packages

| Package | Version | Role |
| :--- | :--- | :--- |
| Unity Editor | `6000.6.10f1` | Core 3D engine (Unity 6) |
| `com.unity.render-pipelines.universal` | `17.6.0` | Universal Render Pipeline (PC & Mobile URP renderers) |
| `com.unity.xr.arfoundation` | `6.6.2` | Cross-platform AR session, planes, raycasts, anchors |
| `com.unity.xr.arcore` | `6.6.2` | Google ARCore native Android AR tracking & camera feed |
| `com.unity.xr.openxr` | `1.18.0` | OpenXR runtime support |
| `com.unity.xr.management` | `4.7.0` | XR Plug-in Management loader initialization |
| `com.unity.cloud.gltfast` | `6.21.0` | High-performance glTF / GLB runtime & editor importer |
| `com.unity.inputsystem` | `1.20.1` | Unified multi-touch, mouse, keyboard, and XR pose input |
| `com.unity.ugui` | `2.6.0` | Procedural engineering HUD overlay |

---

## Getting Started

### Try the Pre-Built Android APK
Download **`AerospaceARLab-v0.1.0-arm64.apk`** directly from the [GitHub Releases](../../releases/tag/v0.1.0) page and install it on any **ARCore-supported Android device (Android 8.0+ / API 26+, ARM64)**.

### Open in Unity Editor
1. Install **Unity `6000.6.10f1`** via Unity Hub with the **Android Build Support** module (SDK, NDK, OpenJDK, IL2CPP).
2. Clone this repository:
   ```bash
   git clone https://github.com/qasim185/aerospace-ar-lab.git
   cd aerospace-ar-lab
   ```
3. Open the folder in **Unity Hub**. Unity will automatically restore `Library/` and resolve packages from `Packages/manifest.json`.
4. Open [`Assets/Scenes/SampleScene.unity`](Assets/Scenes/SampleScene.unity) and press **Play** to run in **Editor Studio Mode** (mouse/keyboard orbit, exploded views, disassembly, and Knowledge Inspector).

### Build for Android (ARCore)
1. Optional one-click verification via the Unity top menu:
   - `Aerospace AR > Setup AR Foundation & ARCore Scene`
   - `Aerospace AR > Upgrade Raptor & Station Textures & Materials`
2. Open **File > Build Profiles**, select **Android**, verify `Assets/Scenes/SampleScene.unity` is enabled, and click **Build And Run** with an ARCore-supported Android phone connected via USB debugging.
   - Pre-configured Android build settings: **IL2CPP**, **ARM64**, **Min SDK 26**, **OpenGLES3**, package ID `com.aerospace.cadlab`.

### Re-Capturing Showcase Screenshots
In Unity Editor, click **`Aerospace AR > Capture Showcase Screenshots`** to automatically enter Play Mode, stage all 5 camera/explosion views, save crisp `1920×1080` PNGs to `docs/screenshots/`, and return cleanly to Edit Mode.
