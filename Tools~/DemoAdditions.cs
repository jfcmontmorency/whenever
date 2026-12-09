// Adds the Demo scene's Component and Wait stations (one station per Condition and Action: those two were
// missing) to Demo.unity: two instances of the Collider Event Example prefab, at the end of the Actions row.
//
// Not part of the package (folders ending in ~ are ignored by Unity). To run it: import the Demo sample in a
// project, copy this file into that project's Assets/Editor folder, then
//   Unity -batchmode -nographics -projectPath <project> -executeMethod JFCartier.Whenever.Tools.DemoAdditions.RunFromCommandLine -quit
// or Tools > Whenever > Add Component And Wait Stations To Demo. Running it twice does nothing the second time.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace JFCartier.Whenever.Tools
{
    public static class DemoAdditions
    {
        [MenuItem("Tools/Whenever/Add Component And Wait Stations To Demo")]
        public static void RunFromMenu() => Run();

        public static void RunFromCommandLine()
        {
            bool ok = true;
            try
            {
                Run();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                ok = false;
            }

            EditorApplication.Exit(ok ? 0 : 1);
        }

        private static void Run()
        {
            string scenePath = FindAsset("Demo t:Scene", "/Demo/Demo.unity");
            string demo = scenePath.Substring(0, scenePath.Length - "/Demo.unity".Length);
            Scene scene = EditorSceneManager.OpenScene(scenePath);

            Transform triggers = scene.GetRootGameObjects().First(g => g.name == "Triggers").transform;
            if (triggers.Find("Component") != null)
            {
                Debug.Log("[Demo] The Component station is already there.");
                return;
            }

            var example = AssetDatabase.LoadAssetAtPath<GameObject>($"{demo}/Prefabs/Collider Event Example.prefab");
            var green = AssetDatabase.LoadAssetAtPath<Material>($"{demo}/Materials/Demo Condition Met.mat");

            // Component: the box stays, but its Collider is turned off - walk through it.
            Transform component = NewStation(example, triggers, "Component", new Vector3(22.6f, 0.5f, 20f),
                "Component\n(Collider off:\nwalk through it)");
            ColliderEvent zone = component.GetComponentInChildren<ColliderEvent>();
            GameObject target = component.Find("Target").gameObject;
            var box = target.GetComponent<BoxCollider>();
            box.enabled = true; // the example's Target has no Collider on by default: this one starts solid
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            var off = Add<ComponentAction>(zone, zone.Actions);
            off.target = target;
            off.component = box;
            off.operation = ComponentAction.Operation.Disable;

            // Wait: a short pause, a move that takes time, then - once it's over - a change of material.
            Transform wait = NewStation(example, triggers, "Wait", new Vector3(27.6f, 0.5f, 20f),
                "Wait\n(1 s, then until\nthe move is over)");
            zone = wait.GetComponentInChildren<ColliderEvent>();
            target = wait.Find("Target").gameObject;

            var pause = Add<WaitAction>(zone, zone.Actions);
            pause.mode = WaitAction.WaitMode.Seconds;
            pause.seconds = 1f;

            var up = Add<TransformAction>(zone, zone.Actions);
            up.target = target.transform;
            up.modifyPosition = true;
            up.position = target.transform.position + Vector3.up * 2f;
            up.animate = true;
            up.duration = 1.5f;

            var untilDone = Add<WaitAction>(zone, zone.Actions);
            untilDone.mode = WaitAction.WaitMode.UntilPreviousActionsFinish;

            var paint = Add<MaterialAction>(zone, zone.Actions);
            paint.targetRenderer = target.GetComponent<Renderer>();
            paint.newMaterial = green;

            foreach (var owner in new[] { component, wait }.SelectMany(t => t.GetComponentsInChildren<ColliderEvent>()))
            {
                EditorUtility.SetDirty(owner);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Demo] Added the Component and Wait stations.");
        }

        private static Transform NewStation(GameObject example, Transform parent, string name, Vector3 position, string text)
        {
            var station = (GameObject)PrefabUtility.InstantiatePrefab(example, parent);
            station.name = name;
            station.transform.position = position;
            var label = station.GetComponentInChildren<TextMesh>();
            label.text = text;
            PrefabUtility.RecordPrefabInstancePropertyModifications(label);
            return station.transform;
        }

        /// <summary>Adds an Action the way the Inspector does: hidden, and listed by its owner.</summary>
        private static T Add<T>(ColliderEventBase owner, IList<ActionBase> list) where T : ActionBase
        {
            var element = owner.gameObject.AddComponent<T>();
            element.hideFlags = HideFlags.HideInInspector;
            list.Add(element);
            return element;
        }

        private static string FindAsset(string filter, string endsWith) =>
            AssetDatabase.FindAssets(filter).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith(endsWith))
            ?? throw new InvalidOperationException("Import the Whenever Demo sample first.");
    }
}
