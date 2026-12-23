# Conditions and Actions

The list of each is in the [README](../README.md#conditions). This page has the details.

## Conditions

**Distance** compares the distance between two points with a value. A zone already tells you that
something is *inside* it, so Distance is for what a zone can't say on its own, such as two objects that both move
(an enemy and the player), a check with no zone at all (on a Condition Watcher, e.g. "the companion is more
than 20 m from the player"), or one precise spot inside a bigger zone. For that last one, set its **Target
Mode** to **Entering Objects**. The distance is then measured from whatever entered the zone - with
**Trigger For: Each Object**, from each object in turn - e.g. a room-sized zone where the Condition is
"the object that walked in is within 2 m of the lever".

Each condition after the first has an **And/Or** selector relating it to the one above it, read strictly
top to bottom (e.g. "A Or B And C" reads as "(A Or B) And C").

Every condition also has a **Not** checkbox in its header, next to the remove button. It flips that
condition's own result - true becomes false and false becomes true - before it is combined with the others
by And/Or. Use it for "the opposite of": *Variable "Has Key" is true* with **Not** ticked means "the player
does **not** have the key"; *Distance less than 5* with **Not** ticked means "farther than 5".

Not applies to the single condition it's on, not to the ones around it. With **A**, then **Or Not B**, then
**And C**, the result reads strictly top to bottom as "(A Or (Not B)) And C".

## Actions

The **Rigidbody** Action can also give a body a **Velocity**. Set it (the body moves at that speed from now
on, whatever it did before) or add to it (a push), in the world's directions or the body's own (Self, so
`(0, 0, 5)` is five metres per second forward). Set it to zero to stop it. **Instantiate Prefab** can start the new
object with an **Initial Velocity** (World, or Self, which is relative to the spawn point's rotation) and a **Lifetime**,
after which it removes itself - enough for a bullet, a ball or a pipe, with no script. The prefab needs a Rigidbody
on its root.

**GameObject** enables, disables, toggles or destroys a whole object. **Component** enables, disables or
toggles just one of its components - a Light, a Collider, a Renderer, an Audio Source, one of your own
scripts. Pick the Target, then the component from the list of those that can be turned on and off.

**Set Text** writes a text on a TextMesh Pro text (UI or 3D), a UI Text or a TextMesh. Drag the object that has it into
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

## Picking at random

**Random Pick** turns on one object of its list and turns the others off. Each object has a **Weight**, and one with
twice the Weight of another comes up twice as often. The Inspector shows the chance that gives. A Weight of 0 never
comes up.

What happens next belongs to the object that was picked, so no Variable is needed. A chest that gives a surprise
is built like this.

```
Chest        a Trigger Zone with an Input Condition and Random Pick
├─ Gold      weight 70
├─ Potion    weight 25
└─ Trap      weight 5
```

1. Turn the three children off, and list them in **Random Pick**.
2. Give each child a **Condition Watcher** with no Condition. Its Actions run as soon as the child is turned on, so
   put there what this prize does (play a sound, add coins, take health away).
3. Set the zone's **After Trigger** to **Set Inactive** if the chest opens only once.

Every copy of the chest prefab draws for itself. When the same object is picked again, it is turned off and on, so
its Watcher runs again. The same Action can also show one of several models, or make something appear at one of
several places.

A list shouldn't contain the object that holds the Action, or one of its parents, since turning it off would switch
off the zone.

## Moving an object while a key is held

A block that moves as long as **F** is down and stops when it is let go needs no script. Give the block a
**Rigidbody**, tick **Freeze Rotation** in its Constraints so that it doesn't tumble, and add a **Condition
Watcher** with these settings.

| Setting | Value |
|---|---|
| Condition | **Input**, key **F**, **Trigger On: Held** |
| After Trigger | **Execute Exit Actions** |
| Repeat | on, with a Repeat Interval of 0.01 |
| Actions | **Rigidbody**, Velocity **Set** to (0, 0, 2) |
| Exit Actions | **Rigidbody**, Velocity **Set** to (0, 0, 0) |

The velocity is in metres per second, so this block moves 2 m every second. **Repeat** gives it its speed again after
a bump. Untick **Use Gravity** in both Actions if the block shouldn't fall, since a Rigidbody Action always applies
that box. The block stops against walls, which a **Transform** Action would move it through.

To make **F** work only near the block, add a **Distance** Condition between the player and the block. A zone is
less suited here, because letting go of the key inside a zone doesn't run its Exit Actions. They run when the
object leaves.

The Pong game in the Demo sample moves its paddles this way.

## Running Actions one after another

By default, every Action in the list starts at the same moment, top to bottom. To space them out in time,
put a **Wait** Action between them. Everything above it runs first, the list then pauses, and everything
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
  Actions**. There, leaving the zone cuts the sequence short and runs the Exit Actions straight away. On a
  Condition Watcher in that mode, the Conditions going false does the same - so they need to stay true
  for the whole sequence.
- **Set Inactive**, **Destroy** and **Destroy Parent** wait for the whole sequence to finish first.

---

[All documentation](index.md) · [README](../README.md)
