![Whenever](https://raw.githubusercontent.com/jfcmontmorency/whenever/media/banner.webp)

# Whenever

**When** something happens, **do** something - built in the Inspector, without writing code.

Add a **Collider Event** to a zone (or a **Condition Watcher** to any object), stack **Conditions** ("the player
presses E") and **Actions** ("play a sound", "move the door"), and press Play.

<!-- Inspector screenshot goes here -->

**Requirements:** Unity 6000.0 or later with the **Universal Render Pipeline (URP)**; the Built-in Render Pipeline
and HDRP aren't supported.

## Installation

1. Add the package from **Window > Package Manager** (for an Asset Store purchase, it is listed under **My Assets**).
2. The package brings the **Input System** and **Unity UI** (which includes TextMesh Pro) with it. If Unity asks to
   enable the new Input System, accept - the **Input** Condition reads it (**Project Settings > Player > Active Input
   Handling**: *Input System Package* or *Both*).
3. To try the examples, open the package's page in the Package Manager and import **Demo** (or **OSC**) from its
   **Samples** tab. Their signs use TextMesh Pro: if Unity offers to import the **TMP Essential Resources**, accept
   (or use **Window > TextMeshPro > Import TMP Essential Resources**).

## Quick start

1. Drag a ready-made prefab (in this package's `Prefabs` folder) into your scene: `Trigger Zone 3D` for a
   3D project, `Trigger Zone 2D` for a 2D one.
2. Under Conditions, click "Add Condition" and pick **Input** - it waits for the **E** key by default.
3. Under Actions, click "Add Action" and pick one (e.g. Invoke Events).
4. Enter Play Mode, walk into the zone and press **E**.

Any object with a Collider can be a zone: see [Using your own shape](Documentation~/components.md#using-your-own-shape).

## Where the logic goes

| Component | Use it for |
| --- | --- |
| **Collider Event** | Something enters a zone. Goes on any object with a Collider. |
| **Collider Event 2D** | The same, for 2D games, with a Collider2D. |
| **Condition Watcher** | No zone: the Conditions are checked continuously ("the player has 3 keys"). |

## Conditions

| Condition | Met when |
| --- | --- |
| **Input** | A key or an Input Action is pressed, released or held. |
| **Looking At** | An object is (or isn't) visible on the camera's screen. |
| **Distance** | Two points are closer or farther than a value. |
| **Rotation** | An object's rotation on one axis passes a value. |
| **Variable** | A Variable compares to a value. |

Combine them with **And / Or**, and flip one with **Not**.

## Actions

| Action | What it does |
| --- | --- |
| **Transform** | Moves, rotates or scales, at once or animated. |
| **Animation** | Plays a clip, sets an Animator parameter, or stops. |
| **Audio** | Plays or stops an Audio Source. |
| **Material** | Replaces, adds or restores a material. |
| **GameObject** | Enables, disables, toggles or destroys an object. |
| **Component** | Enables, disables or toggles one component. |
| **Instantiate Prefab** | Creates an object, with a velocity and a lifetime if needed. |
| **Rigidbody** / **Rigidbody 2D** | Changes a body's settings or velocity. |
| **Scene** | Loads or unloads a scene. |
| **Set Text** | Writes a text, which can follow Variables. |
| **Variable** | Writes a value to a Variable. |
| **Invoke Events** | Calls any function, like a Button's On Click. |
| **Wait** | Holds back the Actions below it. |

Each Collider Event also has **Hold Time**, **Repeat**, **After Trigger** (with Exit Actions) and a **Hint
Material** that highlights what can be used.

Missing something? An [Action or a Condition of your own](Documentation~/writing-your-own.md) is one small C# class.

## Samples

Import them from the package's **Samples** tab in the Package Manager:

- **Demo** - walkable scenes with one station per feature (3D and 2D), a Showcase of twenty-six game situations,
  and six small games (Pong, Flappy and Invaders, in 2D and 2.5D).
- **OSC** - talk to TouchDesigner, Arduino and others.

## Documentation

- [Components](Documentation~/components.md) - Collider Event, Condition Watcher, your own shape, 2D, prefabs.
- [Conditions and Actions](Documentation~/conditions-and-actions.md) - details, And/Or and Not, Wait sequences.
- [Base options](Documentation~/base-options.md) - Label, Hold Time, After Trigger, Hint Material, Debug, several Collider Events.
- [Repeat, and several objects](Documentation~/repeat-and-several-objects.md) - repeating while inside, Trigger For.
- [Variables](Documentation~/variables.md) - shared values, saving, events.
- [Highlighting with an outline](Documentation~/highlighting.md) - the Hint Effect shader.
- [Writing your own](Documentation~/writing-your-own.md) - Actions and Conditions in C#.
- [Samples](Documentation~/samples.md) - Demo, Demo 2D, Games, Showcase, OSC.
- [Gotchas](Documentation~/gotchas.md) - easy things to trip over.
- [Tests](Documentation~/tests.md) - running the package's tests.

## Credits

Initially built starting from the concept behind Alexander Scott's
[Enhanced Trigger Box](https://github.com/alexander-scott/Enhanced-Trigger-Box) - a trigger volume driven by
composable conditions and actions. This package has since diverged into its own architecture (Conditions,
Actions, and Variables as separate composable components, a Condition Watcher for non-physical triggers,
custom Inspector tooling, etc.), but the original idea is worth crediting.
