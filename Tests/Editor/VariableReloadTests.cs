using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.Editor.Tests
{
    public class VariableReloadTests
    {
        private const string Path = "Assets/WheneverReloadTest.asset";

        private static IntVariable s_Held; // survives when the domain is not reloaded, like a scene reference

        [UnityTest]
        public IEnumerator Variable_StartsFreshWithDomainReloadOff()
        {
            bool wasEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            EnterPlayModeOptions was = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<IntVariable>(), Path);
            AssetDatabase.SaveAssets();
            s_Held = AssetDatabase.LoadAssetAtPath<IntVariable>(Path);

            yield return new EnterPlayMode(false);
            s_Held.RuntimeValue = 5;
            yield return new ExitPlayMode();

            yield return new EnterPlayMode(false);
            int second = s_Held != null ? s_Held.RuntimeValue : -1;
            yield return new ExitPlayMode();

            EditorSettings.enterPlayModeOptionsEnabled = wasEnabled;
            EditorSettings.enterPlayModeOptions = was;
            AssetDatabase.DeleteAsset(Path);
            Assert.AreEqual(0, second, "the second Play session started with the first one's value");
        }
    }
}
