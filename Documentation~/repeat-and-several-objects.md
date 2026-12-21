# Repeat, and several objects

What happens while something stays in a zone, and when several objects are inside.

## Repeating while inside

Normally, once the Actions have run, a Collider Event doesn't fire again until the object leaves the zone
and comes back in. Turn on **Repeat** to have it keep going instead - the typical case is lava, where the zone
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
- Once **Max Repeats** is reached, it behaves like a normal Collider Event, so the object has to leave and
  re-enter before it fires again.
- With **Execute Exit Actions** and a **Max Repeats** above 0, an extra option appears, **Exit Actions When
  Repeats Finish**. Tick it to run the Exit Actions as soon as the last repeat is done (once its Actions
  have finished), instead of waiting for the object to leave - e.g. the lava burns 5 times, then a "burning
  ends" effect plays. The cycle then ends as if the object had left, so the Exit Actions don't run a second
  time when it does. On a Condition Watcher, it then waits for the Conditions to go false before it can
  start a new series.
- On a **Condition Watcher** there is no zone, so it repeats for as long as the Conditions stay true. When
  they go false the cycle ends, and when they're true again it starts over from a first run.
- Repeat isn't offered with **Set Inactive**, **Destroy** or **Destroy Parent**, since those remove or
  deactivate the GameObject after the first run.

## Several objects in the zone

A Collider Event has a **Trigger For** setting:

- **Zone** (default) - the zone as a whole runs once, however many objects are inside. It stays occupied
  until the last one has left, and Entering Objects Actions act on the most recent one still inside. Right
  for "something is in the room", like a light, a door or a music change.
- **Each Object** - every object that enters gets its **own run**. Right for lava, a healing field, a
  slowing mud patch, or anything that should affect each object separately.

In **Each Object** mode:

- Each object has its own **Hold Time**, its own **Repeat** (own interval, own Max Repeats) and its own
  exit. Two objects entering in the same frame, or while another is still waiting out its Hold Time, are
  all handled; Actions set to **Entering Objects** act on each one.
- An object leaving only ends **its** run. With **Execute Exit Actions**, the Exit Actions run for that
  object alone (Entering Objects Exit Actions act on it); the others carry on. A run that has already
  started still finishes, as usual. An object destroyed or deactivated while inside ends its own run too.
- Each object has to leave and come back before it fires again (unless Repeat is on), exactly like a
  single object in Zone mode.
- **Set Inactive**, **Destroy** and **Destroy Parent** aren't offered, since they would remove the whole zone
  after the first object.
- Conditions are checked separately for each object, so a **Distance** set to Entering Objects - or a
  Condition of your own that uses the object (`RequiresCollisionObjectData`) - sees the right one. Hint
  Material applies to each object too.

Two limits, both because Actions are shared by all the objects:

- A **Transform** set to animate, and an **Animation** Action playing a clip, each hold a single running
  animation. With several objects at once, the newest run replaces the one before it. For those, use
  instant changes, or keep Trigger For on Zone.
- **Audio** plays one AudioSource, so objects share it - they don't each get a sound of their own.

Material, Rigidbody, Variable, Invoke Events, Instantiate Prefab, GameObject and Component Actions have no
such limit.

---

[All documentation](index.md) · [README](../README.md)
