# Variables

Instead of typing a string key, create a Variable asset (**Assets > Create > Whenever >
Variables**) and drag it into a Variable Condition or Variable Action - or click the "+" next to the
field to create one on the spot. Toggle **Persistent** on a Variable to have it saved to disk and
reloaded automatically between play sessions.

A Variable Condition on a **String Variable** compares text with **Equals**, **Not Equals**, **Starts With**
or **Ends With**. Tick **Ignore Case** ("Sesame" = "sesame") and **Ignore Outer Spaces** ("sesame " =
"sesame") when the text comes from the player - for example a word typed in an Input Field. In the
field's **On End Edit** event, pick the String Variable and its **RuntimeValue** (Dynamic string), then
check it with a Condition Watcher.

A Variable raises a **Changed** event (in code: `variable.Changed += ...`) when its Runtime Value is set to a
different value or reset. Nothing polls it. **Set Text** uses it to refresh a text only when there is something new.

Note that a Variable asset is shared - every GameObject that references the same one reads/writes the same
value. There's currently no built-in way to give each instance of a prefab (e.g. each enemy) its own
independent value like HP without writing a script for it.

---

[All documentation](index.md) · [README](../README.md)
