# Highlighting with an outline

The **Material** Action (Mode **Add**) and the Hint Material (**Add On Top**) add a material **on top of**
the object's own ones, instead of replacing them like Apply does, so the object keeps its look and gains
whatever your material draws over and around it. **Restore Original** (or the Hint Material ending) takes
it off again.

1. Get a highlight material. The Demo sample comes with one ready to use, **Demo Hint Effect**, made with
   the sample's **Whenever/Hint Effect** shader, which mixes effects you can each turn off - **Fill**
   (the object covered with a colour, up to solid), **Rim Glow** (a glow on its edges), **Outline** (a line
   around its silhouette), **Show Behind Objects** (the parts hidden behind something drawn as stripes, with
   the Outline showing through - like a character seen through a wall) and **Pulse** (all of them breathing
   over time). Any other shader that draws as
   an extra material works too - one you wrote, one from Shader Graph, or an outline asset.
2. Either use it as a **Hint Material** (Add On Top ticked) - e.g. highlight the lever you can press E on
   until you press it - or add a **Material** Action in mode **Add** (and a **Restore Original** one in the
   Exit Actions, with Execute Exit Actions).

Things to know. An object made of several sub-meshes (a model with several materials) is highlighted as a
whole. For that, Whenever lays a child named **Whenever Highlight** over it while the material is on, so
turning off the object's Renderer alone leaves the highlight showing. Hint Effect's outline follows the
mesh, so it picks up the shape of a detailed mesh. On a hard-edged one (a cube, a cylinder) it would split
open at the edges, but with **Smooth Outline Corners** on (the default), Whenever closes those gaps when it
puts the material on. That needs a Mesh Renderer whose mesh is readable (**Read/Write** in the model's import
settings - Unity's built-in Cube, Cylinder and so on already are); otherwise, on a Skinned Mesh Renderer, or
with the material put on by hand, the gaps can show. On a bumpy mesh the Rim Glow shows every bump - set its
alpha to 0 for a perfectly flat Fill. **Contact Tolerance** is how far the object can sink into what it rests
on (the ground) before that part counts as hidden. Raise it if stripes or a broken outline show along the base
of an object half-buried in the ground.

---

[All documentation](index.md) · [README](../README.md)
