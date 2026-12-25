# Tests

Whenever has Play Mode tests (`Tests/Runtime`) and Edit Mode tests (`Tests/Editor`). They are in the
[GitHub repository](https://github.com/jfcmontmorency/whenever), not in the Asset Store package. To run them,
add a copy of the repository to a project from the Package Manager (**Add package from disk**), then add the
package to the `testables` of the project's `Packages/manifest.json`. The project also needs the **Test
Framework** package.

```json
"testables": [ "individual.jeanfrancois-cartier.whenever" ]
```

then open **Window > General > Test Runner**, or run them without opening the editor:

```bash
Unity -batchmode -nographics -projectPath <project> -runTests -testPlatform PlayMode -testResults results.xml
```

(`-testPlatform EditMode` for the Edit Mode ones.)

---

[All documentation](index.md) · [README](../README.md)
