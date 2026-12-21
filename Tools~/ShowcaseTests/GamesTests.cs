// Plays the three games built by GamesBuilder (Pong, Flappy, Invaders, in 2.5D) with a virtual keyboard. Same setup as
// ShowcaseTests: copy this folder into the project's Assets (next to the imported Demo sample, with the Games
// folder built), then run the Play Mode tests. Set the SHOTS environment variable to a folder to get a picture
// of each game.

using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace TIM.Whenever.ShowcaseTests
{
    public partial class GamesTests
    {
        private Keyboard m_Keyboard;
        private InputSettings m_SavedSettings;

        [SetUp]
        public void AddKeyboard()
        {
            m_SavedSettings = InputSystem.settings;
            var settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            m_Keyboard = InputSystem.AddDevice<Keyboard>();
            m_Keyboard.MakeCurrent();
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            InputSystem.RemoveDevice(m_Keyboard);
            if (m_SavedSettings != null) InputSystem.settings = m_SavedSettings;
        }

        private IEnumerator Load(string game)
        {
            LogAssert.ignoreFailingMessages = true;
#if UNITY_EDITOR
            string scene = AssetDatabase.FindAssets($"{game} t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith($"/Demo/Games/{game}.unity"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        // ---- No game code ------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator NoGame_UsesAScriptOfItsOwn()
        {
            foreach (string game in new[] { "Pong 2.5D", "Flappy 2.5D", "Invaders 2.5D" })
            {
                yield return Load(game);
                var behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(b => b.gameObject.scene == SceneManager.GetActiveScene())
                    .ToList();
#if UNITY_EDITOR
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Path.GetDirectoryName(SceneManager.GetActiveScene().path) }))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    behaviours.AddRange(prefab.GetComponentsInChildren<MonoBehaviour>(true));
                }
#endif
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    Assert.IsNotNull(behaviour, $"{game}: a missing script");
                    string assembly = behaviour.GetType().Assembly.GetName().Name;
                    Assert.IsTrue(assembly == "TIM.Whenever" || assembly.StartsWith("Unity"),
                        $"{game}: {behaviour.name} uses {behaviour.GetType().FullName}");
                }
            }
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Hold(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(key));
            yield return new WaitForSeconds(seconds);
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
            yield return null;
        }

        private static Transform Find(string path)
        {
            GameObject root = GameObject.Find(path.Substring(0, path.IndexOf('/')));
            Assert.IsNotNull(root, $"missing {path}");
            Transform found = root.transform.Find(path.Substring(path.IndexOf('/') + 1));
            Assert.IsNotNull(found, $"missing {path}");
            return found;
        }

        private static TMP_Text Label(string path) => Find(path).GetComponent<TMP_Text>();

        private static int Value(string variable)
        {
#if UNITY_EDITOR
            string path = AssetDatabase.FindAssets($"\"{variable}\" t:IntVariable")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith($"/{variable}.asset"));
            return AssetDatabase.LoadAssetAtPath<IntVariable>(path).RuntimeValue;
#else
            return 0;
#endif
        }

        private static GameObject Prefab(string name)
        {
#if UNITY_EDITOR
            string path = AssetDatabase.FindAssets("t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith($"/Demo/Games/{name}.prefab"));
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
#else
            return null;
#endif
        }

        private static IEnumerator Shot(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(folder)) yield break;

            yield return null;
            LogAssert.ignoreFailingMessages = true; // batch mode complains about the off-screen texture
            Camera camera = Camera.main;
            var target = new RenderTexture(1280, 720, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            Directory.CreateDirectory(folder);
            File.WriteAllBytes($"{folder}/{name}.png", picture.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            LogAssert.ignoreFailingMessages = false;
        }
    }
}
