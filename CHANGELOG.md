# Changelog

All notable changes to this package are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [0.36.3]

### Changed

- The package published to the Asset Store no longer includes the tests, so it no longer refers to the
  test tools that buyers don't need. The tests stay in the GitHub repository.
- The package now asks for Input System 1.20.0, the version Unity already installs, instead of 1.19.0.

## [0.36.2]

### Fixed

- The Demo scene no longer logs "BoxCollider does not support negative scale" for each of its
  stations when you press Play. The panel of the station prefab had a negative thickness.

## [0.36.1]

### Changed

- **Samples**: the Demo stations are rearranged, sixteen on each side, so that the same colours face each other.

### Fixed

- **Samples**: hidden leftover components and an unused object removed from the Demo scene.
- The Impact sound is now listed in the Third-Party Notices.

## [0.36.0]

### Changed

- **Breaking**: the C# namespace is now `JFCartier.Whenever` (was `TIM.Whenever`), so it matches the package
  name. The assembly definitions follow (`JFCartier.Whenever`, `JFCartier.Whenever.Editor`...) and their GUIDs are
  unchanged, so scenes and prefabs stay linked. In your own code, replace `using TIM.Whenever;` with
  `using JFCartier.Whenever;`, and do the same in the references of your own assembly definitions.

## [0.35.0]

### Removed

- **Samples**: the three small games (Pong, Flappy and Invaders). The Demo sample keeps its two walkable scenes.

## [0.34.0]

### Added

- **Random Pick** Action: turns on one object of a list, chosen at random by Weight, and turns the others off. A
  chest, a random reward or a random spot needs no Variable, and every copy of a prefab draws for itself.
- **Samples**: a Random Pick station in the Demo, and a Loot Chest, the fifteenth station of the Showcase.

### Changed

- A **Condition Watcher** that is turned off and on again starts fresh, so its Actions run again if its Conditions
  are still met.
- **Showcase**: the stations are set in three rows of five, under the same sky and on the same ground as the Demo,
  with new lighting.
- **Documentation**: a recipe to move an object while a key is held, with no script.

## [0.33.0]

### Changed

- **Showcase**: every station has the same floor, with its sign on the left and its gate in the middle.
- **Showcase**: a small wooden sign gives the station's title and what to try. The game idea and the steps to build
  it now fill the screen while you stand on the **How to** pad in front of the sign.
- **Showcase**: torches replace the lamps and bulbs. The Switch lights two of them, and the Timed Door counts down
  with five.
- **Showcase**: the lever raises a gate, and the Pressure Plate has a single crate that E makes appear and takes
  away. Touching the flag shows an X where you will start again, and
  moving that X in the scene moves the restart point. The cannonball now disappears on the target with
  a sound.
- **Showcase**: the key and the coins turn and float.
- **Showcase**: you start in front of station 1, and the HUD labels end with a colon (**HP:**, **Coins:**, **Key:**, **Checkpoint:**).
- **Showcase**: the Timed Door help lists what it works without (sounds, countdown torches) apart, under
  **Optional**.

### Fixed

- **Looking At** Condition: the viewer's own body no longer hides the object. Walking backwards while watching it,
  a player could be judged as looking away.

## [0.32.0]

### Changed

- **Showcase**: real models replace the plain shapes (`Demo/Models`): gates, buttons, key, coins, lever, valve,
  cannon, target, flag, crates, statue and terminal. The Switch is now one of the buttons, and the key and coins
  glow a little.

### Fixed

- A highlight added on top (**Material** Action in mode **Add**, or a Hint Material with **Add On Top**) now
  covers the whole of a model with several materials, not just its last part.

## [0.31.0]

### Added

- **Demo**: a Required Tags station with the Options. A crate rests on the pad and does nothing, since only the
  Player triggers it.

### Changed

- **Showcase**: the stations are now game mechanics rather than technical demonstrations, and there are fourteen of
  them. The simplest are at the front and the most elaborate at the back, with no level signs. The progress board
  and the Welcome text are gone, and the zones keep Whenever's default settings (no Required Tags), so the steps
  list only what differs from the defaults and describe each move precisely.
- **Showcase**: new stations, a Timed Door, a Teleporter (a pad that sends you to an X) and a Pressure Plate (push a
  block onto it, or drop a temporary crate). The Lava station has a checkpoint flag.
  Several stations are renamed (Automatic Door, Valve Puzzle, Jump Pad). The Switch also shows that it can be used,
  and the Locked Door holds its own key.
- **Showcase**: a HUD always shows your health, coins, key and checkpoint, and which key to press where one is
  expected. The screen flashes red when the lava hurts you, less often than before.
- **Showcase**: each sign gives the game idea, then what to try, and Whenever's words are in gold in the steps.
- **Showcase**: the steps are written in a lighter font (Inter Regular) and are shorter, and a station with two
  mechanics has two boards of steps.
- **Showcase**: small bulbs above the door, like a lift, show the time left in the Timed Door. The Jump Pad no longer
  makes a sound when it launches.
- **Showcase**: there is twice as much room between the stations, and every trigger zone has the same low height.
- **Showcase**: the station floors have the diagonal stripes and the thin frame of the Demo. The signs are left aligned, with
  Inter Black kept for the titles, and the HUD keeps the same margin around its text.
- **Demo sample**: the trigger zones are no longer lit by the scene's lamps, and are a little fainter.
- **Demo sample**: walking into a loose Rigidbody pushes it (`PlayerMovement`, Push Speed).
- **Showcase**: the Bell, Anti-Gravity, Chest, Crates, Particles, Dimmer, Soundboard, Drawbridge, Sequence, Generator,
  Party, Drop, Message Board and Interaction Prompt stations are removed, with their unused sounds and animations.

## [0.30.4]

### Changed

- **Documentation**: the README example ends with "something happens", and the first illustration is labelled
  Trigger zone.

## [0.30.3]

### Changed

- **Documentation**: the README illustrations are redrawn without a border and only labelled Trigger, Condition and
  Action.

## [0.30.2]

### Changed

- **Documentation**: three small illustrations (trigger, Condition, Action) under the README example, and plainer
  sentences throughout the README and `Documentation~/`.

## [0.30.1]

### Changed

- **Documentation**: the README opens with a plainer pitch and a one-line example (event, Condition, Action).

## [0.30.0]

### Removed

