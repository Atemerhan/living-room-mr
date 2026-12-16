# Living Room MR · Mixed-Reality Room Building & Tower Defense

[![License: MIT](https://img.shields.io/badge/License-MIT-10b981.svg)](./LICENSE)
[![Unity 6 LTS](https://img.shields.io/badge/Unity-6000.0.66f2-000000.svg?logo=unity)](https://unity.com/)
[![Meta Quest MR](https://img.shields.io/badge/Meta%20Quest-MRUK%20%2B%20Passthrough-0081FB.svg)](https://developers.meta.com/horizon/)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](./CONTRIBUTING.md)

**[简体中文](./README.md) · [English](./README_EN.md) · [MVP Validation Notes (CN)](./docs/mvp-validation.md) · [Contributing](./CONTRIBUTING.md)**

Turn your real living room into a buildable mixed-reality battlefield. Place defense towers on your coffee table, route enemies across scanned floor space around real sofas, and lay out a modular mini roller coaster along furniture edges. Built for **Unity 6** and **Meta Quest Passthrough (MRUK + Hand Pinch)**, with a **zero-headset Desktop Build Demo** included out of the box.

![Gameplay concept showing tabletop towers, floor-navigating enemies, sofa obstacles, and planned coaster track](docs/images/room-overview.svg)

*Figure 1 · Room layout and gameplay concept. The desktop sandbox ships with a playable 3-wave tower-defense loop; modular coaster tracks are on the roadmap.*

---

## Current Status

| Module | Included in Repository | Next Milestones |
| --- | --- | --- |
| **Room Mapping** | `MetaRoomAdapter` (MRUK), concave floor ear-clipping triangulation, wall/furniture proxy colliders, tabletop recognition | On-device Quest tuning, Scene permission UI, rescan recovery UX |
| **Freeform Building** | Desktop simulator, dominant/off-hand pinch input (`MetaPinchInput`), 5 cm local grid snap, rotated footprint & concave notch validation, post-rescan invalidation (`PlacedBuilding.RepositionReason`) | Building palette UI, move/undo placed buildings, controller fallback |
| **Tower Defense** | Playable 3-wave desktop loop (`DesktopRound`), 10 cm cached grid route preview (`DesktopRoutes` / `GridRoute`), runtime NavMesh path gating, base HP, auto-targeting turrets (`DefenseTower`), direct & deduplicated AoE bolts | On-device Quest wave tuning, resource economy & turret upgrades |
| **Amusement Coaster** | Spline & clearance architecture roadmap | Modular track segments, support pillars, coaster car, seated ride camera |

---

## Quick Start (Zero-Headset Desktop Sandbox)

1. Clone this repository and choose **Add project from disk** in **Unity Hub**, selecting the repository root (pinned to Unity **`6000.0.66f2`** via `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json`). Alternatively, copy `Assets/LivingRoomMR` into your own Unity 3D project.
2. From the Unity top menu, open **Living Room MR → Open Desktop Build Demo** and press **Play**.
3. **Preparation Phase**:
   - Hold **Left Mouse Button** and drag across the floor or tabletop to preview placement.
   - Press **R** to rotate 90°, release to place, or press **Esc** to cancel.
   - **Cyan thick line** = current enemy route; **Yellow thin line** = candidate route if placed. Top-left HUD explains any placement rejection.
4. Place several turrets along the floor corridor or tabletop and click **Start waves**:
   - Runtime NavMesh bakes automatically and validates a complete path from entry to base before spawning **3, 4, and 5 enemies** across three waves (Base HP = 10; 1 leak = −1 HP).
   - Click **Restart** at any time to clear active enemies, flying bolts, and timers back to an empty room.

### Route Preview Examples

![Desktop route preview diagrams](docs/images/route-preview.svg)

| Preview Position (World X/Z in meters) | Expected Feedback |
| --- | --- |
| Center of left tabletop | `Route unchanged` — elevated tabletop towers do not block floor enemies |
| South of sofa around `(0.45, -1.30)` at `0°` | Yellow candidate detour wraps around tower; grid path expands from **48** to **58** cells |
| Covering red entry around `(-1.85, -0.65)` | `Entry blocked` — vertical warning marker at entry; placement rejected on release |

---

## Architecture

```mermaid
flowchart TD
    A["Bootstrap · XR Rig / Passthrough / Permissions"] --> B["MRUK · Load Scanned Room"]
    B --> C["MetaRoomAdapter · Floor, Tabletops, Furniture & Walls"]
    D["Desktop Simulated Room"] --> E["BuildSurface · Support Planes & Boundaries"]
    C --> E
    F["Mouse / OVRHand"] --> G["BuildController · Preview, Snap, Rotate, Commit"]
    E --> G
    G --> H["BuildingsRoot · Placed Virtual Structures"]
    C --> I["NavMeshSurface · Floor Navigation"]
    I --> J["EnemyEntry / EnemyWalker · Entry & Base"]
    G --> R["DesktopRoutes · Baseline & Candidate Grid Routes"]
    R --> T["DesktopRound · Prep / 3 Waves / Victory-Defeat / Restart"]
    T --> I
    H --> K["DefenseTower · Targeting & Projectiles"]
    J --> K
```

```text
Assets/LivingRoomMR/
├── Editor/               Desktop demo generator & Play Mode verification menus
└── Runtime/
    ├── Build/            BuildDefinition, PlacedBuilding, mouse/hand BuildController
    ├── Room/             BuildSurface footprint checks & concave RoomPolygonMesh triangulation
    ├── Meta/             MRUK room proxy adapter & OVRHand pinch input (#if LIVING_ROOM_META)
    ├── Combat/           EnemyEntry, EnemyWalker, DefenseTower, VirtualBolt, AoE & breakaways
    └── Demo/             DesktopBuildDemo, DesktopRound (3 waves), DesktopRoutes & GridRoute
Tools/                    Standalone Unity-free C# geometry & route regression checks
docs/                     SVG architecture/rule diagrams & MVP validation notes
```

### Placement & Footprint Validation

![Placement footprint check diagram](docs/images/placement-check.svg)

*Figure 2 · Center-point hit testing is not enough: all four rotated footprint corners AND polygon edges are checked against concave room notches and tabletop margins before commit.*

---

## Meta Quest Wiring Summary

1. Install **Meta XR Core SDK**, **MR Utility Kit (MRUK)**, **Unity OpenXR**, and **Unity AI Navigation** (`com.unity.ai.navigation`). Add scripting define symbols `LIVING_ROOM_META` (and `LIVING_ROOM_NAV` for dynamic NavMesh obstacle carving).
2. Configure `OVRCameraRig` with Passthrough + Hand Tracking, add `MRUK` (**Load Scene on Startup**), and create layers `RoomFloor`, `RoomObstacle`, `Building`, and `Enemy`.
3. Bind `MRUK` and `BuildController` to `MetaRoomAdapter`; bind dominant/optional off-hand `OVRHand` to `MetaPinchInput` (dominant pinch drags/places; off-hand index pinch rotates 90°).
4. See [`README.md`](./README.md#quest-接线步骤) for the complete Inspector field binding table and troubleshooting matrix.

---

## Standalone C# Verification

Without opening Unity, compile and run the pure C# geometry and grid-route test suites using Roslyn `csc`:

```powershell
csc /nologo /out:$env:TEMP/RouteChecks.exe Tools/RouteChecks.cs Assets/LivingRoomMR/Runtime/Demo/GridRoute.cs
& "$env:TEMP/RouteChecks.exe"
# PASS unchanged 48, detour 58, blocked 0

csc /nologo /out:$env:TEMP/GeometryChecks.exe Tools/GeometryChecks.cs Assets/LivingRoomMR/Runtime/Room/BuildSurface.cs Assets/LivingRoomMR/Runtime/Room/RoomPolygonMesh.cs
& "$env:TEMP/GeometryChecks.exe"
# PASS table placement / rotated edge overhang / concave notch / polygon triangulation ...
```

Inside Unity Editor Play Mode, run **Living Room MR → Run Placement Checks** and **Living Room MR → Run Round Restart Checks**.

---

## License

Released under the [MIT License](./LICENSE).
