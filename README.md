# 2D Hill Race (Unity 2022.3 LTS)

A 2D physics-based hill-climbing racing game built in Unity featuring wheel-joint suspension physics, fuel management, persistent garage upgrades, multi-layer infinite parallax backgrounds, procedural SFX, and 3 playable tracks.

## Key Features

- **2D Vehicle Physics (`CarController`)**: `WheelJoint2D` drive motors and suspension, in-air pitch torque control, roof-crash detection with grace delay, wheel-ground dust particles, and dynamic upgrade integration.
- **Multi-Layer Infinite Parallax Background (`BackGround`)**:
  - Full-screen dynamic sky fitting (`back1`) across any aspect ratio or camera zoom.
  - Seamless horizontally-tiling cloud (`back2`) and mountain (`back3`) layers with horizon skirt fill and vertical drift clamping (no floating cutoffs on steep hills/valleys).
  - Distinct per-level atmosphere presets across `Level1`, `Level2`, and `Level3`.
- **Fuel & Pickup System (`FuelSystem`, `PickupItem`)**: Real-time idle and throttle fuel consumption, low-fuel HUD warning, collectible coins, and fuel canisters.
- **Garage & Persistent Progression (`UpgradeManager`, `GaragePanelUI`)**: 4 upgrade categories (*Engine*, *Fuel Tank*, *Suspension*, *Tires & Air Balance*, levels 1–5) plus per-level completion and best-time records persisted via `PlayerPrefs` JSON.
- **Camera & HUD (`CameraController`, `RaceHUD`, `RaceGameManager`)**: Velocity-based camera lookahead and speed zoom, track progress bar, run timer, Pause & Level Select menu (`Esc`), Game Over / Level Complete summaries, and touch/mouse pedal controls.
- **Procedural Audio (`RaceAudioManager`)**: Runtime-synthesized coin, fuel, upgrade, crash, victory, and speed-pitched engine audio with persistent mute toggle.
- **Editor Automation (`RaceMechanicsSetupTool`)**: One-click `Tools -> 2D Race` menu utilities to configure backgrounds, `CAR.prefab`, UI, and pickups across all scenes.

## Controls

- **Gas / Air Pitch**: `D` / `Right Arrow` or on-screen Gas pedal
- **Brake / Reverse / Air Pitch**: `A` / `Left Arrow` or on-screen Brake pedal
- **Pause & Level Select**: `Esc` or `ПАУЗА` button

## Setup in Unity Editor

1. Open the project in **Unity 2022.3 LTS** (`2022.3.62f3`).
2. In the top menu, run **`Tools -> 2D Race -> Setup Fuel, Coins & Upgrades (All Scenes)`** (or **`Setup Parallax Backgrounds (All Scenes)`** to refresh backgrounds only).
3. Open `Assets/Scenes/Level1.unity` and press **Play**.
