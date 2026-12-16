# Contributing to Living Room MR

Thank you for contributing to **Living Room MR** — an open-source Unity 6 + Meta Quest mixed-reality room-scale building and tower-defense starter kit!

## Architecture Invariants

1. **Zero-SDK Desktop Playability**: The default compile path (without `LIVING_ROOM_META`) must always open and play cleanly inside a stock Unity 6 (`6000.0.66f2`) 3D project via **Living Room MR → Open Desktop Build Demo**, so placement math, concave polygon checks, grid route previews, and 3-wave combat can be tested without a headset.
2. **Compile-Symbol Isolation**: Quest-specific types (`MRUK`, `OVRHand`, `NavMeshSurface` obstacle hooks) must remain gated behind `#if LIVING_ROOM_META` and `#if LIVING_ROOM_NAV`.
3. **Read-Only Spatial Data**: Never mutate MRUK scene objects directly; generate and revalidate dedicated room proxy colliders under `MetaRoomAdapter` and mark displaced placements via `PlacedBuilding.RepositionReason`.

## Verification Before Opening a PR

### 1. Standalone C# Geometry & Route Checks (No Unity Editor Required)

Using a Roslyn `csc` developer shell from the repository root:

```powershell
csc /nologo /out:$env:TEMP/RouteChecks.exe Tools/RouteChecks.cs Assets/LivingRoomMR/Runtime/Demo/GridRoute.cs
& "$env:TEMP/RouteChecks.exe"

csc /nologo /out:$env:TEMP/GeometryChecks.exe Tools/GeometryChecks.cs Assets/LivingRoomMR/Runtime/Room/BuildSurface.cs Assets/LivingRoomMR/Runtime/Room/RoomPolygonMesh.cs
& "$env:TEMP/GeometryChecks.exe"
```

### 2. Unity Editor Play Mode Checks

Open the project root in Unity `6000.0.66f2` and run:
- **Living Room MR → Open Desktop Build Demo** (test drag, `R` rotation, route preview, **Start waves**, and **Restart**)
- **Living Room MR → Run Placement Checks**
- **Living Room MR → Run Round Restart Checks**

## Pull Request Checklist

- [ ] `.meta` files included for any added or moved files under `Assets/LivingRoomMR/`.
- [ ] `Tools/RouteChecks.cs` and `Tools/GeometryChecks.cs` pass.
- [ ] Both `README.md` (Chinese) and `README_EN.md` (English) updated if user-facing setup or gameplay rules change.
