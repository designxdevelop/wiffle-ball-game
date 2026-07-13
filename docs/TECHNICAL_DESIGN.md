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

## Presentation architecture

- The playable turf, dirt, plate, mound, chalk, backstop, strike zone, and targets are original procedural geometry created at runtime. World-space procedural shaders provide restrained mowing, soil, fog, and sky variation without third-party textures.
- A shared box collider under the layered turf/dirt presentation prevents balls from settling below the rendered field. The low-profile mound has its own static mesh collider, and left/center/right walls use continuous boundary colliders.
- The reusable backyard scenery kit is generated headlessly from `tools/blender/generate_backyard_scenery.py`; its editable source is retained in `art/blender/backyard_scenery.blend` and Unity assigns the runtime URP materials after FBX import.
- Player meshes are generated headlessly in Blender from `tools/blender/generate_backyard_players.py`; the editable source is retained in `art/blender/backyard_players.blend` and the exported FBX resources are imported by Unity.
- Pitcher and batter geometry use a skinned armature. Unity drives named bones for handed grip, swing pose, windup, drive leg, stride leg, release, and follow-through. Contact and power swings complete their follow-through on contact or a miss; bunts retain a compact stop.
- Batter handedness mirrors the stance, grip, aim, and swing. Pitcher handedness mirrors the throwing arm, delivery pose, release point, perforation/wake axes, and axial spin vector so horizontal break reverses while vertical break is preserved.
- Pitch creation is delayed until the visual delivery reaches release, keeping CPU reads and the physical trajectory synchronized with the animation.
- Role cameras remain presentation-only. The batter view is centered on the pitcher–plate axis; the pitcher view uses an offset over-shoulder composition.
- On meaningful contact, the camera eases behind and above the batted trajectory, looks slightly ahead of the ball, and returns smoothly to the active role view. Weak contact and bunts retain the stable role camera.
- Completing the hit-follow return emits an at-bat completion event. Batting resets automatically and, when the player is batting, the matchup controller schedules the next CPU pitch.
- Contact presentation exposes swing/contact events as sound-ready hooks and adds a restrained flash, camera impulse, and trail change. It does not modify global time scale, so input and physics remain responsive.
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
- `AutomaticFieldResolver` consumes visible contact telemetry—exit vector, speed, launch angle, and contact quality—and deterministically maps it to fair/foul, field zone, out, hit, wall, or pool-rule results. Air outs require a catch classification. A grounded ball becomes an out only when modeled intercept, pickup/transfer, throw-flight, and runner-arrival times show the ball winning a force at first or second. It does not add hidden RNG to human contact.
- CPU pitch choice, command error, takes, chase decisions, aim, and swing timing retain bounded variation. Those decisions still enter the same pitch, contact, and rules boundaries as human commands.
- The current four-person defense uses the existing modeled pitcher plus left, center-rover, and right fielders. A responsible fielder moves toward the projected landing area while authority remains in the automatic resolver.
- Runners and fielders are presentation consumers of authoritative state. Controllable fielding and baserunning can later replace the automatic resolver by submitting the same `PlayOutcome` boundary without changing count, score, or inning logic.

## Presentation modes

Normal play shows a compact scorebug, contextual input strip, transient play result, onboarding, pause, and final score. The original pitch/contact panels are hidden by default and toggled with `F2` as lab telemetry. This keeps tuning information available without making the player-facing game read like a developer prototype.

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
- Human playtests as the release gate for feel
