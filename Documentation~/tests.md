# Tests

The package comes with Play Mode tests (`Tests/Runtime`) and Edit Mode tests (`Tests/Editor`). To run them
in a project, add the package to its `testables` in `Packages/manifest.json`:

```json
"testables": [ "com.jfcartier.whenever" ]
```

then open **Window > General > Test Runner**, or run them without opening the editor:

```bash
Unity -batchmode -nographics -projectPath <project> -runTests -testPlatform PlayMode -testResults results.xml
```

(`-testPlatform EditMode` for the Edit Mode ones.)

---

[All documentation](index.md) · [README](../README.md)
