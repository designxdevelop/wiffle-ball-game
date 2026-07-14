# Technical Design

## Engine and target

- Unity 6
- C# runtime code
- Universal Render Pipeline (URP 17.5), selected early because Unity 6.5 deprecates the Built-In Render Pipeline
- Windows and macOS standalone builds
- Fixed-timestep gameplay simulation

## Core simulation rule

Unity collision and rigid-body systems handle contacts, ground impacts, and walls. Custom code calculates aerodynamic forces. Game rules consume physics results but do not directly manipulate presentation.

This separation allows the ball model to be tested without a scene and reduces the cost of later replay, AI, or networking work.

## Ball state

The flight model consumes:

- World velocity
- Angular velocity
- Perforated-hemisphere axis
- Ball radius and cross-sectional area
- Local wind velocity
- Air density
- Tunable drag, lift, asymmetry, and turbulence coefficients

The initial force model is:

`F = gravity + drag + spin lift + perforation asymmetry + bounded turbulence`

Gravity remains a Rigidbody force. `AerodynamicsModel` returns the non-gravitational aerodynamic force so it can be unit tested independently.

## Coordinate convention

- `+Z`: pitcher toward home plate
- `+Y`: upward
- `+X`: pitcher's right
- Ball local `+Y`: axis pointing toward the perforated hemisphere

## Force components

### Drag

Quadratic drag opposes velocity relative to the air:

`Fd = -0.5 * rho * area * Cd * speed^2 * direction`

### Spin lift

Lift direction comes from the cross product of angular velocity and air-relative velocity. Its coefficient is bounded to prevent unstable forces at extreme spin values.

### Perforation asymmetry

The projected perforation axis applies an additional lateral force. This is a tunable gameplay approximation, not a computational-fluid-dynamics claim.

### Turbulence

Low-frequency deterministic noise produces the knuckle effect. Its magnitude is bounded and scaled down as spin increases.

## Hitting architecture

Do not depend on a single discrete collision callback. Sweep the bat volume between its previous and current poses, determine the earliest contact, then calculate exit velocity from:

- Bat velocity at the contact point
- Incoming ball velocity
- Contact offset from the bat sweet spot
- Bat surface normal and swing plane
- Tuned restitution and tangential friction
- Optional player contact/power assistance

Game feel may adjust the physically derived result after contact, but those adjustments must be visible in debug telemetry.

The current Batting Lab implements this as a swept ball-versus-bat-segment query across consecutive fixed updates. Contact produces timing, quality, exit velocity, and launch-angle telemetry without replacing the aerodynamic flight model.

Quick-game contact uses an anisotropic deterministic assist volume: vertical/lateral aim stays tight while pitch-depth tolerance widens the playable timing window. The physical output remains continuous. Launch and spray include exact swept-contact position, bat velocity direction, incoming movement, timing, and handedness; speed uses incoming/bat energy plus sweet-spot quality; spin derives as continuous backspin/topspin and sidespin rather than a fixed vector. Assistance changes acquisition, never adds RNG to human contact.

After contact, every pitch family switches to one shared batted-ball aerodynamic configuration. Batted turbulence is zero and wind uses the explicit steady component, so identical human inputs produce identical velocity, spin, flight, and outcome. Deep flies use correctly signed backspin (`cross(exitDirection, up)` for flight toward the yard); topped balls receive topspin.

## Presentation architecture

