# Conditions and Actions

The list of each is in the [README](../README.md#conditions). This page has the details.

## Conditions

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

## Running Actions one after another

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

---

[All documentation](index.md) · [README](../README.md)
