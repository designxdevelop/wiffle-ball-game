# Prototype Roadmap

The order is designed to retire the largest product risks first. Dates begin when regular development time starts; they are planning ranges, not promises.

## Milestone 0 — Foundation (week 1)

- Establish the game vision and first-playable boundary
- Initialize Unity and version control
- Create a tuning-friendly physics architecture
- Document naming and trademark constraints

Exit: the repository opens, the Pitch Lab runs, and physics tests pass.

## Milestone 1 — Pitch Lab (weeks 2–4)

- Tune drag, lift, asymmetric movement, and spin decay
- Replace keyboard-only pitch presets with an expressive input experiment
- Add trajectory comparison and slow motion
- Add strike-zone result detection
- Capture baseline trajectories as regression fixtures

Exit: four readable, repeatable, enjoyable pitch families respond correctly to wind.

## Milestone 2 — Batting Lab (weeks 5–8)

- Implement swept bat contact
- Add timing, aim, bat path, launch angle, and exit-speed feedback
- Add camera, sound, hit pause, and controller feedback
- Run repeated pitch/contact playtests

Exit: testers choose to continue batting without progression rewards.

Current status: the technical loop and a cohesive visual-readability pass are implemented. Swept contact, swing types, aiming, role-based CPU play, camera feedback, synchronized delivery, persistent targeting, skinned original player models, an original Blender scenery kit, procedural ground/sky treatment, and contact telemetry are in place. Human feel-tuning and repeated outside playtests are still required before this milestone exits.

## Milestone 3 — Quick game rules (weeks 9–12)

- Add counts, outs, scoring, pitcher AI, and turn transitions
- Resolve batted balls through simple field zones
- Add pause, restart, settings, and onboarding
- Produce Windows and macOS builds

Current implementation: the runtime now plays a three-inning visitors-versus-home quick game with authoritative counts, walks, strikeouts, runs, runners, side changes, extras, and walk-offs. Fair balls resolve deterministically through readable automatic zones. The pitcher and three modeled fielders form a compact wiffle-ball defense; the responsible fielder visibly breaks toward the projected landing area. The normal HUD is game-first, while the former lab panels are available with `F2`.

Remaining exit work: tune modeled fielder movement and automatic outcome thresholds from standalone play, add final settings/audio treatment, validate a representative Windows build, and have outside players complete games without developer guidance.

Exit: an outside player completes a three-inning game without developer guidance.

## Milestone 4 — Vertical slice (months 4–9)

- One polished backyard with distinctive ground rules
- Two small teams and a memorable initial roster
- Basic controllable fielding and baserunning
- Quick Game
- Wind plus one additional weather condition
- Representative art, animation, audio, menus, and accessibility settings

Exit: the game can be shown publicly without explaining away its core experience.

## Milestone 5 — Small complete game

- Multiple fields
- Draft and season modes
- Create-a-player
- Player development and statistics
- Local multiplayer
- Content pipeline and save migration

Exit: a complete premium single-player/local product.

## Milestone 6 — Online evaluation

- Reassess audience, budget, latency requirements, and operational capacity
- Prototype authoritative one-versus-one play
- Add lobbies, reconnects, matchmaking, reporting, and compatibility gates only if the prototype succeeds

Online multiplayer is an evidence-gated expansion, not a launch promise.

## Immediate backlog

1. Run complete three-inning sessions from the macOS standalone build and tune game length, automatic field zones, and fielder break speed.
2. Test onboarding and normal-play HUD comprehension with outside players; keep lab telemetry off by default.
3. Tune delivery cadence, CPU command variance, swing windows, contact assistance, and trajectory readability from those sessions.
4. Capture golden trajectories for the five quick-select pitches as regression fixtures.
5. Add sound assets through the existing sound-ready pitch, swing, contact, out, run, and side-change hooks.
6. Validate frame pacing and presentation on a representative Windows build.
7. Keep controllable fielding/baserunning, teams/rosters, seasons, and multiplayer in their later milestones.
