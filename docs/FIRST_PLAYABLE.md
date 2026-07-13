# First Playable Specification

## Goal

Prove that the pitcher-versus-batter interaction is enjoyable without progression, licensed content, or presentation-heavy rewards.

The first playable is complete when a tester willingly spends 15 minutes alternating between pitching and batting because the ball movement, timing, contact, and feedback are satisfying.

## Included

### Pitching

- Four distinct pitch families: curve, riser, drop, and knuckle
- Aim, velocity, spin, and orientation expressed through approachable controls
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
- One inning with three outs
- One placeholder pitcher and batter
- Basic score, count, and result presentation
- Controller and keyboard support
- Restart and pause

### Fielding boundary

For the first playable, batted-ball outcomes may use landing zones and automatic resolution. Fully controllable fielders belong to the next milestone. This keeps the first proof centered on pitching and batting.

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

### Usability

- A first-time tester can throw a pitch and swing without verbal instruction.
- Important physics feedback is visible in practice mode but can be disabled.
- The prototype maintains its target frame rate on the development Mac and a representative Windows PC.

### Playtest gate

At least five outside testers complete a session. Continue only if most report that they wanted another at-bat and can explain at least one cause-and-effect relationship in the pitching controls.

## Current implementation slice

The repository now combines the Pitch and Batting Labs. The implemented slice includes role-based human/CPU play, pitch aiming and power, swept bat contact, contact/power/bunt swings, left/right stance, timing/contact telemetry, exit velocity, launch angle, synchronized pitcher delivery, persistent batter-side pitch targeting, and a presentation/readability pass built from original procedural and Blender-generated player/scenery assets.

The next work remains feel validation and tuning inside this lab. Innings, scoring, controllable fielding, teams, and stadium-scale polish remain deferred to later milestones.
