# Samples

Import **Demo** from this package's page in the Package Manager window. It has two walkable scenes, and a `Games` folder with three more:

- **Demo** - one street, 5 m per column, with a station on each side facing the other, in this order: **Actions**
  (one station per Action), **Conditions** (one per Condition, plus the Or Operator and the Hint Material),
  **Options** (Repeat, Trigger For, After Trigger, Hold Time, Required Tags), **Variables** (Set Variable and Variable, with a HUD
  showing the variable) and **Watchers** (Condition Watchers, with no zone and no collider). Each sign has a
  coloured tag for the concept it shows, a description, and what to do when something is needed.
- **Games** - Pong, Flappy and Invaders, in 2.5D, with 3D physics and a perspective camera. They are complete small games, with a score, a game over and a restart, made of Unity and Whenever
  components only, with no game script. The keyboard moves and shoots (a held key sets a Velocity, and
  letting go sets it back to zero), Instantiate Prefab launches the bullets, bombs and pipes with a Velocity and a
  Lifetime, Collider Events catch goals and hits, Condition Watchers hold the rules, and Variables keep the state and
  the score. Open the Rules object of a scene to read them one by one.
- **Showcase** - fifteen game mechanics built from those pieces, without code. The simplest are at the front and the
  most elaborate at the back:
  - doors in several flavours (one that opens as you walk up, one on a timer, one held open by a weight on a pressure
    plate, a locked door and its key), a switch that shows it can be used and lights torches, and a teleporter;
  - things to collect or hold (coins, a lever to hold with a highlight);
  - dangers and puzzles (lava with health on screen and a checkpoint, a statue that moves while you don't look, a
    password to type, a valve to line up);
  - a jump pad and a cannon;
  - a loot chest that gives a random prize.

  A HUD in the corner always shows your health, your coins, the key and the checkpoint. It also says which key to
  press when you stand where one is expected.

  A wooden sign at each station gives its title and what to try. Stand on the pad in front of it to read the game
  idea and the steps to build it yourself, with Whenever's own words in gold. There is one column of steps for each
  mechanic the station shows. Only the settings that differ from Whenever's defaults are listed. Move with
  WASD, look with the mouse and run with Shift. Walking into a loose block pushes it, which the sample's
  `PlayerMovement` script does. The scene is dark on purpose, so the torches and lights of the examples show.

Its materials and shaders are made for URP. The signs in **Demo** and **Showcase** use TextMesh Pro, so the first time you open
one, Unity offers to import the **TMP Essential Resources** - accept. It also includes the **Whenever/Hint Effect** shader and its
**Demo Hint Effect** material (see [Highlighting with an outline](highlighting.md)).

---

[All documentation](index.md) · [README](../README.md)