- **Breaking**: 2D support. The **Collider Event 2D** component, the **Rigidbody 2D** Action, the `Trigger Zone 2D`
  prefab and the 2D handling in Transform and Instantiate Prefab are gone: Whenever works with 3D physics. The
  Demo 2D scene, the three 2D games (the 2.5D ones stay) and `PlayerMovement2D` go with them. A scene that used
  them keeps missing components.
- The **OSC** sample.

### Changed

- **Documentation**: the Quick start now disables a GameObject instead of calling Invoke Events, and says that
  Unity needs a Rigidbody for a trigger. The requirements say 3D only, and that Unity is deprecating the Built-in
  Render Pipeline and HDRP.

## [0.29.1]

### Changed

- **Documentation**: the README is now a short overview; the details moved, by topic, to `Documentation~/`.

## [0.29.0]

### Changed

- **Breaking**: the package name is now `com.jfcartier.whenever` (was `com.tim.whenever`). In a project that
  already uses it, rename that key in `Packages/manifest.json`. The C# namespace (`TIM.Whenever`) is unchanged.

## [0.28.2]

### Changed

- **Demo**: sounds are WAV files, and the four that peaked at the ceiling are slightly quieter.
- **Demo**: `New Material` is now `Demo Skybox`, `New Collider Event Example` is `Demo Station`, and `New AnimationAction`
  is `Demo Animation Action`. References are unaffected.
- The package no longer ships its development tools.

### Removed

- **Demo**: assets no scene used (six materials, three prefabs, an Animator Controller and its clip) and the rock model.

## [0.28.1]

### Fixed

- **Unity 6.6**: the package did not compile (the Hierarchy icons used an API that is now an error).
- **Enter Play Mode without Domain Reload**: Variables kept their value from one Play session to the next. They now
  start from their Initial Value (or their saved value, when Persistent) every time.
- A compiler warning in the Demo sample (`StationLabel.tag`).
- `Trigger Zone 2D` prefab: it was saved away from the origin, so it did not appear where expected.

### Changed

- README: an **Installation** section (Input System, TextMesh Pro Essentials); the sample descriptions are up to date.

## [0.28.0]

### Added

- **Demo: Set Text example**, in the Actions row: stay on the pad and a text counts the seconds (Repeat adds 1 to a new
  `Demo Counter` Variable every second, Set Text shows it with Keep Updated, and leaving the pad resets it). The stations
  after it moved one column along the street to make room.

### Changed

- **Demo: new colours and placement.** Zones and signs now match: Action green, Condition blue, Option purple, Variable
  red, Watcher yellow. The sign colours are in `StationLabel.ColorOf` (the sign text is written from that table, so hand
  edits to the text were lost when entering Play mode). The sample's materials are all directly in `Materials`, including
  the Showcase ones.
- **Demo: the Looking At station** now shows what happens while you don't look: its Condition is inverted, so looking
  away from the box moves it and paints it green; look back to see it. Leaving the pad puts it back.
- **Demo: the Velocity station** is now an instance of the New Collider Event Example prefab, like the other stations
  (it had been a plain copy). It behaves the same.

## [0.27.0]

### Added

- **Set Text Action**: writes a text on a TextMesh Pro text (UI or 3D), a UI Text or a TextMesh. `{0}`, `{1}`... in the text
  are replaced by the values of the Variables listed below it, so `Coins: {0}/{1}` shows a Coins and a Goal Variable.
  With **Keep Updated** (on by default) the text follows the Variables after the first run, each time one of them changes -
  a score, a coin counter, an ammo count - with no script and no polling. It warns about a missing Target, a Target with no text
  and a `{number}` with no Variable behind it.
- **Variable.Changed**: an event raised when a Variable's Runtime Value is set to a different value, or reset.

### Changed

- The package now depends on `com.unity.ugui` (2.0.0, which comes with Unity 6 and contains TextMesh Pro), and its
  runtime assembly references `Unity.TextMeshPro` and `UnityEngine.UI`.

## [0.26.1]

### Changed

- **Demo sample**: the two examples of your own are now called **Demo Custom Shake** and **Demo Custom Speed** (`DemoCustomShakeAction`,
  `DemoCustomSpeedCondition`), so that in the Add Action / Add Condition lists it is clear they come from the Demo, that
  they are examples of elements of your own, and that they are not part of the package. Their GUIDs are unchanged.

## [0.26.0]

### Added

- **Demo sample**: two examples of Actions and Conditions of your own, in `Scripts/Custom` (one file each, plus an
  assembly definition so they can be tested): **Shake** shakes a Transform for a while and puts it back (it has a
  Duration, so After Trigger waits for it, and a `CancelExecution`, so Exit Actions stop it) and **Speed** is met when the
  object that entered the zone goes faster or slower than a speed (Rigidbody, Rigidbody 2D or Character Controller). They
  are not placed in a scene yet: add them from the Add Action / Add Condition lists. Tested
  (`Tools~/ShowcaseTests/DemoCustomTests.cs`).

## [0.25.0]

### Changed

- **Renamed, so the package is not tied to a person**: the package name is now `com.tim.whenever` (was
  `com.jfcartier.whenever`), the namespace `TIM.Whenever` (and `.Editor`, `.Editor.Drawers`, `.Samples`, `.Osc`), and the
  assembly definitions follow (`TIM.Whenever`, `TIM.Whenever.Editor`, `TIM.Whenever.Osc`...; their GUIDs are
  unchanged, so references by GUID still work). **Breaking** for anyone who uses it: change the dependency's name in
  `Packages/manifest.json`, `using JFCartier.Whenever;` into `using TIM.Whenever;`, and the references in your own
  assembly definitions. The Add Action / Add Condition lists, the scenes and the prefabs are not affected.

## [0.24.1]

### Changed

- **OSC sample**: down to two files, `OscSendAction.cs` and `OscMessageCondition.cs`, instead of seven. The Action only
  has to write a message and the Condition only has to read one, so each carries what it needs and nothing is shared.
  Gone: the message class, the history, the monitor screen in the scene. Kept: bundles, values (float, int, bool, text,
  none), the brief press that is not missed, several Conditions on one port. New: a **Log Messages** option on the
  Condition, in place of the screen. The scene and the tests (`OscTests.cs`) follow.

## [0.24.0]

### Added

- **OSC sample**: an Action that sends an OSC message and a Condition that listens for one, to talk to TouchDesigner,
  an Arduino and the like. They are written outside the package, like a user's own, in a sample of their own (`Samples~/OSC`,
  with a scene: hold Space, the pad sends, the lamp lights through the network). The OSC codec (messages and bundles),
  a UDP sender and a listener on Unity's main thread need nothing else. Tested over a real UDP socket and in the scene
  (`Tools~/ShowcaseTests/OscTests.cs`).
