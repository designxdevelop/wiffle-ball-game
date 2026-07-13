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

Current status: the technical loop and first visual-readability pass are implemented. Swept contact, swing types, aiming, role-based CPU play, camera feedback, synchronized delivery, skinned original player models, and contact telemetry are in place. Human feel-tuning and repeated outside playtests are still required before this milestone exits.

## Milestone 3 — One inning (weeks 9–12)

- Add counts, outs, scoring, pitcher AI, and turn transitions
- Resolve batted balls through simple field zones
- Add pause, restart, settings, and onboarding
- Produce Windows and macOS builds

Exit: an outside player completes an inning without developer guidance.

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

1. Install Unity 6 and run the generated Pitch Lab.
2. Run edit-mode tests and fix any editor-version API differences.
3. Record baseline curve, riser, drop, and knuckle trajectories.
4. Tune ball mass, drag, lift, spin decay, and field scale against video references.
5. Choose the first expressive pitching-control experiment.
6. Begin the swept-contact Batting Lab only after Pitch Lab exit criteria are met.
