![Whenever](https://raw.githubusercontent.com/jfcmontmorency/whenever/media/banner.webp)

# Whenever

Attach ordered **Conditions** and **Actions** to a GameObject to build zone triggers and always-on
condition watchers, without writing code.

Whenever is made for Unity 6 and the **Universal Render Pipeline (URP)**. Its materials (the Trigger Zone
prefabs' material, the Demo sample) use URP's Lit shader, and the Demo sample's Hint Effect shader is
URP-only; the Built-in Render Pipeline and HDRP aren't supported.

## Installation

1. Add the package from **Window > Package Manager** (for an Asset Store purchase, it is listed under **My Assets**).
2. The package brings the **Input System** and **Unity UI** (which includes TextMesh Pro) with it. If Unity asks to
   enable the new Input System, accept - the **Input** Condition reads it (**Project Settings > Player > Active Input
   Handling**: *Input System Package* or *Both*).
3. To try the examples, open the package's page in the Package Manager and import **Demo** (or **OSC**) from its
   **Samples** tab. Their signs use TextMesh Pro: if Unity offers to import the **TMP Essential Resources**, accept
   (or use **Window > TextMeshPro > Import TMP Essential Resources**).

## Components

- **Collider Event** - add alongside any native Collider (mark it "Is Trigger"). Waits for something to
  enter the zone, then checks the Conditions. Optionally restrict which Tags can trigger it - leave every
  box unchecked to let anything with a Collider trigger it. With several objects inside at once, the zone
  stays occupied until the **last** one has left (that's when Repeat stops and Exit Actions run), and the
  Actions set to **Entering Objects** act on the most recent one still inside. To treat every object
  separately instead, set **Trigger For** to **Each Object** - see "Several objects in the zone" below.
- **Collider Event 2D** - the same thing for 2D games: add alongside any Collider2D (mark it "Is Trigger").
  See "2D games" below.
- **Condition Watcher** - no Collider needed. Checks the Conditions continuously from the moment the
  scene starts, for things that don't happen at a place (e.g. "wait until the player has 3 keys").

In the Hierarchy, a GameObject with a Collider Event shows a green zone icon at the right of its row, and
one with a Condition Watcher an amber eye - with a count when it has several, faded when they're all turned
off, and their Labels when you hover it. Turn them off in **Preferences > Whenever**.

## Quick start

1. Drag a ready-made prefab (in this package's `Prefabs` folder) into your scene: `Trigger Zone 3D` for a
   3D project, `Trigger Zone 2D` for a 2D one.
2. Under Conditions, click "Add Condition" and pick **Input** - it waits for the **E** key by default.
3. Under Actions, click "Add Action" and pick one (e.g. Invoke Events).
4. Enter Play Mode, walk into the zone and press **E**.

### Using your own shape

A **Collider Event** can go on any GameObject that has a Collider - a cube, sphere, capsule, a Mesh
Collider, anything. The shape is yours to choose:

1. Add a Collider to the GameObject (or use one it already has).
2. Tick **Is Trigger** on that Collider, so things pass through it instead of bumping into it.
3. Add **Collider Event** to the same GameObject.

You will usually also want to **remove the Mesh Renderer** (and its Mesh Filter). A Collider Event is most
often a logic zone - "the player reached this spot" - that isn't meant to be seen in the game, only to
detect something. Without a Mesh Renderer the zone is invisible at runtime but still works exactly the
same, and the zone gizmo (Debug > Gizmo Color) can still show its outline in the Scene view. (`Trigger Zone 3D` already
ships with its Mesh Renderer disabled.) Keep the Mesh Renderer only if the zone is also meant to be a
visible object, or if you point a Hint Material or Material Action at the zone's own Renderer.

### 2D games

For a 2D project, use **Collider Event 2D** instead of Collider Event - or just drag in the ready-made
`Trigger Zone 2D` prefab. To build one yourself, the steps are the same as above, with a 2D Collider:

1. Add a Collider2D to the GameObject (Box, Circle, Polygon, Capsule... any of them).
2. Tick **Is Trigger** on it.
3. Add **Collider Event 2D** (**Add Component > Whenever > Collider Event 2D**).

Everything else - Conditions, Actions, Hold Time, After Trigger, Hint Material, the Tags filter - works
exactly like the 3D version, and so does the advice about removing the renderer (a zone is usually an
invisible logic area, so remove its Sprite Renderer if it has one). The zone gizmo (Debug > Gizmo Color) draws the zone's
outline in the Scene view.

Two things to know:

- As with 3D triggers, Unity only reports a 2D trigger overlap when at least one of the two objects has a
  **Rigidbody2D** (usually the player or whatever is moving).
- Use the **Rigidbody 2D** Action (not Rigidbody) to change a Rigidbody2D, and note that **Looking At** is
  designed for 3D - it measures where the camera faces and uses a 3D raycast to check for obstructions,
  so it doesn't suit 2D scenes. Every other Condition and Action works in 2D.

## Conditions

Looking At, Input, Variable, Distance, Rotation.

**Distance** compares the distance between two points with a value. A zone already tells you that
something is *inside* it, so Distance is for what a zone can't say on its own: two objects that both move
(an enemy and the player), a check with no zone at all (on a Condition Watcher: "the companion is more
than 20 m from the player"), or one precise spot inside a bigger zone. For that last one, set its **Target
Mode** to **Entering Objects**: the distance is then measured from whatever entered the zone - with
**Trigger For: Each Object**, from each object in turn - e.g. a room-sized zone where the Condition is
"the object that walked in is within 2 m of the lever".

Each condition after the first has an **And/Or** selector relating it to the one above it, read strictly
top to bottom (e.g. "A Or B And C" reads as "(A Or B) And C").

Every condition also has a **Not** checkbox in its header, next to the remove button. It flips that
condition's own result - true becomes false and false becomes true - before it is combined with the others
by And/Or. Use it for "the opposite of": *Variable "Has Key" is true* with **Not** ticked means "the player
does **not** have the key"; *Distance less than 5* with **Not** ticked means "farther than 5".

Not applies to the single condition it's on, not to the ones around it: with **A**, then **Or Not B**, then
**And C**, the result reads strictly top to bottom as "(A Or (Not B)) And C".

## Actions

Animation, Audio, Scene, GameObject, Component, Material, Rigidbody, Rigidbody 2D, Transform, Variable,
Invoke Events, Instantiate Prefab, Set Text, Wait.

**Rigidbody** and **Rigidbody 2D** can also give a body a **Velocity**: set it (the body moves at that speed from now
on, whatever it did before) or add to it (a push), in the world's directions or the body's own (Self, so
`(0, 0, 5)` is five metres per second forward). Set it to zero to stop it. **Instantiate Prefab** can start the new
object with an **Initial Velocity** (World, or Self: relative to the spawn point's rotation) and a **Lifetime**,
after which it removes itself - enough for a bullet, a ball or a pipe, with no script. The prefab needs a Rigidbody
or Rigidbody 2D on its root.

**GameObject** enables, disables, toggles or destroys a whole object. **Component** enables, disables or
toggles just one of its components - a Light, a Collider, a Renderer, an Audio Source, one of your own
scripts: pick the Target, then the component from the list of those that can be turned on and off.

**Set Text** writes a text on a TextMesh Pro text (UI or 3D), a UI Text or a TextMesh: drag the object that has it into
Target. Put **{0}**, **{1}**... in the text where the value of a Variable goes, and list the Variables in that order -
`Coins: {0}/{1}` with a Coins and a Goal Variable. With **Keep Updated** on (the default), the text then follows the
Variables after the Action has run once, each time one of them changes - a score, a number of coins, an ammo count,
with no script - until the object that has the Action is switched off. Turn it off for a message that is written once.
A floating-point value shows with at most two decimals. A `{number}` with no Variable behind it stays as it is, and the
Action warns about it. Because the package uses TextMesh Pro and the UI, it depends on Unity's `com.unity.ugui`
package, which comes with Unity 6.

A Condition or Action missing something it needs - an empty Target, a Transform Action with nothing ticked,
a Distance that can never be true - shows a yellow warning under its fields, or a warning icon in its
header while it's folded (hover it for the message). With **Debug > Log** on **Everything**, a Condition
that isn't met also gives that reason in the Console, e.g. `Distance: no (Other is empty)`.

### Running Actions one after another

By default, every Action in the list starts at the same moment, top to bottom. To space them out in time,
put a **Wait** Action between them: everything above it runs first, the list then pauses, and everything
below it runs once the wait is over.

Wait has two modes:

- **Seconds** - waits a fixed time.
- **Until Previous Actions Finish** - waits for the longest-running Action above it (e.g. a Transform
  animated over 2 seconds), however long that turns out to be.

For example: *Transform* (move the door, animated over 2 s) -> *Wait: Until Previous Actions Finish* ->
*Audio* (play a "done" sound) opens the door, then plays the sound once it has finished opening. A list
with no Wait behaves exactly as before.

A few details:

- Wait also works in the Exit Actions list.
- Once a sequence has started, it runs to the end even if the object leaves the zone (a door that is
  opening doesn't stop because you stepped away). The exception is **After Trigger > Execute Exit
  Actions**: there, leaving the zone cuts the sequence short and runs the Exit Actions straight away. On a
  Condition Watcher in that mode, the Conditions going false does the same - so they need to stay true
  for the whole sequence.
- **Set Inactive**, **Destroy** and **Destroy Parent** wait for the whole sequence to finish first.

## Writing your own Actions and Conditions

Whenever is open: you can add an Action or a Condition without touching the package. Write a class that derives
from `ActionBase` or `ConditionBase`, in your own scripts (or in your own assembly definition, which then needs a
reference to `TIM.Whenever`). It shows up by itself in the **Add Action** / **Add Condition** lists, named
after the class without its `Action` / `Condition` ending, and it works everywhere the built-in ones do: in a
Collider Event, a Condition Watcher, Exit Actions, Wait, Repeat, Hold Time, Not, And / Or.

An Action only has to say what it does:

```csharp
using TIM.Whenever;
using UnityEngine;

public class ShakeCameraAction : ActionBase
{
    [Tooltip("How strong the shake is.")]
    public float strength = 0.3f;

    public override void Execute()
    {
        // your code
    }
}
```

Its public fields are drawn in the Inspector as they are, with their `[Tooltip]`s. A Condition is the same, with
`Evaluate()` returning true when it is met:

```csharp
public class HealthLowCondition : ConditionBase
{
    public float below = 20f;

    public override bool Evaluate() => PlayerHealth.Current < below;
}
```

Everything else is optional, to override only when you need it:

| Override | What it is for |
| --- | --- |
| `RequiresCollisionObjectData`, `Execute(GameObject)` / `Evaluate(GameObject)` | Get the object that entered the zone (like **Entering Objects** on the built-in Actions). Only for a Collider Event. |
| `Duration` | How long the Action takes. After Trigger (Set Inactive, Destroy...) waits for it to finish. |
| `CancelExecution()` | The Exit Actions came while the Action was still running: stop your coroutine or tween. |
| `OnAwake()`, `ResetState()` | One-time setup, and cleaning up when the zone starts over. |
| `TryGetValidationWarning(out message)` | The yellow warning in the Inspector when something required is empty. |
| `PausesSequence`, `GetPauseSeconds(...)` | An Action that holds back the ones below it, like **Wait**. |

The Action is a component on the same GameObject as its Collider Event; Whenever adds and hides it for you.
`Tests/Runtime/CustomElements.cs` has three small ones written the same way, and `CustomElementTests` shows them
running. The **Demo** sample has two more, in `Scripts/Custom`, that you can drop on a station: **Demo Custom Shake** (an Action that
shakes a Transform for a while and puts it back, with a Duration and a `CancelExecution`) and **Demo Custom Speed** (a Condition met when
the object that entered the zone goes faster than a speed, which reads the entering object). For one that talks to the
outside world, import the **OSC** sample (see "Sample" below).

## Variables

Instead of typing a string key, create a Variable asset (**Assets > Create > Whenever >
Variables**) and drag it into a Variable Condition or Variable Action - or click the "+" next to the
field to create one on the spot. Toggle **Persistent** on a Variable to have it saved to disk and
reloaded automatically between play sessions.

A Variable Condition on a **String Variable** compares text with **Equals**, **Not Equals**, **Starts With**
or **Ends With**. Tick **Ignore Case** ("Sesame" = "sesame") and **Ignore Outer Spaces** ("sesame " =
"sesame") when the text comes from the player - for example a word typed in an Input Field: in the
field's **On End Edit** event, pick the String Variable and its **RuntimeValue** (Dynamic string), then
check it with a Condition Watcher.

A Variable raises a **Changed** event (in code: `variable.Changed += ...`) when its Runtime Value is set to a
different value or reset. Nothing polls it: **Set Text** uses it to refresh a text only when there is something new.

Note: a Variable asset is shared - every GameObject that references the same one reads/writes the same
value. There's currently no built-in way to give each instance of a prefab (e.g. each enemy) its own
independent value like HP without writing a script for it.

## Base options

- **Label** - optional name, to tell several Collider Events (or Condition Watchers) on the same GameObject
  apart - e.g. "Music" and "Door". Also shown in the debug log. See "Several Collider Events on one
  object" below.
- **Hold Time** - how many seconds the Conditions must stay true, without interruption, before Actions run.
- **After Trigger** - what happens once Actions have run (deactivate, destroy, do nothing and reset, or
  wait and run Exit Actions once the Conditions/zone go inactive again).
- **Repeat** - run the Actions again at regular intervals for as long as the zone stays occupied. See
  "Repeating while inside" below.
- **Hint Material** - optional. A material applied to a target while the Conditions above aren't all met
  yet, and automatically restored once they are (or once the zone is left before they are) - useful as a
  hint that an interaction is available, e.g. highlighting the object you can press E on until you
  actually press it. Reflects the combined Condition list result (respecting And/Or), not any single
  Condition on its own.
  With **Add On Top** ticked, the Hint Material is put on top of the target's own materials instead of
  replacing them - see "Highlighting with an outline" below.
  With a **Hold Time** above 0, **While Holding** appears: a second material shown on the same target, in
  place of the Hint Material, while the Conditions are met and the Hold Time is running - a sign to keep
  holding (the Showcase lever turns green). It comes off when the Actions run; let go before the end and
  the Hint Material comes back. Either one can be left empty.
- **Debug** (folded) - **Gizmo Color**, the colour of the zone in the Scene view (Collider Events), and
  **Log**, what to write to the Console:
  - **Off** - nothing.
  - **Fired And Exited** - when the Actions run and when the Exit Actions run.
  - **Everything** (default) - also objects entering, leaving or being ignored (tag not allowed), the Conditions
    switching between met and not met - with each Condition's own result, e.g.
    `Trigger Zone / Door (Whenever) conditions not met - Distance: no, Input: yes.` - and each repeat.
  Only changes are logged, never every frame. Clicking a message selects the GameObject.

### Highlighting with an outline

The **Material** Action (Mode **Add**) and the Hint Material (**Add On Top**) add a material **on top of**
the object's own ones, instead of replacing them like Apply does, so the object keeps its look and gains
whatever your material draws over and around it. **Restore Original** (or the Hint Material ending) takes
it off again.

1. Get a highlight material. The Demo sample comes with one ready to use: **Demo Hint Effect**, made with
   the sample's **Whenever/Hint Effect** shader, which mixes effects you can each turn off - **Fill**
   (the object covered with a colour, up to solid), **Rim Glow** (a glow on its edges), **Outline** (a line
   around its silhouette), **Show Behind Objects** (the parts hidden behind something drawn as stripes, with
   the Outline showing through - like a character seen through a wall) and **Pulse** (all of them breathing
   over time). Any other shader that draws as
   an extra material works too - one you wrote, one from Shader Graph, or an outline asset.
2. Either use it as a **Hint Material** (Add On Top ticked) - e.g. highlight the lever you can press E on
   until you press it - or add a **Material** Action in mode **Add** (and a **Restore Original** one in the
   Exit Actions, with Execute Exit Actions).

Things to know: the Renderer's extra material slot is drawn over its last sub-mesh, so an object made of
several sub-meshes may only be highlighted in part. Hint Effect's outline follows the mesh, so it picks up
the shape of a detailed mesh. On a hard-edged one (a cube, a cylinder) it would split open at the edges:
with **Smooth Outline Corners** on (the default), Whenever closes those gaps when it puts the material on.
That needs a Mesh Renderer whose mesh is readable (**Read/Write** in the model's import settings - Unity's
built-in Cube, Cylinder and so on already are); otherwise, on a Skinned Mesh Renderer, or with the material
put on by hand, the gaps can show. On a
bumpy mesh the Rim Glow shows every bump - set its alpha to 0 for a perfectly flat Fill. **Contact
Tolerance** is how far the object can sink into what it rests on (the ground) before that part counts as
hidden: raise it if stripes or a broken outline show along the base of an object half-buried in the ground.

### Repeating while inside

Normally, once the Actions have run, a Collider Event doesn't fire again until the object leaves the zone
and comes back in. Turn on **Repeat** to have it keep going instead - the typical case is lava: the zone
hurts you the moment you step in, then again every second for as long as you stay.

Under **After Trigger** (set to **Do Nothing** or **Execute Exit Actions**), tick **Repeat** and set:

- **Interval** - seconds between the end of one run of the Actions and the start of the next.
- **Max Repeats** - how many extra times to run them after the first. **0** repeats for as long as the
  zone stays occupied.

How it behaves:

- Each repeat runs the **whole Action list again**, Waits included.
- The **Conditions are re-checked** at each repeat. If they're false when a repeat is due, it waits and
  runs as soon as they're true again - so lava can stop burning while a "fire resistant" Variable is true,
  and resume when it isn't.
- **Hold Time** only applies to the first run; repeats start right on their interval.
- It stops when the object leaves the zone, or if it's destroyed or deactivated while inside. With
  **Execute Exit Actions**, the Exit Actions run once at that point - e.g. to remove a "burning" effect.
- Once **Max Repeats** is reached, it behaves like a normal Collider Event: the object has to leave and
  re-enter before it fires again.
- With **Execute Exit Actions** and a **Max Repeats** above 0, an extra option appears: **Exit Actions When
  Repeats Finish**. Tick it to run the Exit Actions as soon as the last repeat is done (once its Actions
  have finished), instead of waiting for the object to leave - e.g. the lava burns 5 times, then a "burning
  ends" effect plays. The cycle then ends as if the object had left, so the Exit Actions don't run a second
  time when it does. On a Condition Watcher, it then waits for the Conditions to go false before it can
  start a new series.
- On a **Condition Watcher** there is no zone, so it repeats for as long as the Conditions stay true. When
  they go false the cycle ends, and when they're true again it starts over from a first run.
- Repeat isn't offered with **Set Inactive**, **Destroy** or **Destroy Parent**, since those remove or
  deactivate the GameObject after the first run.

### Several objects in the zone

A Collider Event has a **Trigger For** setting:

- **Zone** (default) - the zone as a whole runs once, however many objects are inside. It stays occupied
  until the last one has left, and Entering Objects Actions act on the most recent one still inside. Right
  for "something is in the room": a light, a door, a music change.
- **Each Object** - every object that enters gets its **own run**. Right for lava, a healing field, a
  slowing mud patch: anything that should affect each object separately.

In **Each Object** mode:

- Each object has its own **Hold Time**, its own **Repeat** (own interval, own Max Repeats) and its own
  exit. Two objects entering in the same frame, or while another is still waiting out its Hold Time, are
  all handled; Actions set to **Entering Objects** act on each one.
- An object leaving only ends **its** run. With **Execute Exit Actions**, the Exit Actions run for that
  object alone (Entering Objects Exit Actions act on it); the others carry on. A run that has already
  started still finishes, as usual. An object destroyed or deactivated while inside ends its own run too.
- Each object has to leave and come back before it fires again (unless Repeat is on), exactly like a
  single object in Zone mode.
- **Set Inactive**, **Destroy** and **Destroy Parent** aren't offered: they would remove the whole zone
  after the first object.
- Conditions are checked separately for each object, so a **Distance** set to Entering Objects - or a
  Condition of your own that uses the object (`RequiresCollisionObjectData`) - sees the right one. Hint
  Material applies to each object too.

Two limits, both because Actions are shared by all the objects:

- A **Transform** set to animate, and an **Animation** Action playing a clip, each hold a single running
  animation: with several objects at once, the newest run replaces the one before it. For those, use
  instant changes, or keep Trigger For on Zone.
- **Audio** plays one AudioSource, so objects share it - they don't each get a sound of their own.

Material, Rigidbody, Variable, Invoke Events, Instantiate Prefab, GameObject and Component Actions have no
such limit.

### Several Collider Events on one object

A zone has a single Conditions list and a single Actions list. To make the same zone do two independent
things - play music as soon as you walk in, and open a door only if you hold E for 2 seconds - add a
second **Collider Event** to the same GameObject instead of copying the collider onto a child object. Both
share the zone (they see the same objects enter and leave), and each has its own Conditions, Actions,
Hold Time, After Trigger, Repeat, Trigger For and Hint Material. Give each one a **Label** to tell them
apart. A Condition Watcher can sit next to them too.

Things to know:

- **After Trigger** acts on the whole GameObject: **Set Inactive**, **Destroy** and **Destroy Parent**
  also stop the other Collider Events on it.
- Two Hint Materials on the same Renderer at the same time: the one applied last shows; the original
  materials still come back once neither needs them.
- Each Collider Event owns its Conditions and Actions. Removing one removes them too, and **Copy
  Component** then **Paste Component As New** gives the copy its own Conditions and Actions. If an older
  version left unused ones behind, choose **Remove Unused Conditions And Actions** from the component's
  menu (the ⋮ button).

## Prefabs

`Prefabs/` has two ready-made prefabs, ready to drag into a scene as shown in Quick start:

- `Trigger Zone 3D` - a Box Collider set to "Is Trigger" with a Collider Event already attached.
- `Trigger Zone 2D` - a Box Collider 2D set to "Is Trigger" with a Collider Event 2D already attached.

For any other shape, see "Using your own shape" above.

## Sample

Import **Demo** from this package's page in the Package Manager window. It has three walkable scenes, and a `Games` folder with six more:

- **Demo** - one street, 5 m per column, with a station on each side facing the other, in this order: **Actions**
  (one station per Action), **Conditions** (one per Condition, plus the Or Operator and the Hint Material),
  **Options** (Repeat, Trigger For, After Trigger, Hold Time), **Variables** (Set Variable and Variable, with a HUD
  showing the variable) and **Watchers** (Condition Watchers, with no zone and no collider). Each sign has a
  coloured tag for the concept it shows, a description, and what to do when something is needed.
- **Demo 2D** - the 2D side: a side-view corridor (A / D to walk, Space to jump) with Collider Event 2D zones and
  the Rigidbody 2D Action (gravity scale, body type, mass, entering objects), plus a lift moved by a key press.
- **Games** - Pong, Flappy and Invaders, each in two scenes: a 2D one and a 2.5D one (3D physics, a perspective
  camera). They are complete small games, with a score, a game over and a restart, made of Unity and Whenever
  components only: there is no game script. The keyboard moves and shoots (a held key sets a Velocity, and
  letting go sets it back to zero), Instantiate Prefab launches the bullets, bombs and pipes with a Velocity and a
  Lifetime, Collider Events catch goals and hits, Condition Watchers hold the rules, and Variables keep the state and
  the score. Open the Rules object of a scene to read them one by one.
- **Showcase** - twenty-six small game situations that combine them, in five rows from the basics to
  combinations: a door that opens and closes, an animated drawbridge, a bell, a switch, crates that float, a station about feedback
  (a prompt, an outline, a glow, sparks, a sound); a
  locked door and the key that opens it, a lever to hold with a highlight, coins to collect, a statue that moves while you
  don't look, crates handled one by one; two Collider Events on one chest, a timed sequence, lava that hurts
  and respawns you (with hearts), a password to type, a valve to line up, a generator to crank three times; and a row of **Invoke Events**
  examples (particles, a text, a light's intensity, a clip, a bool, several calls at once); and a row about
  **Velocity**: a cannon that fires a ball with a speed and a lifetime, and a pad that throws crates back up.
  A big progress board at the back, run by Condition Watchers, lights a lamp as you solve each station.
  Each station has two boards - what to do and which options it uses, and the steps to build it yourself -
  and nothing in it needs code. The scene is dark on purpose, so the lamps of the examples show.

Its materials and shaders are made for URP. The signs in **Demo** and **Showcase** use TextMesh Pro: the first time you open
one, Unity offers to import the **TMP Essential Resources** - accept. It also includes the **Whenever/Hint Effect** shader and its
**Demo Hint Effect** material (see "Highlighting with an outline" above).

### OSC sample

A second sample, **OSC**, talks to the world outside Unity: TouchDesigner, Max, Pure Data, Ableton, an Arduino or ESP32
with an OSC library, another computer. It is also a full example of the section above: **two files**, one Action and
one Condition, ordinary classes that derive from `ActionBase` and `ConditionBase`, written outside the package, with no
dependency (just a UDP socket from .NET). To use them in a project without importing the sample, copy those two
files (`OscSendAction.cs` and `OscMessageCondition.cs`) anywhere in your Assets.

- **Osc Send** (Action) - sends one OSC message when it runs: a **Host** (an IP address, or a name; 127.0.0.1 is this
  computer), a **Port**, an **Address** (like `/whenever/button`) and a value - a float, an int, a bool, a text, or none.
- **Osc Message** (Condition) - listens on a UDP **Port** and is met when a message with that **Address** has a value that
  passes the comparison (**Greater Than 0.5**, **Equal To 3**...). A button or a slider on the other side is just a
  number. A message with no value counts as 1, true as 1 and false as 0. A button that goes 1 then 0 between two frames
  is not missed: the press counts once. **Log Messages** writes everything that arrives on the port in the Console, to see
  what a board or TouchDesigner sends.

The **OSC** scene shows both without any hardware: hold **Space** and the pad sends `/whenever/button 1` (and 0 when you let go)
to port 9001; a lamp listens on that port, so it lights up after a trip through the network card. To try it for real, change
the **Host** and **Port** of the Send action to your TouchDesigner or Arduino, and the **Port** and **Address** of the
Condition to what it sends.

Good to know: OSC over UDP has no delivery guarantee (it is fine on a local network, a lost message is just lost), a
firewall may block the port, only the first value of a message is compared, addresses are matched exactly (no `*` wildcards),
and the sample does not build for WebGL, which has no sockets. The sample's `.asmdef` only keeps WebGL out; the two files
work without it.

## Gotchas

A few things that aren't bugs, but are easy to trip over:

- **Rotation Condition measures world rotation by default.** If the object you're checking has a rotated
  parent, its world rotation includes the parent's rotation too - not just the number shown on the
  object's own Transform. Switch **Space** to **Self** to compare its local rotation instead.
- **`Transform.eulerAngles` is always 0-360, never negative.** A slight rotation "the wrong way" (e.g. -5°)
  reads as 355°, which can satisfy a "Greater Than" comparison you didn't intend. Rotation Condition
  already normalizes this internally, but keep it in mind if you inspect rotation values elsewhere.
- **Scene Action loading a scene not in Build Settings works in the Editor, but not in a real build.**
  Unity's Editor Play Mode has a convenience fallback that resolves a scene by name across the whole
  project; a built player doesn't have it. Add every scene you load to Build Settings before shipping.
- **Cancel Physics (Transform Action) doesn't pause momentum, it erases it.** A kinematic Rigidbody always
  reports zero velocity. Once restored to non-kinematic after the move finishes, the object resumes at
  rest, not from whatever speed it had before - it won't carry on falling at its old speed, for example.
- **Drag from the Hierarchy, not the Project window, into a Target field.** Dragging a prefab *asset* gives
  you a reference to the asset itself (whose values never change at runtime), not the instance in your
  scene. This is a general Unity gotcha, not specific to this package, but it's an easy mix-up.
- **A Cylinder's Collider is actually a Capsule.** Unity has no native cylinder-shaped collider - the
  default Cylinder primitive gets a Capsule Collider, rounded ends included. The zone gizmo (Debug > Gizmo Color) draws
  the real collider shape, so a "cylinder" zone will show (and behave) like a capsule.

## Tests

The package comes with Play Mode tests (`Tests/Runtime`) and Edit Mode tests (`Tests/Editor`). To run them
in a project, add the package to its `testables` in `Packages/manifest.json`:

```json
"testables": [ "com.jfcartier.whenever" ]
```

then open **Window > General > Test Runner**, or run them without opening the editor:

```bash
Unity -batchmode -nographics -projectPath <project> -runTests -testPlatform PlayMode -testResults results.xml
```

(`-testPlatform EditMode` for the Edit Mode ones.)

## Credits

Initially built starting from the concept behind Alexander Scott's
[Enhanced Trigger Box](https://github.com/alexander-scott/Enhanced-Trigger-Box) - a trigger volume driven by
composable conditions and actions. This package has since diverged into its own architecture (Conditions,
Actions, and Variables as separate composable components, a Condition Watcher for non-physical triggers,
custom Inspector tooling, etc.), but the original idea is worth crediting.
