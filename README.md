![Whenever](https://raw.githubusercontent.com/jfcmontmorency/whenever/media/banner.webp)

# Whenever

**When** something happens, **do** something - built in the Inspector, no code needed (unless that's what you need,
it's possible too).

> A character **walks up to a door** (the *event*, or *trigger*), **presses E** (the *Condition*), and **something happens** (the *Action*).

<table>
  <tr>
    <td align="center" width="33%"><img src="https://raw.githubusercontent.com/jfcmontmorency/whenever/media/step-1-trigger.png" alt="A character steps into a zone" width="240"><br><b>Trigger zone</b></td>
    <td align="center" width="33%"><img src="https://raw.githubusercontent.com/jfcmontmorency/whenever/media/step-2-condition.png" alt="A character standing in the zone, with the E key shown" width="240"><br><b>Condition</b></td>
    <td align="center" width="33%"><img src="https://raw.githubusercontent.com/jfcmontmorency/whenever/media/step-3-action.png" alt="The character vanishes with a poof" width="240"><br><b>Action</b></td>
  </tr>
</table>

Whenever waits for the event, checks the Conditions, then runs the Actions. You configure each of them.

Here is the locked door of the Showcase sample in the Inspector. It opens only if the player has the key **and**
presses E, then it plays a sound and moves the door up.

<p align="center">
  <img src="https://raw.githubusercontent.com/jfcmontmorency/whenever/media/inspector.png" alt="A Collider Event in the Inspector, with two Conditions and two Actions" width="420">
</p>

**Requirements:** Unity 6000.0 or later with the **Universal Render Pipeline (URP)**, and 3D physics (Collider and
Rigidbody). 2D isn't supported. The Built-in Render Pipeline and HDRP aren't supported either, since Unity is
[deprecating both](https://unitydevelopers.co.uk/unity-hdrp-built-in-deprecation-upgrade-plan/) in favour of URP.

## Installation

1. Add the package from **Window > Package Manager** (for an Asset Store purchase, it is listed under **My Assets**).
2. The package brings the **Input System** and **Unity UI** (which includes TextMesh Pro) with it. If Unity asks to
   enable the new Input System, accept - the **Input** Condition reads it (**Project Settings > Player > Active Input
   Handling**: *Input System Package* or *Both*).
3. To try the examples, open the package's page in the Package Manager and import **Demo** from its **Samples**
   tab. It has walkable scenes with one station per feature and a Showcase of fifteen game mechanics.
   Their signs use TextMesh Pro, so if Unity offers to import the **TMP Essential Resources**, accept (or use **Window >
   TextMeshPro > Import TMP Essential Resources**).

## Quick start

1. Drag the ready-made `Trigger Zone 3D` prefab (in this package's `Prefabs` folder) into your scene.
2. Add a Cube to the scene (**GameObject > 3D Object > Cube**).
3. On the zone, under Conditions, click "Add Condition" and pick **Input** - it waits for the **E** key by default.
4. Under Actions, click "Add Action" and pick **GameObject**, then drag the Cube from the Hierarchy into **Target**.
   **Operation** is already on **Disable**.
5. Enter Play Mode, walk into the zone and press **E** and the Cube disappears. (Unity needs a Rigidbody on what walks in,
   or on the zone, and your player usually has one.)

Any object with a Collider can be a zone, see [Using your own shape](Documentation~/components.md#using-your-own-shape).

## Where the logic goes

| Component | Use it for |
| --- | --- |
| **Collider Event** | Something enters a zone. Goes on any object with a Collider. |
| **Condition Watcher** | No zone. The Conditions are checked continuously (e.g. "the player has 3 keys"). |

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
| **Random Pick** | Turns on one object of a list, chosen at random. |
| **Component** | Enables, disables or toggles one component. |
| **Instantiate Prefab** | Creates an object, with a velocity and a lifetime if needed. |
| **Rigidbody** | Changes a body's settings or velocity. |
| **Scene** | Loads or unloads a scene. |
| **Set Text** | Writes a text, which can follow Variables. |
| **Variable** | Writes a value to a Variable. |
| **Invoke Events** | Calls any function, like a Button's On Click. |
| **Wait** | Holds back the Actions below it. |

Each Collider Event also has **Hold Time**, **Repeat**, **After Trigger** (with Exit Actions) and a **Hint
Material** that highlights what can be used.

Missing something? An [Action or a Condition of your own](Documentation~/writing-your-own.md) is one small C# class.

## Documentation

- [Components](Documentation~/components.md) - Collider Event, Condition Watcher, your own shape, prefabs.
- [Conditions and Actions](Documentation~/conditions-and-actions.md) - details, And/Or and Not, Wait sequences.
- [Base options](Documentation~/base-options.md) - Label, Hold Time, After Trigger, Hint Material, Debug, several Collider Events.
- [Repeat, and several objects](Documentation~/repeat-and-several-objects.md) - repeating while inside, Trigger For.
- [Variables](Documentation~/variables.md) - shared values, saving, events.
- [Highlighting with an outline](Documentation~/highlighting.md) - the Hint Effect shader.
- [Writing your own](Documentation~/writing-your-own.md) - Actions and Conditions in C#.
- [Samples](Documentation~/samples.md) - Demo, Showcase.
- [Gotchas](Documentation~/gotchas.md) - easy things to trip over.
- [Tests](Documentation~/tests.md) - running the package's tests.

## Credits

Initially built starting from the concept behind Alexander Scott's
[Enhanced Trigger Box](https://github.com/alexander-scott/Enhanced-Trigger-Box) - a trigger volume driven by
composable conditions and actions. This package has since diverged into its own architecture (Conditions,
Actions, and Variables as separate composable components, a Condition Watcher for non-physical triggers,
custom Inspector tooling, etc.), but the original idea is worth crediting.
