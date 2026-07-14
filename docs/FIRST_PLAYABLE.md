# First Playable Specification

## Goal

Prove that the pitcher-versus-batter interaction is enjoyable without progression, licensed content, or presentation-heavy rewards.

The first playable is complete when a tester willingly spends 15 minutes alternating between pitching and batting because the ball movement, timing, contact, and feedback are satisfying.

## Included

### Pitching

- Four distinct pitch families: curve, riser, drop, and knuckle
- Aim, velocity, spin, and orientation expressed through approachable controls; the human pitcher locks velocity by timing a visible power pulse
- Visible wind direction and strength
- Practice trails that explain ball movement
- Strike, ball, foul, and contact detection

### Batting

- One swing action with analog or cursor-based aim
- Timing and bat-path influence on contact
- Contact outcomes ranging from foul tip to home run
- Readable feedback for early, late, under, over, and solid contact

### Game shell

- One backyard test field
- Three-inning quick game with three outs per side, extras, and walk-offs
- One placeholder pitcher and batter
- Basic score, count, and result presentation
- Controller and keyboard support
- Restart and pause

### Fielding boundary

For the first playable, batted-ball outcomes use landing zones and automatic resolution. The defense is intentionally wiffle-ball-sized: the pitcher plus three fielders. The responsible modeled fielder visibly breaks to the deterministic intercept, secures an air catch or ground pickup, and makes a readable throw toward the correct force or return base. Batter-runners and occupied runners move along the actual diamond before the result is applied. Air outs require a completed catch; grounded-ball outs require a deterministic race in which intercept, pickup/transfer, and throw time beats the forced runner to first or second. Pickup, throws, catches, and baserunning are not yet directly controlled. Fully controllable fielders belong to the next milestone.

The enlarged pool is a right-field cove homage with visible kayakers. A fair ball clearing the wall on the fly is a home run whether it lands in the cove or elsewhere. The cove-specific double applies only when the ball first bounces in fair territory, then hops over the wall and splashes down. Kayaker movement consumes that resolved splash point and does not decide the rule.

## Explicitly excluded

- Season mode
- Drafting and team management
- Create-a-player
- Character progression
- Multiple finished stadiums
- Online multiplayer
- Commentary system
- Final character art and animation
- Advanced baserunning
- Dynamic rain or snow

## Acceptance criteria

### Pitch differentiation

- A blind observer can distinguish the four pitch families by their flight paths.
- Repeating the same input under the same steady conditions produces a recognizably repeatable result.
- Crosswind changes the flight in the expected direction.
- A knuckleball varies within a tuned, bounded range rather than behaving as unrestricted randomness.

### Batting quality

- Contact cannot tunnel through the bat at maximum supported pitch and swing speeds.
- Early and late swings produce meaningfully different horizontal directions.
- Bat angle produces meaningfully different launch angles.
- Solid contact has unmistakable visual, audio, and controller feedback.
- Small timing/contact changes produce bounded continuous launch, spray, speed, and spin changes rather than jumping between canned trajectories.
- A home run is announced only when the shared aerodynamic trajectory clears the actual fence plane above the wall.

### Usability

- A first-time tester can throw a pitch and swing without verbal instruction.
- Important physics feedback is visible in practice mode but can be disabled.
- The prototype maintains its target frame rate on the development Mac and a representative Windows PC.

### Playtest gate

At least five outside testers complete a session. Continue only if most report that they wanted another at-bat and can explain at least one cause-and-effect relationship in the pitching controls.

## Current implementation slice

The repository now promotes the Pitch and Batting Labs into a game-facing three-inning loop. The implemented slice includes role-based human/CPU play, full-zone/off-edge pitch aiming and power, forgiving deterministic swept bat contact, contact/power/bunt swings, handedness, authoritative counts and scoring, visible automatic catch/pickup/throw sequences, dynamic basepath runners, a four-person modeled defense inside widened fair territory, extras/walk-offs, a responsive broadcast-style scorebug, concise live-play calls, contextual role controls, onboarding, pause/restart/final states, and explicitly opt-in lab telemetry.

Automatic fielding now couples reaction, acceleration, pursuit speed, role-specific reach, retreat difficulty, air-catch setup, ground-path interception, pickup/transfer, throw flight, and runner speed. The resulting plan retains those timing facts for regression tests; a fixed twelve-contact solid set resolves to three genuinely reachable outs and nine hits. A hard grounder can continue through a lane when no defender reaches its path in time. Pitchers time a quicker visible power pulse rather than setting power directly, and visible yard wind is automatically chosen and shifts only between half-innings. Each quick game seeds separate six-pitch sets for the user and CPU, guarantees at least one fastball in each, shows the opponent's set while batting and the user's numbered slots while pitching, and constrains selection to the appropriate repertoire.

The game-facing audio/settings slice is now implemented with replaceable semantic events, fixed-seed procedural placeholders, deterministic cue priority/repetition, persistent master/SFX controls in the pause UI, and F2-only live diagnostics. The next work is standalone and outside-player feel validation. Controllable fielding and baserunning, teams/rosters, seasons, multiplayer, commentary, and final authored audio remain later work.
