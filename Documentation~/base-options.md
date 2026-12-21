# Base options

- **Label** - optional name, to tell several Collider Events (or Condition Watchers) on the same GameObject
  apart - e.g. "Music" and "Door". Also shown in the debug log. See [Several Collider Events on one object](#several-collider-events-on-one-object).
- **Hold Time** - how many seconds the Conditions must stay true, without interruption, before Actions run.
- **After Trigger** - what happens once Actions have run (deactivate, destroy, do nothing and reset, or
  wait and run Exit Actions once the Conditions/zone go inactive again).
- **Repeat** - run the Actions again at regular intervals for as long as the zone stays occupied. See
  [Repeating while inside](repeat-and-several-objects.md#repeating-while-inside).
- **Hint Material** - optional. A material applied to a target while the Conditions above aren't all met
  yet, and automatically restored once they are (or once the zone is left before they are) - useful as a
  hint that an interaction is available, e.g. highlighting the object you can press E on until you
  actually press it. Reflects the combined Condition list result (respecting And/Or), not any single
  Condition on its own.
  With **Add On Top** ticked, the Hint Material is put on top of the target's own materials instead of
  replacing them - see [Highlighting with an outline](highlighting.md).
  With a **Hold Time** above 0, **While Holding** appears, a second material shown on the same target, in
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

## Several Collider Events on one object

A zone has a single Conditions list and a single Actions list. To make the same zone do two independent
things - play music as soon as you walk in, and open a door only if you hold E for 2 seconds - add a
second **Collider Event** to the same GameObject instead of copying the collider onto a child object. Both
share the zone (they see the same objects enter and leave), and each has its own Conditions, Actions,
Hold Time, After Trigger, Repeat, Trigger For and Hint Material. Give each one a **Label** to tell them
apart. A Condition Watcher can sit next to them too.

Things to know:

- **After Trigger** acts on the whole GameObject, so **Set Inactive**, **Destroy** and **Destroy Parent**
  also stop the other Collider Events on it.
- Two Hint Materials on the same Renderer at the same time. The one applied last shows, and the original
  materials still come back once neither needs them.
- Each Collider Event owns its Conditions and Actions. Removing one removes them too, and **Copy
  Component** then **Paste Component As New** gives the copy its own Conditions and Actions. If an older
  version left unused ones behind, choose **Remove Unused Conditions And Actions** from the component's
  menu (the ⋮ button).

---

[All documentation](index.md) · [README](../README.md)
