# Samples

Import **Demo** from this package's page in the Package Manager window. It has two walkable scenes, and a `Games` folder with three more:

- **Demo** - one street, 5 m per column, with a station on each side facing the other, in this order: **Actions**
  (one station per Action), **Conditions** (one per Condition, plus the Or Operator and the Hint Material),
  **Options** (Repeat, Trigger For, After Trigger, Hold Time), **Variables** (Set Variable and Variable, with a HUD
  showing the variable) and **Watchers** (Condition Watchers, with no zone and no collider). Each sign has a
  coloured tag for the concept it shows, a description, and what to do when something is needed.
- **Games** - Pong, Flappy and Invaders, in 2.5D, with 3D physics and a perspective camera. They are complete small games, with a score, a game over and a restart, made of Unity and Whenever
  components only, with no game script. The keyboard moves and shoots (a held key sets a Velocity, and
  letting go sets it back to zero), Instantiate Prefab launches the bullets, bombs and pipes with a Velocity and a
  Lifetime, Collider Events catch goals and hits, Condition Watchers hold the rules, and Variables keep the state and
  the score. Open the Rules object of a scene to read them one by one.
- **Showcase** - twenty-six small game situations built from those pieces, without code, in five rows from the
  basics to combinations:
  - a door that opens and closes, an animated drawbridge, a bell, a switch, crates that float, and a station about
    feedback (a prompt, an outline, a glow, sparks, a sound);
  - a locked door and its key, a lever to hold with a highlight, coins to collect, a statue that moves while you
    don't look, crates handled one by one;
  - two Collider Events on one chest, a timed sequence, lava that hurts and respawns you (with hearts), a password
    to type, a valve to line up, a generator to crank three times;
  - **Invoke Events** examples: particles, a text, a light's intensity, a clip, a bool, several calls at once;
  - **Velocity**: a cannon that fires a ball with a speed and a lifetime, and a pad that throws crates back up.

  A big progress board at the back, run by Condition Watchers, lights a lamp as you solve each station. Each station
  has two boards - what to do and which options it uses, and the steps to build it yourself. The scene is dark on
  purpose, so the lamps of the examples show.

Its materials and shaders are made for URP. The signs in **Demo** and **Showcase** use TextMesh Pro, so the first time you open
one, Unity offers to import the **TMP Essential Resources** - accept. It also includes the **Whenever/Hint Effect** shader and its
**Demo Hint Effect** material (see [Highlighting with an outline](highlighting.md)).

---

[All documentation](index.md) · [README](../README.md)
