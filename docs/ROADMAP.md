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

Current implementation: the runtime now plays a three-inning visitors-versus-home quick game with authoritative counts, walks, strikeouts, runs, runners, side changes, extras, and walk-offs. Fair balls resolve deterministically through readable automatic plays: the responsible member of the four-person defense takes a visible reaction beat, accelerates through a bounded role-appropriate pursuit range, secures an attainable air catch or ground pickup, and makes a visible throw when required; the live batted ball and trail are retired at that secure beat. Pursuit distance, fielder arrival, ball-available time, catch reach, pickup/transfer, throw arrival, and runner arrival are retained on the `AutomaticPlayPlan` so the complete decision can be inspected. Air pursuit applies an additional retreat cost and reduced reach for balls over a defender's head; the pitcher cannot qualify after the ball has passed more than a short step behind the mound. On an uncaught air ball, the responsible defender chases the simulated final bounce/roll point rather than stopping at first landing. Ground defense requires fielding setup before the ball reaches a defender's lane; if nobody can intercept in time, the ball continues to a deeper retrieval point instead of stopping at the old 22-meter outfielder line. Dynamic runners traverse the true camera-relative diamond geometry from the authoritative hit result—first/right field and third/left field now share one explicit coordinate convention—and a force out is awarded only when the secured-ball throw beats the forced runner. A fixed solid-contact regression set produces three reachable outs and nine hits, preserving obvious catches while leaving believable gaps. Batted-ball prediction now integrates the same drag, Magnus, continuous contact-derived spin, steady wind, surface bounce, and fence planes as live flight; direct wall clearance is a home run, while the enlarged right-field cove awards a double only after a fair-territory bounce hops the wall. Three kayakers scramble toward any resolved cove splash. Turf, dirt, and cedar provide different bounce/friction behavior. The pitcher locks a quick visible pulsing power meter at throw input; visible yard wind is game-owned, starts at a bounded random value, and shifts between half-innings while input is blocked. Each game seeds different six-pitch sets for the user and CPU, guarantees a true fastball in both, shows the relevant repertoire in the batting/pitching HUD, and constrains each pitcher to their own set. Side-change presentation is shortened to keep role swaps moving. The widened foul lines now contain the left/right defenders and meet the backyard wall corners. The default presentation now uses a responsive broadcast-inspired scorebug, one live-play callout, and one contextual role strip; onboarding, pause, and final states share that visual language. Former lab panels remain explicitly opt-in with `F2` and identify themselves as telemetry.

The game-facing audio/settings slice now supplies replaceable semantic hooks, fixed-seed procedural placeholder cues, bounded priority/repetition behavior, persistent master/SFX levels in the matched pause UI, and F2-only live tuning. Remaining exit work is outside-player tuning of automatic play pace and outcome thresholds, representative Windows validation, and complete games without developer guidance.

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

1. Run outside-player three-inning sessions from standalone builds and validate game length, the tuned automatic-play attainability model, the pitching power pulse, automatic wind shifts, and runner readability.
2. Test the responsive broadcast scorebug, role strip, onboarding, and live-play callouts with outside players; keep lab telemetry off by default.
3. Tune delivery cadence, CPU command variance, swing windows, contact assistance, and trajectory readability from those sessions.
4. Capture golden trajectories for the five quick-select pitches as regression fixtures.
5. Replace the legally safe procedural SFX placeholders with authored assets after outside sessions establish the final cue mix; keep the semantic event boundary unchanged.
6. Validate frame pacing and presentation on a representative Windows build.
7. Keep controllable fielding/baserunning, teams/rosters, seasons, and multiplayer in their later milestones.