- **README**: a "Writing your own Actions and Conditions" section. Whenever was already open - a class that derives
  from `ActionBase` or `ConditionBase`, in your own scripts or assembly, appears in the Add lists and works like the
  built-in ones - but nothing said so.
- **Tests**: a Condition and two Actions written outside the package (`Tests/Runtime/CustomElements.cs`), run in a
  zone and in a Condition Watcher with a Duration, `CancelExecution`, the entering object and a Condition gating the Actions,
  and checked in the Add lists (Edit Mode).

## [0.23.1]

### Fixed

- **Showcase**: the Drop station's block now goes back to where it started. Its reset used the world position as a
  local one, so the block came back far away.

## [0.23.0]

### Added

- **Rigidbody Action** and **Rigidbody 2D Action**: a **Velocity** option. It sets the body's speed (Set) or adds to
  it (Additive), in World directions or relative to the body's own rotation (Self). Setting it to zero stops the
  body. A kinematic Rigidbody, or a static Rigidbody 2D, is left alone. Off by default, so existing Actions are
  unchanged.
- **Instantiate Prefab Action**: an **Initial Velocity** (World, or Self: relative to the spawn point's rotation)
  given to the new object's Rigidbody or Rigidbody 2D, and a **Lifetime** after which it destroys itself. Both are
  off by default. A warning shows if a velocity is set and the prefab's root has no Rigidbody.
- **Demo**: a **Velocity** station (the box jumps), and the axes of the Instantiate Prefab station now go away after
  five seconds.
- **Showcase**: a fifth row, **Velocity**, with a cannon (Instantiate Prefab with a velocity and a lifetime) and a
  launch pad that throws crates back up (Rigidbody Action, Velocity). Twenty-six stations in all.

### Changed

- **Games**: the six games now use these options instead of workarounds. Paddles and ships move by setting a
  velocity while a key is held; the serve, the flap, the bullets, the bombs and the pipes are launched with a
  velocity and a lifetime; the Constant Forces, the "fly, then destroy" watchers and the Static/Dynamic trick are gone.

## [0.22.0]

### Added

- **Demo**: a `Games` folder with Pong, Flappy and Invaders, each as a 2D scene and a 2.5D scene (3D physics, a
  perspective camera), six in all. They are made of Unity and Whenever components only - no game script - and show
  what the package can build: keys held or pressed, Constant Forces to move and serve, Collider Events for goals and
  hits, Condition Watchers for the rules, spawners and score display, Variables for the state, and prefabs that move
  and destroy themselves. They use the built-in tags Player, Respawn, Finish and GameController, as a sample can't
  add tags.

### Fixed

- **Transform Action**: with Cancel Physics While Moving on, a Rigidbody 2D kept the speed it had and kept
  drifting while it was moved, then fell again at the old speed once the move ended. Its speed is now taken away
  for the move, as for a 3D Rigidbody. Setting a position without animating it does the same.

## [0.21.0]

### Added

- **Demo**: a **Watchers** section, stations with a Condition Watcher and no zone at all, so no collider is needed:
  Distance Watcher (walk toward the box), Input Watcher (hold E from anywhere), Looking At Watcher (look at the box)
  and the Variable Watcher.
- **Demo**: every station's sign now has a small coloured **tag** naming the concept it shows (Action, Condition,
  Option, Variable, Watcher; Collider is ready for later) above the title, and a **call to action** text at the
  bottom for the stations that need the player to do something (press E, look at the box...). The tag and the
  title are one TextMesh Pro text, so the tag never overlaps a title that wraps. New `StationLabel` script in the
  sample: pick the Concept and write the Title, the colours are in `StationLabel.ColorOf`.
- **Demo**: the Trigger For station drops three spheres on each of two plates, one set to Zone and one to Each
  Object, so the difference is visible: one run for the whole zone, or one per sphere. New `Demo Sphere` prefab.
- **Demo**: four materials for the new panels (`Demo Info Alpha`, `Demo Success Alpha 1`, `Demo Warning Alpha`,
  `Demo Stripes Watcher`).

### Changed

- **Demo**: the stations are now one street instead of rows: 15 columns of 5 m with a station on each side facing
  the other, in the order Actions, Conditions, Options, Variables, Watchers, with no gaps between categories. The
  Or Operator (now tagged Condition) and Hint Material come at the end of the Conditions, since the stations
  before them already use them.
- **Demo**: the HUD that shows the variable stays hidden until Set Variable has been used (to true or to false).
- **Demo**: all texts follow one pattern: the title is the Inspector's name for the setting, the line under it
  says what it does, in the third person, in sentence case, with no full stop. After Trigger is one station.

## [0.20.0]

### Added

- **Demo**: a `Whenever/Diagonal Stripes` shader (URP, unlit) and a `Demo Stripes` material: black diagonal stripes
  on a white background by default. Both colours (their alpha counts: see-through stripes or background), the
  number of stripes, their thickness, their direction and Depth Write are set on the material; the stripes follow
  the mesh's UVs.
- **Animation Action**: it can now set a Bool, Int or Float parameter of the Animator Controller, not only a
  Trigger (see Changed).
- **Demo**: a third row, **Zone Options**, with one station for each setting of a Collider Event that had none:
  After Trigger (Destroy, Do Nothing, Exit Actions), Hint Material, Hold Time (with a Holding Material), the Or
  operator, Repeat and Trigger For: Each Object (E drops a cube; every object that enters the plate turns green).
  New `Demo Cube` prefab for that last one.
- **Demo**: a fourth row, **Variables**, puts Set Variable (true and false), Variable and Variable Watcher side
  by side, with a HUD in the corner of the screen showing HasKey - red "false", green "true" - driven by a
  Condition Watcher with Exit Actions (no code). The Variable stations now undo themselves when the variable goes
  back to false (or when you leave), so you can set it as often as you like.
- **Demo**: each station's label has a smaller second line (a `Subtext` child in the Collider Event Example
  prefab) for the explanation, so the titles can stay short.
- **Demo**: the examples are rebuilt with a new prefab, **New Collider Event Example**: the zone (a footstep pad) is
  at the near end of a 9 m lane and the box it acts on at the far end, so every station reads the same way: step on
  the pad, watch the box. Same four rows and 5 m columns, with one-line explanations written the same way
  everywhere ("Enables or disables a component"), and a `New AnimationAction` clip and controller that keep the
  box at the lane's height. The zones' debug colour is fully transparent (the pad has a mesh).

