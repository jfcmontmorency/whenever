# Writing your own Actions and Conditions

Whenever is open, so you can add an Action or a Condition without touching the package. Write a class that derives
from `ActionBase` or `ConditionBase`, in your own scripts (or in your own assembly definition, which then needs a
reference to `JFCartier.Whenever`). It shows up by itself in the **Add Action** / **Add Condition** lists, named
after the class without its `Action` / `Condition` ending, and it works everywhere the built-in ones do - in a
Collider Event, a Condition Watcher, Exit Actions, Wait, Repeat, Hold Time, Not, And / Or.

An Action only has to say what it does:

```csharp
using JFCartier.Whenever;
using UnityEngine;

public class ShakeCameraAction : ActionBase
{
    [Tooltip("How strong the shake is.")]
    public float strength = 0.3f;

    public override void Execute()
    {
        // your code
    }
}
```

Its public fields are drawn in the Inspector as they are, with their `[Tooltip]`s. A Condition is the same, with
`Evaluate()` returning true when it is met:

```csharp
public class HealthLowCondition : ConditionBase
{
    public float below = 20f;

    public override bool Evaluate() => PlayerHealth.Current < below;
}
```

Everything else is optional, to override only when you need it:

| Override | What it is for |
| --- | --- |
| `RequiresCollisionObjectData`, `Execute(GameObject)` / `Evaluate(GameObject)` | Get the object that entered the zone (like **Entering Objects** on the built-in Actions). Only for a Collider Event. |
| `Duration` | How long the Action takes. After Trigger (Set Inactive, Destroy...) waits for it to finish. |
| `CancelExecution()` | The Exit Actions came while the Action was still running: stop your coroutine or tween. |
| `OnAwake()`, `ResetState()` | One-time setup, and cleaning up when the zone starts over. |
| `TryGetValidationWarning(out message)` | The yellow warning in the Inspector when something required is empty. |
| `PausesSequence`, `GetPauseSeconds(...)` | An Action that holds back the ones below it, like **Wait**. |

The Action is a component on the same GameObject as its Collider Event; Whenever adds and hides it for you. The tests
in the GitHub repository have three small ones written the same way, in
[CustomElements.cs](https://github.com/jfcmontmorency/whenever/blob/main/Tests/Runtime/CustomElements.cs). The
**Demo** sample has two more, in `Scripts/Custom`, that you can drop on a station: **Demo Custom Shake** (an Action
that shakes a Transform for a while and puts it back, with a Duration and a `CancelExecution`) and **Demo Custom
Speed** (a Condition met when the object that entered the zone goes faster than a speed, which reads the entering
object).

---

[All documentation](index.md) · [README](../README.md)