- The playable turf, dirt, plate, mound, chalk, backstop, strike zone, and targets are original procedural geometry created at runtime. World-space procedural shaders provide restrained mowing, soil, fog, and sky variation without third-party textures.
- A shared box collider under the layered turf/dirt presentation prevents balls from settling below the rendered field. The low-profile mound has its own static mesh collider, and left/center/right walls use continuous boundary colliders.
- The reusable backyard scenery kit is generated headlessly from `tools/blender/generate_backyard_scenery.py`; its editable source is retained in `art/blender/backyard_scenery.blend` and Unity assigns the runtime URP materials after FBX import.
- Player meshes are generated headlessly in Blender from `tools/blender/generate_backyard_players.py`; the editable source is retained in `art/blender/backyard_players.blend` and the exported FBX resources are imported by Unity.
- Pitcher and batter geometry use a skinned armature. Unity drives named bones for handed grip, swing pose, windup, drive leg, stride leg, release, and follow-through. Contact and power swings complete their follow-through on contact or a miss; bunts retain a compact stop.
- Batter handedness mirrors the stance, grip, aim, and swing. Pitcher handedness mirrors the throwing arm, delivery pose, release point, perforation/wake axes, and axial spin vector so horizontal break reverses while vertical break is preserved.
- Pitch creation is delayed until the visual delivery reaches release, keeping CPU reads and the physical trajectory synchronized with the animation.
- In the quick game, human pitch power continuously pulses through the already supported `0.65–1.15` solver range. Throw input snapshots that value before the visual delivery; CPU power continues to enter through the same explicit solver parameter.
- Quick-game steady crosswind is seeded at restart, clamped to a visible non-calm range, and eased to a new target during the input-blocked half-inning transition. Direct wind adjustment remains disabled for the player.
- Quick-game restart shuffles the existing pitch catalog twice into different six-pitch sets for the user and CPU, replacing the last slot with a seeded fastball-family choice only when a sampled set lacks one. The batting strip exposes the CPU set, the pitching strip exposes the user's numbered assignments, and each selection path is restricted to its own explicit repertoire array.
- Role cameras remain presentation-only. The batter view is centered on the pitcher–plate axis; the pitcher view uses an offset over-shoulder composition.
- Mouse pitch aim raycasts from the angled pitcher camera to the plate plane and shares the same explicit clamp as WASD/CPU aim, covering the full zone plus intentional off-edge targets. One corrected world-space reticle represents that aim; there is no duplicate camera-space target.
- On meaningful contact, the camera eases behind and above the batted trajectory, looks slightly ahead of the ball, and returns smoothly to the active role view. Weak contact and bunts retain the stable role camera.
- Completing the hit-follow return emits an at-bat completion event. Batting resets automatically and, when the player is batting, the matchup controller schedules the next CPU pitch.
- Contact presentation exposes swing/contact events as sound-ready hooks and adds a restrained flash, camera impulse, and trail change. It does not modify global time scale, so input and physics remain responsive.
- Game-facing audio consumes replaceable semantic feedback events rather than reading or mutating physics. Pitch release/catch, contact quality, official foul/strike/out results, fielder security/throw, base arrival/safe calls, cove splashes, side changes, and final results publish at their existing presentation milestones. `BackyardGameRules`, `PlayOutcome`, and `AutomaticFieldResolver` remain audio-free and authoritative.
- The first-playable sound library is generated once from fixed-seed procedural oscillators/noise and cached in pooled audio sources. A bounded policy caps concurrent voices, prioritizes official transitions/results over texture cues, and suppresses repeated cues with deterministic cooldowns. Authored clips can later replace the procedural provider without changing gameplay publishers.
- Master and SFX values use versioned persistent keys and apply only at the presentation sink. Cue gain, pitch, repetition diagnostics, and replay remain session-only lab controls behind F2; normal game presentation starts with all lab telemetry hidden.
- Human swing resolution is deterministic: power success is not gated by RNG. Power uses a slightly later load than contact, a larger swept-contact assist radius, and a higher exit-speed/launch profile; tuning keeps its nominal impact cadence close enough to contact that the input remains learnable.
- Realtime directional shadows are disabled during this procedural prototype. Moving cascades visibly crawled during ball tracking; stable ambient/directional lighting is the intentional placeholder until an authored baked-lighting pass.

## Data boundaries

Long-lived content should eventually use ScriptableObjects:

- Player archetypes and ratings
- Pitch definitions
- Bats and balls
- Field rules and environmental coefficients
- Teams and uniforms

Prototype tuning values currently live on components so they can be edited rapidly. Promote them to assets after the underlying categories stabilize.

## Game rules and automatic fielding

