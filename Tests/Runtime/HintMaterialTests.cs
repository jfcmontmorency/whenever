using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.Tests
{
    /// <summary>Hint Material, and the Holding Material shown in its place while the Hold Time runs (0.18.0).</summary>
    public class HintMaterialTests : WheneverTestBase
    {
        private Material m_Original, m_Hint, m_Holding;
        private BoolVariable m_Open;
        private Renderer m_Lever;
        private Counter m_Fired;

        private Material MakeMaterial(string name)
        {
            return Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name });
        }

        // A zone with someone already inside, waiting for a bool to become true, with a lever off to the side
        // wearing the Hint Material.
        private ColliderEvent MakeLeverZone(float holdTime)
        {
            m_Original = MakeMaterial("Original");
            m_Hint = MakeMaterial("Hint");
            m_Holding = MakeMaterial("Holding");

            GameObject lever = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            lever.transform.position = new Vector3(50f, 0f, 0f);
            m_Lever = lever.GetComponent<Renderer>();
            m_Lever.sharedMaterial = m_Original;

            ColliderEvent zone = MakeZone();
            zone.holdTime = holdTime;
            // The zone stays active after firing, until the object leaves: the material must still come off
            // when the Actions run.
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            zone.showHintMaterial = true;
            zone.hintTargetMode = TargetMode.SpecificObject;
            zone.hintRenderer = m_Lever;
            zone.hintMaterial = m_Hint;
            zone.holdingMaterial = m_Holding;

            m_Open = MakeAsset<BoolVariable>();
            var condition = zone.gameObject.AddComponent<VariableCondition>();
            condition.targetVariable = m_Open;
            condition.boolThreshold = true;
            zone.Conditions.Add(condition);
            m_Fired = AddCounter(zone.gameObject, zone.Actions);

            MakeMover(Vector3.zero);
            return zone;
        }

        private static IEnumerator Frames(int count = 2)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator HoldingMaterial_ShowsWhileTheHoldTimeRuns()
        {
            MakeLeverZone(holdTime: 0.5f);
            yield return Settle();
            Assert.AreEqual(m_Hint, m_Lever.sharedMaterial, "no hint before the Conditions are met");

            m_Open.RuntimeValue = true;
            yield return Frames();
            Assert.AreEqual(m_Holding, m_Lever.sharedMaterial, "no Holding Material while holding");
            Assert.AreEqual(0, m_Fired.Count);

            // Let go before the end: the hint comes back.
            m_Open.RuntimeValue = false;
            yield return Frames();
            Assert.AreEqual(m_Hint, m_Lever.sharedMaterial, "the hint didn't come back after letting go");

            m_Open.RuntimeValue = true;
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(1, m_Fired.Count);
            Assert.AreEqual(m_Original, m_Lever.sharedMaterial, "still wearing a material after the Actions ran");
        }

        [UnityTest]
        public IEnumerator HoldingMaterial_IsIgnoredWithoutHoldTime()
        {
            MakeLeverZone(holdTime: 0f);
            yield return Settle();
            Assert.AreEqual(m_Hint, m_Lever.sharedMaterial);

            m_Open.RuntimeValue = true;
            yield return Frames();
            Assert.AreEqual(1, m_Fired.Count);
            Assert.AreEqual(m_Original, m_Lever.sharedMaterial);
        }

        [UnityTest]
        public IEnumerator HintMaterial_CanBeEmpty_WithOnlyAHoldingMaterial()
        {
            ColliderEvent zone = MakeLeverZone(holdTime: 0.5f);
            zone.hintMaterial = null;
            yield return Settle();
            Assert.AreEqual(m_Original, m_Lever.sharedMaterial, "a hint showed with no Hint Material");

            m_Open.RuntimeValue = true;
            yield return Frames();
            Assert.AreEqual(m_Holding, m_Lever.sharedMaterial);

            m_Open.RuntimeValue = false;
            yield return Frames();
            Assert.AreEqual(m_Original, m_Lever.sharedMaterial);
        }
    }
}
