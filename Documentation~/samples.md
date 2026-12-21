# Samples

Import **Demo** from this package's page in the Package Manager window. It has three walkable scenes, and a `Games` folder with six more:

- **Demo** - one street, 5 m per column, with a station on each side facing the other, in this order: **Actions**
  (one station per Action), **Conditions** (one per Condition, plus the Or Operator and the Hint Material),
  **Options** (Repeat, Trigger For, After Trigger, Hold Time), **Variables** (Set Variable and Variable, with a HUD
  showing the variable) and **Watchers** (Condition Watchers, with no zone and no collider). Each sign has a
  coloured tag for the concept it shows, a description, and what to do when something is needed.
- **Demo 2D** - the 2D side: a side-view corridor (A / D to walk, Space to jump) with Collider Event 2D zones and
  the Rigidbody 2D Action (gravity scale, body type, mass, entering objects), plus a lift moved by a key press.
- **Games** - Pong, Flappy and Invaders, each in two scenes: a 2D one and a 2.5D one (3D physics, a perspective
  camera). They are complete small games, with a score, a game over and a restart, made of Unity and Whenever
  components only: there is no game script. The keyboard moves and shoots (a held key sets a Velocity, and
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

Its materials and shaders are made for URP. The signs in **Demo** and **Showcase** use TextMesh Pro: the first time you open
one, Unity offers to import the **TMP Essential Resources** - accept. It also includes the **Whenever/Hint Effect** shader and its
**Demo Hint Effect** material (see [Highlighting with an outline](highlighting.md)).

## OSC sample

A second sample, **OSC**, talks to the world outside Unity: TouchDesigner, Max, Pure Data, Ableton, an Arduino or ESP32
with an OSC library, another computer. It is also a full example of [writing your own](writing-your-own.md): **two files**, one Action and
one Condition, ordinary classes that derive from `ActionBase` and `ConditionBase`, written outside the package, with no
dependency (just a UDP socket from .NET). To use them in a project without importing the sample, copy those two
files (`OscSendAction.cs` and `OscMessageCondition.cs`) anywhere in your Assets.

- **Osc Send** (Action) - sends one OSC message when it runs: a **Host** (an IP address, or a name; 127.0.0.1 is this
  computer), a **Port**, an **Address** (like `/whenever/button`) and a value - a float, an int, a bool, a text, or none.
- **Osc Message** (Condition) - listens on a UDP **Port** and is met when a message with that **Address** has a value that
  passes the comparison (**Greater Than 0.5**, **Equal To 3**...). A button or a slider on the other side is just a
  number. A message with no value counts as 1, true as 1 and false as 0. A button that goes 1 then 0 between two frames
  is not missed: the press counts once. **Log Messages** writes everything that arrives on the port in the Console, to see
  what a board or TouchDesigner sends.

The **OSC** scene shows both without any hardware: hold **Space** and the pad sends `/whenever/button 1` (and 0 when you let go)
to port 9001; a lamp listens on that port, so it lights up after a trip through the network card. To try it for real, change
the **Host** and **Port** of the Send action to your TouchDesigner or Arduino, and the **Port** and **Address** of the
Condition to what it sends.

Good to know: OSC over UDP has no delivery guarantee (it is fine on a local network, a lost message is just lost), a
firewall may block the port, only the first value of a message is compared, addresses are matched exactly (no `*` wildcards),
and the sample does not build for WebGL, which has no sockets. The sample's `.asmdef` only keeps WebGL out; the two files
work without it.

---

[All documentation](index.md) · [README](../README.md)