### Changed

- **Animation Action**: the three fields (Stop Animation, Clip To Play, Trigger Name) are replaced by one **Effect**
  menu that shows only what it needs: Set Trigger, Set Bool, Set Int or Set Float (a parameter name, plus a value
  for the last three), Play Clip, or Stop. Existing Animation Actions are converted when they load; the
  `stopAnimation` and `triggerName` fields of the C# class are now `effect` and `parameterName`.
- **Demo**: the scene is now a grid. Actions, Conditions and Zone Options are three rows 20 m apart, each station
  in a 5 m column starting at the same x, in alphabetical order, all facing the same way; row signs say which is
  which, and you start next to them. Before, the stations were in rows with three different spacings and
  Variable, Set Variable and Scene stood on their own. The Or Operator station now works as often as you press
  E or Q. The Scene station's pad is now the size of a column, labels
  are short enough not to overlap, and the Variable stations say they need Set Variable first.

## [0.19.0]

### Added

- **Hierarchy icons**: a GameObject with a Collider Event (or Collider Event 2D) shows a green zone icon at
  the right of its row, one with a Condition Watcher an amber eye - with a count when it has several, faded
  when they're all turned off, and their Labels in the tooltip. The same icons now mark the components
  themselves (Inspector, Add Component). Can be turned off in **Preferences > Whenever**. Edit Mode tests
  for it (`Tests/Editor`).

- **Showcase**: five new stations - a valve to line up (Rotation Condition, Additive turns, a Condition
  Watcher with Exit Actions), crates that float (Rigidbody Action), coins (After Trigger: Set Inactive, an
  Int Variable added to), a generator cranked three times (Input on Release, Max Repeats, Exit Actions When
  Repeats Finish) and a drawbridge (Animation Action with an Animator Trigger). Hearts at the lava, each shown
  by its own Condition Watcher. A big **progress board** at the back of the scene, like a ball park's: one
  Condition Watcher per lamp (fifteen stations set a "done" Variable), each waiting for its station to be
  solved, and a last one (all of them, And) that raises a trophy.
