# Backyard Wiffle Ball Game

A 3D arcade-simulation sports game about the movement, improvisation, and neighborhood rivalries of backyard plastic-ball baseball.

The project is currently in pre-production and begins with a **Pitch Lab**: a deliberately small playable prototype for tuning pitches, wind, ball aerodynamics, and the strike-zone experience before building full games or management modes.

## Current prototype

The Pitch Lab currently provides:

- Four pitch presets: curve, riser, drop, and knuckle
- A custom aerodynamic force model layered on Unity physics
- Wind and gust simulation
- A code-generated backyard test scene
- On-screen controls and a live flight readout
- Edit-mode tests for the aerodynamic model

Controls:

| Input | Action |
| --- | --- |
| `1`–`4` | Select pitch |
| `Space` | Throw selected pitch |
| `Left` / `Right` | Change crosswind |
| `R` | Reset wind |

## Opening the project

1. Install Unity Hub.
2. Install Unity `6000.0.79f1` (Unity Hub and this editor are installed on the current development Mac).
3. In Unity Hub, choose **Add project from disk** and select this repository.
4. Allow Unity to import the project.
5. Open `Assets/Scenes/PitchLab.unity` if it is not opened automatically.
6. Enter Play mode.

The scene is generated on the first successful Unity import by `PitchLabProjectSetup`. It can also be regenerated from **Wiffle Ball → Create Pitch Lab Scene**.

## Project map

- `docs/GAME_VISION.md` — product identity and design pillars
- `docs/FIRST_PLAYABLE.md` — exact scope and acceptance criteria for the first playable
- `docs/TECHNICAL_DESIGN.md` — physics and code architecture
- `docs/ROADMAP.md` — milestone order and explicit deferrals
- `Assets/WiffleBallGame/Scripts` — prototype runtime code
- `Assets/WiffleBallGame/Tests` — edit-mode physics tests

## Verification

Run the automated edit-mode verification:

```sh
./scripts/verify.sh
```

Create a local macOS build:

```sh
./scripts/build-macos.sh
```

Tests are also available in **Window → General → Test Runner → EditMode** inside the editor.

## Naming note

“Wiffle” is a registered trademark. The repository name and design documents use it descriptively during development; a commercial title and final equipment designs must be original unless a license is obtained.
