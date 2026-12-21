# Components

- **Collider Event** - add alongside any native Collider (mark it "Is Trigger"). Waits for something to
  enter the zone, then checks the Conditions. Optionally restrict which Tags can trigger it - leave every
  box unchecked to let anything with a Collider trigger it. For what happens when
  [several objects are inside](repeat-and-several-objects.md#several-objects-in-the-zone), see **Trigger For**.
- **Condition Watcher** - no Collider needed. Checks the Conditions continuously from the moment the
  scene starts, for things that don't happen at a place (e.g. "wait until the player has 3 keys").

In the Hierarchy, a GameObject with a Collider Event shows a green zone icon at the right of its row, and
one with a Condition Watcher an amber eye - with a count when it has several, faded when they're all turned
off, and their Labels when you hover it. Turn them off in **Preferences > Whenever**.

## Using your own shape

A **Collider Event** can go on any GameObject that has a Collider - a cube, sphere, capsule, a Mesh
Collider, anything. The shape is yours to choose:

1. Add a Collider to the GameObject (or use one it already has).
2. Tick **Is Trigger** on that Collider, so things pass through it instead of bumping into it.
3. Add **Collider Event** to the same GameObject.

Unity only reports a trigger overlap when at least one of the two objects has a **Rigidbody** (usually the player or
whatever is moving).
You will usually also want to **remove the Mesh Renderer** (and its Mesh Filter). A Collider Event is most
often a logic zone - "the player reached this spot" - that isn't meant to be seen in the game, only to
detect something. Without a Mesh Renderer the zone is invisible at runtime but still works exactly the
same, and the zone gizmo (Debug > Gizmo Color) can still show its outline in the Scene view. (`Trigger Zone 3D` already
ships with its Mesh Renderer disabled.) Keep the Mesh Renderer only if the zone is also meant to be a
visible object, or if you point a Hint Material or Material Action at the zone's own Renderer.

## Prefabs

`Prefabs/` has a ready-made prefab, ready to drag into a scene as shown in [Quick start](../README.md#quick-start):

- `Trigger Zone 3D` - a Box Collider set to "Is Trigger" with a Collider Event already attached.

For any other shape, see [Using your own shape](#using-your-own-shape).

---

[All documentation](index.md) · [README](../README.md)
