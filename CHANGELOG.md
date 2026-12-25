# Changelog

All notable changes to this package are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.0.1]

### Changed

- The package description, shown in the Package Manager and on the Asset Store, is written in plain words.

## [1.0.0]

First public release.

### Added

- **Collider Event**, which runs when something enters a zone, and **Condition Watcher**, which checks its
  Conditions continuously without a zone.
- Five Conditions (Input, Looking At, Distance, Rotation and Variable), combined with And / Or and flipped with Not.
- Fourteen Actions, among them Transform, Animation, Audio, Material, Instantiate Prefab, Scene, Set Text, Wait and
  Invoke Events.
- Hold Time, Repeat, After Trigger with Exit Actions, Trigger For and a Hint Material on each Collider Event.
- Variables shared between objects and scenes, which can be saved between sessions.
- Your own Actions and Conditions, each one a small C# class.
- A **Demo** sample with two walkable scenes, one station per feature and a Showcase of fifteen game mechanics.

Requires Unity 6000.0 or later, the Universal Render Pipeline and 3D physics.