- `BackyardGameRules` owns the authoritative score, inning/half, count, outs, bases, plate appearances, extras, and game-over state. It is presentation-free and covered by edit-mode tests.
- Pitch crossing produces an explicit called-ball/called-strike or swinging-strike input. Contact remains deterministic for the human player and feeds a separate automatic field resolver.
- `AutomaticFieldResolver` consumes visible contact telemetry—exit vector, speed, spin, contact point, launch angle, and contact quality—and deterministically maps it to fair/foul, field zone, out, hit, wall, or cove results. Its fixed-step predictor integrates the same `AerodynamicsModel`, batted config, spin decay, steady wind, turf rebound, and fence planes as the Rigidbody. It interpolates center/side-wall crossings and requires the ball center to pass above wall height plus ball radius. Direct clearance is always a home run, including a cove splash; a cove double requires a recorded fair-territory ground contact followed by an above-wall crossing and a landing inside the cove bounds. A below-wall crossing becomes a wall contact, never a home run. Its `BattedBallFlight` retains both first-landing and final retrieval points/times. Its `PlayOutcome` includes an `AutomaticPlayPlan` containing the responsible fielder, intercept/splash point, security type/time, throw target/arrival, runner arrival, awarded bases, and race result. The plan also exposes pursuit distance, reaction/acceleration-aware fielder arrival, ball-available time, and maximum catch reach. Air outs require both arrival-plus-setup before landing and role-appropriate maximum reach; hang time alone cannot authorize an implausible cross-yard catch, and a pitcher is ineligible once the ball is materially behind the mound. Uncaught air balls are pursued through their final bounce/roll point. Ground-path interception requires the defender to finish setup before ball arrival. A grounded ball becomes an out only when the same pursuit model, ground pickup, transfer, throw flight, and basepath-distance-derived runner arrival show the ball winning a force at first or second. It does not add hidden RNG to human contact.
- CPU pitch choice, command error, takes, chase decisions, aim, and swing timing retain bounded variation. Those decisions still enter the same pitch, contact, and rules boundaries as human commands.
- The current four-person defense uses the existing modeled pitcher plus left, center-rover, and right fielders. Foul lines extend to the real wall corners so both corner fielders begin inside playable fair territory.
- The behind-batter camera looks toward negative world Z and therefore mirrors world X on screen. First base, right field, the right fielder, and the cove consistently use negative world X; third/left field use positive world X. A regression test locks this convention so presentation labels and runner routes cannot silently swap sides again.
- `BackyardGameController` stages the supplied plan before calling `BackyardGameRules.Apply`: fielder reaction, accelerated pursuit, catch/pickup, throw flight, and runner arrival are visible before the result banner and state mutation. `AutomaticFielderVisual` reaches the intercept at the plan's measured arrival time instead of deriving an unrelated cosmetic speed. The physical batted ball is frozen, its trail cleared, and its renderers hidden at the catch/pickup beat before the separate throw visual begins. Static batter presentation is hidden while the batter-runner actor traverses a route derived from the authoritative `PlateResult`, preventing duplicate silhouettes or a single ending at the wrong base. `RightFieldCoveVisual` consumes resolved splash points and animates three kayakers without owning any scoring decision.
- Runners and fielders remain presentation consumers of authoritative state. Controllable fielding and baserunning can later replace the automatic resolver by submitting the same `PlayOutcome` boundary without changing count, score, or inning logic.

## Presentation modes

Normal play shows a compact broadcast-inspired scorebug, one contextual batting/pitching strip, and one staged live-play callout. Onboarding, pause, side-change, and final-score states use the same restrained off-black/gold visual system. `BackyardHud` renders these against a stable reference canvas with height-led scaling and a minimum readable scale, preventing shallow ultrawide windows from stretching or colliding fixed-pixel panels. The original pitch/contact panels are hidden by default and toggled with `F2` as explicitly labeled lab telemetry. This keeps tuning information available without making the player-facing game read like a developer prototype.

## Multiplayer preparation

Networking is deferred. Early code should nevertheless:

- Express player actions as commands rather than arbitrary scene mutations
- Keep official game state in one rules controller
- Avoid making presentation objects authoritative
- Make random seeds explicit
- Record pitch and swing inputs for replay/debugging

Unity physics should not be assumed deterministic across machines. A future online implementation should make a host or server authoritative over the ball and game state.

## Testing strategy

- Edit-mode unit tests for force direction, zero-relative-air behavior, bounds, and wind response
- Play-mode trajectory tests after Unity is installed
- Golden trajectory captures for tuned pitch presets
- Automated checks for tunneling at supported ball and bat speeds
- Edit-mode checks for deterministic catch/pickup plans, force-base selection, ball-versus-runner arrival, authoritative runner destinations, simulated wall clearance, direct cove home runs versus bounce-over cove doubles, fair-territory defender placement, batting-assist/timing bounds, continuous contact response, correct spin lift, handed spray mirroring, and angled-camera pitch aim across zone/off-edge targets
- Fixed fielding fixtures for a reachable catch, a ball that must fall, ground-ball force wins/losses, and exact hit/out distribution across representative solid contact
- Edit-mode checks for reference, ultrawide, and very shallow HUD scale behavior
- Edit-mode checks for semantic audio mapping, cue priority/repetition decisions, settings persistence through an isolated store, and finite fixed-seed procedural samples
- Human playtests as the release gate for feel