- **Demo**: the two Actions that had no station now have one, at the end of the Actions row: **Component**
  (turns a Collider off: the box stays, you walk through it) and **Wait** (a pause, a move that takes time,
  then - once it's over - a change of material).
- **Demo 2D**: a new scene in the Demo sample for 2D games - a side-view corridor with a Rigidbody2D player
  (`PlayerMovement2D`: A / D, Space, Shift). Five stations: **Rigidbody 2D** (Gravity Scale, Body Type, Mass,
  Entering Objects with Trigger For: Each Object) and a **Transform** lift moved by pressing E, all using
  Collider Event 2D.
- **Showcase**: a fourth row, **Invoke Events** (stations 18 to 23): a method with no parameter (Particle System
  Play / Stop), a string (a text board), a float (a light's intensity, two events), an Object (an Audio Source
  playing a different clip per event), a bool (a rope and a Rigidbody's Is Kinematic, two calls in one Action)
  and four calls in one Action (a light, a disco ball, music and confetti). The progress board has a fourth row.
- **Showcase**: a new station, **Feedback** (6, last of level 1): what tells the player an object can be
  used - a "Press E" prompt (GameObject Action), a Hint Material outline, a glow (Component Action on a
  Light) - and what answers the press: a sound, sparks (Instantiate Prefab of a self-destroying particle
  prefab, **Showcase Sparks**) and a lamp turning green. The other stations are renumbered, and the progress
  board is wider to fit a sixth lamp on level 1.
- **Showcase**: the Drawbridge and Switch no longer have an unexplained block (the zone and the board say what to do).
- **Showcase**: every station that plays a sound now lists Audio in its concepts and steps.
- **Showcase**: a second board next to each station's, with a few short steps to build it yourself in the
  Inspector; the first board lists the concepts the station uses, Trigger Zone included.
- **Showcase**: the Locked Door is now first, across the whole station: press E and a second Collider Event
  (Label Locked, Not on the key Variable) plays an error sound; the key is found at the next station,
  numbered 6b (the door is 6a).

### Changed

- **Showcase**: its text is now TextMesh Pro (hidden behind objects in front of it, shrunk to fit its board
  instead of running past it - needs the TMP Essential Resources, which Unity offers to import), and every
  station's board is an instance of one **Showcase Sign** prefab. The repeated pieces are prefabs too:
  station floor (with its light), door, gate frame, lamp, level sign.
- **Showcase lighting**: the scene is dark, with no directional light - each station has its own light, and the
  example lamps are much brighter (Switch, Lever, Sequence, Generator). The ground and floors are matte, the
  ground's grid glows a little so it shows between the stations, and the zones you step in stop below eye
  level (1.5 m) so you can see their top.
- **Showcase**: the Chest opens toward you (its hinge is at the back); the Sequence turns a platform instead
  of lifting it; three coins instead of five; a more fitting sound for the sliding door.
- **Showcase layout**: the stations are grouped in three rows by level (the basics, Conditions and
  Variables, combinations) and renumbered in that order, closer together, each on its own floor with a low
  curb (open at the front left, next to the boards). The valve has a pointer and a single mark (a full bar lined up twice per turn, but opened the gate
  only once). The floating crates also turn on the way up, so they tumble when they fall.
- **Demo sample sounds**: every Showcase station now has its own sound (doors, lever, key, bell, coins,
  crank, engine, drawbridge, a fanfare at the end...), from Kenney's CC0 packs. The Demo scene's Audio
  station plays the new Chime.

### Fixed

- A Collider Event / Collider Event 2D could miss something that entered fast: Unity reports the enter a
  moment before the colliders overlap, and the "it has already left" safety net (added in 0.17) dropped the
  object right away, so it never triggered (seen with Trigger For: Each Object - re-entering a zone with a
  fall or a jump did nothing). An object now has half a second to be seen inside before that check applies.

### Removed

- The Pixabay notification sound, whose license doesn't allow redistributing it as a file.

## [0.18.0]

### Added

- **While Holding** (Hint Material, shown when Hold Time is above 0): a material put on the hint's target
  instead of the Hint Material while the Conditions are met and the Hold Time is running, so the player can
  see they have to keep holding. Taken off when the Actions run; the Hint Material comes back if the
  Conditions stop being met first. The Showcase lever turns green while E is held.

### Fixed

- **Hint Effect**'s Outline no longer splits open at the hard edges of a mesh (a cylinder's rims, a cube's
  corners): put on by a Hint Material or a Material Action, every vertex at the same place is now pushed out
  in the same direction. New **Smooth Outline Corners** option on the shader, on by default. Needs a Mesh
  Renderer with a readable mesh (Read/Write) - a warning says so otherwise.
- **Looking At** now sees an object as soon as any part of it is on screen (the box around its Renderers),
  not only its pivot: a statue whose feet were below the bottom of the screen counted as unseen while you
  were looking at its head. Its obstacle check also ignores triggers - an invisible zone no longer hides
  what's behind it.

## [0.17.0]

### Added

- **Showcase** scene in the Demo sample: twelve stations, each a small game situation built without code
  (sliding door, lever with Hint Effect, key and locked door, a statue that moves while you don't look,
  bell, password typed in an Input Field, lava with respawn, a timed sequence, crates handled one by one,
  a chest with two Collider Events, a switch). Each station's board says what to do and what it uses.

### Fixed

- A **Collider Event** (3D or 2D) now notices that an object has left when Unity sends no exit event because
  its collider was turned off, moved and turned back on - a CharacterController teleported out of the zone
  by a Transform Action, for example. The zone used to stay occupied: Exit Actions never ran, and Repeat kept
  going after the object was gone.

## [0.16.2]

### Fixed

- **Transform** Action: two Transform Actions moving the same object at once could leave its Rigidbody (or
  Rigidbody 2D) kinematic for good - the second one remembered the state the first had set and put that back
  at the end. Its CharacterController could also be turned back on while the other was still moving it. The
  original state is now shared and only put back once the last of them is done.
- **Transform** Action: disabling or destroying the Collider Event's GameObject during an animation now puts
  the target's physics back, instead of leaving it kinematic.

### Added

- Play Mode tests (`Tests/Runtime`): zones, Condition Watcher, Hold Time, Exit Actions, Transform Action
  physics handling and missing targets, Component and GameObject Toggle, text comparison. See **Tests** in
  the README to run them.

### Removed

- `KNOWN_ISSUES.md`: its only entry (the CharacterController case above) is fixed.

## [0.16.1]

### Fixed

- **Transform** Action: a Target destroyed during play no longer makes the Action move its own GameObject
  instead - it now does nothing. Leaving Target empty still means "this GameObject", as its tooltip says, so
  it no longer shows a "Target is empty" warning.
- **Transform** Action: a Target destroyed while it's being animated stops the animation quietly instead of
  throwing a MissingReferenceException.
- **Transform** Action: Additive with Reference Transform and no Value Reference no longer doubles the
  position, rotation and scale - nothing moves, as intended.

## [0.16.0]

### Added

- **Component** Action: enables, disables or toggles one component (a Light, a Collider, a Renderer, one of
  your scripts...) without touching the rest of its GameObject. The component is picked from a list of the
  Target's components that can be turned on and off.
- **GameObject** Action: new **Toggle** operation (enabled if it was disabled, and the other way around).

## [0.15.0]

### Added

- **Variable Condition** on a String Variable: **Ignore Case** and **Ignore Outer Spaces** options, for
  checking text the player typed (both off by default, so existing comparisons don't change).

## [0.14.0]

### Added

- **Hint Effect** shader (Demo sample): **Show Behind Objects** (on by default) draws the parts of the object
  hidden behind something else as diagonal stripes - **Hatch Color**, **Hatch Spacing**, **Hatch
  Thickness** - with the Outline showing through, like a character seen through a wall.

### Fixed

- **Hint Effect** shader: the Outline no longer breaks up along the base of an object resting on the ground.
  New **Contact Tolerance** (0.1 m by default): how far the object can sink into what it touches before that
  part counts as hidden.

## [0.13.0]

### Added

- Configuration warnings on every Condition and Action that can be set up wrong: an empty Target / Object /
  Variable / Prefab / Action Reference, a Distance that can never be true (Less Than 0), Relative To left
  empty on Rotation, nothing to do on Animation, Transform, Rigidbody 2D or Invoke Events, no material on
  Material (Apply/Add), no Audio Source for Audio. Shown under the element's fields, and as a warning icon
  in its header (message on hover) while it's folded.
- With Debug > Log on Everything, a Condition that isn't met also gives its warning in the Console, e.g.
  `Distance: no (Other is empty)`.

## [0.12.1]

### Changed

- A Collider Event or Condition Watcher saved with the old **Debug Logging** ticked now comes back with
  **Log** set to **Everything** (the default) instead of Fired And Exited; unticked still gives Off.
  `DebugLogLevel`'s stored values change for this (Off = 0, Everything = 1, Fired And Exited = 2): a Log
  already set with 0.12.0 to Fired And Exited reads back as Everything and the reverse, so set it again
  if needed.

## [0.12.0]

### Added

- **Debug** foldout on Collider Event, Collider Event 2D and Condition Watcher, grouping the zone's
  **Gizmo Color** (formerly Debug Color) and the new **Log** setting.
- **Log** levels: Off, Fired And Exited (what Debug Logging did) and **Everything**, which also logs objects
  entering, leaving or being ignored by the tag filter, the Conditions switching between met and not met
  (with each Condition's own result, so you can see which one is holding things up) and each repeat. Only
  changes are logged, never every frame. Everything is the default for new Collider Events and Condition
  Watchers, and for the Trigger Zone 3D / 2D prefabs.

### Changed

- `debugLogging` (bool) is replaced by `debugLog` (`DebugLogLevel`). Existing scenes and prefabs keep their
  setting (on becomes Fired And Exited); `debugLogging` still works from scripts but is marked obsolete.

## [0.11.0]

### Added

- Several **Collider Events** (and **Condition Watchers**) can now sit on the same GameObject: they share
  the zone, each with its own Conditions, Actions and settings - e.g. music as soon as you walk in, and a
  door that only opens if you hold E. See "Several Collider Events on one object" in the README.
- **Label** on Collider Event, Collider Event 2D and Condition Watcher: an optional name to tell them
  apart, also shown in the debug log ("Room / Door (Whenever) fired.").
- **Remove Unused Conditions And Actions** in the component's menu, to clear hidden Conditions/Actions no
  list uses any more.

### Fixed

- Removing a Collider Event or Condition Watcher now removes its hidden Conditions and Actions too,
  instead of leaving them on the GameObject.
- **Copy Component** then **Paste Component As New** gives the copy its own Conditions and Actions,
  instead of two components editing the same ones.

## [0.10.0]

### Added

- **Target Mode** on the **Distance** Condition: **Entering Objects** measures the distance from whatever
  entered the zone (with Trigger For: Each Object, from each object in turn) instead of from a Transform
  you assign - e.g. a room-sized zone whose Condition is "the object that walked in is within 2 m of the
  lever". Offered only on Collider Events; existing Distance Conditions keep Specific Object and work as
  before.

### Changed

- The README's Quick Start now uses **Input** (press **E**) as its first Condition, instead of Distance -
  a zone already covers "close enough" on its own. The Conditions section explains when Distance is still
  the right tool.

### Fixed

- The transparent materials (Trigger Zone, Demo Hint, Demo Transparent, Demo Interact) no longer keep a
  shadow-casting pass, matching what URP's Lit sets up for a transparent surface.

## [0.9.1]

### Changed

- The Trigger Zone material and every Demo sample material now use URP's own **Lit** shader instead of
  custom Shader Graphs, which did nothing Lit doesn't (a colour, a texture with tiling, Smoothness,
  Metallic, transparency). Colours, textures, tiling and transparency are unchanged; the materials keep
  their GUIDs, so scenes and prefabs still point at them. The **Demo Lit**, **Demo Transparent** and
  **Trigger Zone** Shader Graphs are removed - **Whenever/Hint Effect** is now the only shader the
  package ships.

## [0.9.0]

### Added

- **Add** mode on the **Material** Action, and **Add On Top** on the **Hint Material**: put a material on
  top of the Renderer's own materials instead of replacing them. Meant for outline materials (a highlight
  that keeps the object's look), and works with any outline shader. **Restore Original** and the end of a
  Hint Material both take it off again. Existing Actions and Hint Materials are unchanged.
- Demo sample: a **Whenever/Hint Effect** shader (URP) and its **Demo Hint Effect** material, made for
  Add On Top - **Fill** (a colour over the object, up to solid), **Rim Glow**, **Outline** (around the
  silhouette only) and **Pulse**, each one optional. Also a rock model to try it on (Poly Haven, CC0).
- Demo sample: the **Demo Lit** shader now exposes Smoothness and Metallic, and each material can switch
  to transparent (Surface Options) - its colour's alpha is the opacity. **Demo Interact** uses it.

### Changed

- **URP only.** The Built-in Render Pipeline target is removed from the Trigger Zone and Demo Shader
  Graphs; Whenever is made for URP (Built-in RP and HDRP aren't supported). The C# components themselves
  don't depend on any render pipeline.

### Fixed

- Applying a material right after adding one (or the reverse) on the same Renderer no longer mixes the
  two: both are built from the Renderer's original materials.

## [0.8.0]

### Added

- **Trigger For** on `Collider Event` and `Collider Event 2D`, with two choices:
  - **Zone** (the default, and exactly how it worked before): the zone as a whole runs once, however many
    objects are inside.
  - **Each Object**: every object that enters gets its own run - its own Hold Time, its own repeats and
    its own exit. A lava zone hurts each object on its own rhythm, objects entering in the same frame are
    all handled, and Actions set to **Entering Objects** act on each one in turn. Leaving only ends that
    object's run (with Execute Exit Actions, the Exit Actions run for it alone); a run already started
    still finishes. An object destroyed or deactivated while inside ends its own run.
- In **Each Object** mode **Set Inactive**, **Destroy** and **Destroy Parent** are not offered (they would
  remove the whole zone after the first object).

### Notes

- Conditions are checked separately for each object, so a custom Condition that uses the object (one that
  overrides `RequiresCollisionObjectData`) sees the right one. Hint Material applies per object too.
- Actions are shared by all the objects. A **Transform** set to animate, and an **Animation** Action playing
  a clip, each hold a single running animation, so with several objects at once the newest run replaces
  the one before it (use instant changes, or Zone mode, for those). **Audio** plays one AudioSource, which
  the objects share.

## [0.7.1]

### Fixed

- A `Collider Event` / `Collider Event 2D` with several objects inside only followed the last one to enter.
  When that object left, the whole zone stopped - a lava zone with Repeat stopped hurting everyone else,
  and Execute Exit Actions ran while others were still inside - and objects entering in the same frame as
  another were forgotten. The zone now tracks **every** object inside and stays occupied until the
  **last** one has left. The object handed to Entering Objects Actions is the most recent one still inside
  (and the last one to leave, for Exit Actions).
- An object destroyed or deactivated while inside a zone (Unity sends no exit event for that) is now
  dropped from it. If it was the last one, the zone empties as if it had left, instead of still firing
  for something that is gone.
- With a single object, nothing changes.

## [0.7.0]

### Added

- **Not** on every Condition: a checkbox in the Condition's header (visible even when it is collapsed)
  that flips its result - true becomes false and false becomes true - before it is combined with the
  others by And/Or. Lets any Condition express "the opposite of" without needing an inverse of its own
  (e.g. "the player does NOT have the key"). Off by default, so existing Conditions are unchanged.
- **Repeat**, to keep re-running the Actions at regular intervals while a zone stays occupied (e.g. lava
  that hurts every second you stand in it). A new **Repeat** option under After Trigger (offered with Do
  Nothing and Execute Exit Actions), with an **Interval** and a **Max Repeats** limit (0 = unlimited). Each
  repeat re-runs the whole Action list, Waits included, and re-checks the Conditions first - if they're
  false when a repeat is due, it runs as soon as they're true again. Hold Time only applies to the first
  run. It stops when the object leaves the zone, or is destroyed or deactivated while inside (with Execute
  Exit Actions, the Exit Actions then run once). On a Condition Watcher it repeats while the Conditions stay
  true. Works on `Collider Event`, `Collider Event 2D` and `Condition Watcher`.
- **Exit Actions When Repeats Finish**: with After Trigger set to Execute Exit Actions and a Max Repeats
  above 0, runs the Exit Actions as soon as the last repeat has finished (after its Actions are done),
  instead of waiting for the object to leave. The cycle then ends as if it had left, so the Exit Actions
  don't run a second time on leaving; a Condition Watcher waits for its Conditions to go false before it
  can start a new series. Off by default.

- **`Wait` Action**, to run Actions one after another instead of all at once. Everything above a Wait runs
  first, the list then pauses, and everything below it runs once the wait is over. Two modes: **Seconds**
  (a fixed time) or **Until Previous Actions Finish** (the longest-running Action above it). It also works
  in the Exit Actions list. A list without a Wait behaves exactly as before.

### Changed

- Leaving a zone (or, on a Condition Watcher, the Conditions going false) while the Action list is still
  running - which can now last longer than a frame, because of Wait - lets the sequence run to the end,
  except with **After Trigger > Execute Exit Actions**, where it cuts the sequence short and runs the Exit
  Actions straight away.

### Fixed

- A Collider Event / Condition Watcher disabled while its Actions were still running (for example by one of
  those Actions) could stay stuck and never fire again; it now recovers when re-enabled.

## [0.6.0]

### Added

- **2D support.** `Collider Event 2D` (**Add Component > Whenever > Collider Event 2D**) is the 2D
  counterpart of `Collider Event`: add it alongside any `Collider2D` set to "Is Trigger". It shares
  everything else with the 3D version (Conditions, Actions, Hold Time, After Trigger, Hint Material, Tags
  filter, Debug Color gizmo - drawn as a flat shape, or an outline for a Polygon Collider 2D). It uses the
  same Inspector as `Collider Event`.
- `Rigidbody 2D` Action: the 2D counterpart of `Rigidbody`. Changes a `Rigidbody2D`'s Body Type, Mass,
  Linear Damping, Angular Damping and/or Gravity Scale - each with its own on/off toggle, so only the
  ones you check are touched.
- `Transform Action`'s "Cancel Physics While Moving" now also covers a `Rigidbody2D` (switched to
  Kinematic for the duration of the move, then restored), not just a 3D `Rigidbody`.
- `Looking At` stays 3D-only (it relies on the camera's facing and a 3D raycast); the README says so.
- `Trigger Zone 2D` starter prefab: a Box Collider 2D ("Is Trigger") with a Collider Event 2D attached.

### Changed

- The `Trigger Zone` starter prefab is now `Trigger Zone 3D`, to sit next to `Trigger Zone 2D`. Its GUID
  is unchanged, so existing references keep working.

## [0.5.0]

### Added

- `Third-Party Notices.txt`, listing the third-party components bundled in the optional Demo sample (the
  Inter font under the SIL Open Font License 1.1, and a Pixabay sound effect), as the Asset Store
  submission guidelines require.

### Changed

- **The package is now called Whenever** (previously "Collider Event System"), since it covers more than
  collisions - a Condition Watcher fires without any Collider. `ColliderEvent` and `ConditionWatcher`
  keep their names. This is a breaking rename for anyone upgrading from Collider Event System:
  - Package name is now `com.jfcartier.whenever`.
  - Namespace is now `JFCartier.Whenever` (and `.Editor`, `.Editor.Drawers`, `.Samples`), replacing
    `ColliderEventSystem`; assembly definitions are renamed to match (`JFCartier.Whenever`,
    `JFCartier.Whenever.Editor`). Their GUIDs are unchanged.
  - Menu paths moved from "Collider Event System/..." to "Whenever/..." (Add Component menu and
    **Assets > Create > Whenever > Variables**), and the Console log prefix is now "(Whenever)".
  - The two packages share GUIDs, so don't install both in the same project.
- Minimum Unity version lowered to **6000.0.66f2** (was 6000.4.10f1), so the package can be used on
  Unity 6.0 LTS onward. 6000.0.66f2 is the first 6000.0 build without a Unity security alert/warning.
- The starter prefab `Trigger Cube` is now `Trigger Zone`: it describes what the prefab is (a logic zone)
  rather than a shape, which the README now says is free to choose. Its GUID is unchanged.
- README: new "Using your own shape" section - a Collider Event can go on any shape with a Collider
  ("Is Trigger" ticked), and the Mesh Renderer can usually be removed since these zones are most often
  invisible logic areas.

### Removed

- The `Trigger Sphere` and `Trigger Capsule` starter prefabs - any other shape is a Collider plus
  Collider Event away (see "Using your own shape" in the README). `Trigger Sphere` is still used by the Demo
  sample, so it now lives in `Samples~/Demo/Prefabs` (GUID unchanged).
- The offline PDF documentation (`Documentation/`). It duplicated the README word for word and had fallen
  out of date; the README (Markdown, an accepted documentation format) is now the documentation.
- The standalone `LICENSE` file (MIT) and the `license` field in `package.json`. The Asset Store rejects
  packages that carry an independent license: everything distributed through it is covered by the Asset
  Store End User License Agreement.

### Fixed

- Compile error on Unity 6000.0 in the Editor assembly (`EntityId` doesn't exist in Unity 6000.0): the
  Condition/Action list's foldout state is now keyed by the Object itself instead, which compiles on every
  Unity 6 version without relying on a deprecated API.

## [0.4.7]

### Fixed

- `Transform Action` only suspended a `Rigidbody` while moving a target, not a `CharacterController` -
  a `CharacterController` left enabled can silently reject or immediately undo a direct position/rotation
  change, making the Action appear to do nothing on a target like a Third Person Controller's capsule.
  It's now disabled for the duration of the move (instant or animated) and re-enabled once it finishes,
  matching how a Rigidbody is already handled.

## [0.4.6]

### Fixed

- A Condition/Action's `HideInInspector` flag (which keeps it from also drawing as its own raw
  component block, since it's always shown inline in the Conditions/Actions list instead) could get
  silently dropped by certain Prefab operations, making it reappear as a duplicate "(Script)" block
  underneath the list. The flag is now reapplied automatically whenever the Inspector is opened, so
  the duplicate block can no longer stick around.

## [0.4.5]

### Added

- Offline PDF documentation (`Documentation/`), covering installation, every Condition and Action,
  Variables, and known gotchas - required for Asset Store submission.

### Changed

- Quick Start now leads with dragging one of the ready-made trigger prefabs into the scene instead of
  building a trigger from scratch; the manual setup (Collider + Is Trigger + Collider Event) is now the
  secondary path, for adding a trigger to an existing GameObject.

### Fixed

- `ColliderEvent`'s capsule gizmo mesh cache is now a per-instance field instead of a shared static one,
  so it no longer needs an explicit Play Mode reset. No behaviour change - purely satisfies static-analysis
  tooling (e.g. the Asset Store Validator) that flags any mutable static field regardless of scope.

## [0.4.4]

### Fixed

- Demo sample's `Material` trigger was set to `ExecuteExitActions` instead of `Destroy` like every other
  trigger in the scene, so entering its zone didn't make it disappear the way the others do. Now uses
  `Destroy`, for consistency across the Demo.

## [0.4.3]

### Fixed

- `Transform Action`'s Additive rotation could produce no visible motion at all when the configured delta
  was a multiple of 360 on one axis (e.g. a "spin 360" effect) - `Quaternion.Euler(0, 0, 360)` is the same
  orientation as no rotation at all, so Slerping straight to it (as 0.1.8's fix for Additive drift did)
  never moved. Additive now reconstructs the rotation from the raw delta at each frame's progress instead
  of Slerping toward a fixed endpoint, so a full turn (or several) animates as an actual visible spin.

## [0.4.2]

### Changed

- Demo sample updated to demonstrate Hint Material (new `Demo Hint` material, reusing the existing
  cross-pipeline "Demo Transparent" Shader Graph).

## [0.4.1]

### Changed

- Every Target Mode field (Transform, Material, GameObject, Rigidbody, Animation, Instantiate Prefab
  Actions, and Hint Material) now defaults to **Specific Object** instead of Entering Objects, for
  consistency across the package. Only affects newly added components - existing ones keep whatever
  they're already set to.

## [0.4.0]

### Changed

- **Hint Material moved from Condition to Collider Event / Condition Watcher.** It reflects the combined
  Condition list result (respecting each Condition's And/Or), not any single Condition's own value - with
  more than one Condition, a per-Condition Hint Material would have shown/hidden based on that Condition
  alone, out of step with when Actions actually run. Behaviour is otherwise identical: applied while the
  Conditions aren't all met, restored once they are or once the zone is left first.

## [0.3.0]

### Added

- Every Condition now has an optional **Hint Material**: applied to a target while the Condition is
  false, and automatically restored once it becomes true (or once the zone is left before it does) -
  useful as a hint that an interaction is available (e.g. an Input Condition highlighting the object you
  can press E on). Shares its apply/restore logic with Material Action's Restore Original mode, so the
  two never disagree about what the "original" material was if they touch the same Renderer.

## [0.2.0]

### Added

- `Material Action` has a new **Mode**: **Apply** (previous behaviour) or **Restore Original**. Apply now
  remembers the Renderer's materials the first time it runs; Restore Original puts them back without
  needing a second, hand-picked "original" material - useful for a temporary highlight while a zone's
  Conditions are still pending (e.g. Action = Apply a highlight material on enter, Exit Action = Restore
  Original), all on a Collider Event with no Conditions of its own so it fires immediately.

## [0.1.10]

### Fixed

- Trigger prefabs (`Prefabs/Trigger Cube`, `Trigger Sphere`, `Trigger Capsule`) referenced Unity's built-in
  default material (the Standard shader), which shows up pink on a URP project - now used a custom Shader
  Graph material (`Materials/Trigger Zone`, targeting both Universal and Built-In) instead, so enabling the
  Mesh Renderer for a visible zone works out of the box regardless of render pipeline.

## [0.1.9]

### Fixed

- Condition/Action list rows now have left padding so their content (foldout, fields) doesn't sit
  underneath the ReorderableList's drag handle.

## [0.1.8]

### Fixed

- `Transform Action`'s **Additive** rotation mode no longer accumulates via Euler angle arithmetic
  (`start + delta`, then writing back through `eulerAngles`). Since `eulerAngles` isn't a stable
  round-trip representation once more than one axis is involved, this could silently drift or even
  cancel out from one run to the next (e.g. alternating +10/-10 instead of accumulating). Now composes
  `Quaternion`s directly and animates with `Slerp` instead of a per-axis `Lerp` on Euler angles.

## [0.1.7]

### Fixed

- `ColliderEvent`: avoided two small GC allocations found by Project Auditor - the 3-argument
  `Mathf.Max` call in the Sphere gizmo path (which allocates a `float[]` via its `params` overload) and
  `new string[0]` for the default Required Tags value (now `Array.Empty<string>()`).

## [0.1.6]

### Fixed

- `ColliderEvent`'s cached capsule gizmo mesh is now explicitly cleared on every Play Mode entry
  (`[InitializeOnEnterPlayMode]`), so it can never carry a stale reference under Fast Enter Play Mode /
  disabled domain reload.

## [0.1.5]

### Added

- Demo's notification sound now also ships as a lossless `.wav`, alongside the original `.mp3` (same file
  name), per Asset Store guidelines against lossy-only audio.

## [0.1.4]

### Fixed

- Demo sample: a misconfigured Shader Graph material, a mislabeled scene object, and a non-functional
  prefab reference, all in the demo scene itself.

## [0.1.3]

### Changed

- Demo sample's on-screen label switched from TextMeshPro to the legacy UI Text, to avoid the one-time
  "Import TMP Essentials" prompt Unity shows the first time TextMeshPro is used in a project - no import
  step of any kind is needed to try the Demo now. Uses the same bundled Inter font (a plain .ttf, no
  TMP-specific font asset needed).

## [0.1.2]

### Fixed

- Demo sample's materials (Demo Dark, Demo Grid, Demo Condition Met, Demo Transparent) now use custom
  Shader Graphs targeting both URP and Built-In, instead of a URP-only shader - no more pink materials or
  running the Render Pipeline Converter on a Built-In project.
- Demo sample now bundles its own font (Inter, SIL Open Font License) instead of referencing the Editor's
  TMP Essentials font, which doesn't exist in a project that has never imported TextMeshPro before.

## [0.1.1]

### Fixed

- `LICENSE` and `CHANGELOG.md` were missing `.meta` files, so Unity ignored them (with a console warning)
  when the package was installed via git URL.

## [0.1.0]

### Added

- **Collider Event** - zone-based trigger built on any native Collider.
- **Condition Watcher** - always-on equivalent with no physical zone, for state-based waits (e.g. "player
  has 3 keys").
- **Conditions**: Looking At, Input, Variable, Distance, Rotation - foldable left-to-right with an And/Or
  operator per condition.
- **Actions**: Animation, Audio, Scene, GameObject, Material, Rigidbody, Transform, Variable, Invoke
  Events, Instantiate Prefab.
- **Variables**: Float/Int/Bool/String assets, optionally persisted to disk between play sessions.
- **Target Mode** (Entering Objects / Specific Object) on every Action that acts on a GameObject, with
  Entering Objects automatically unavailable on a Condition Watcher (no entering object to give it).
- Custom Inspector tooling throughout: grouped "Target"/"Effect" sections, conditional field visibility,
  a "+" button to create a Variable inline, and inline validation warnings for non-obvious silent failures.
- Starter prefabs (`Prefabs/`) for Cube, Sphere, and Capsule trigger zones.
- **Demo** sample scene demonstrating Conditions, Actions, and Variables together.
