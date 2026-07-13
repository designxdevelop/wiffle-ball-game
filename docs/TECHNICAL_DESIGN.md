# Technical Design

## Engine and target

- Unity 6
- C# runtime code
- Built-in render pipeline for the earliest prototype; choose the final render pipeline at the vertical-slice art test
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

## Hitting architecture (next slice)

Do not depend on a single discrete collision callback. Sweep the bat volume between its previous and current poses, determine the earliest contact, then calculate exit velocity from:

- Bat velocity at the contact point
- Incoming ball velocity
- Contact offset from the bat sweet spot
- Bat surface normal and swing plane
- Tuned restitution and tangential friction
- Optional player contact/power assistance

Game feel may adjust the physically derived result after contact, but those adjustments must be visible in debug telemetry.

## Data boundaries

Long-lived content should eventually use ScriptableObjects:

- Player archetypes and ratings
- Pitch definitions
- Bats and balls
- Field rules and environmental coefficients
- Teams and uniforms

Prototype tuning values currently live on components so they can be edited rapidly. Promote them to assets after the underlying categories stabilize.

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

