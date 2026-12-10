using System.Collections;
using JFCartier.Whenever;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.ShowcaseTests
{
    /// <summary>The Animation Action's Effect: parameters of the Animator Controller, a clip, stop - and old data.</summary>
    public class AnimationActionTests
    {
        private const string ControllerPath = "Assets/AnimationActionTests.controller";
        private GameObject m_Go;
        private Animator m_Animator;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Go", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Open", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Count", AnimatorControllerParameterType.Int);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.layers[0].stateMachine.AddState("Idle");

            m_Go = new GameObject("Animated");
            m_Animator = m_Go.AddComponent<Animator>();
            m_Animator.runtimeAnimatorController = controller;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(m_Go);
            AssetDatabase.DeleteAsset(ControllerPath);
        }

        private AnimationAction Action(AnimationAction.AnimationEffect effect)
        {
            var action = new GameObject("Action").AddComponent<AnimationAction>();
            action.target = m_Animator;
            action.effect = effect;
            return action;
        }

        [UnityTest]
        public IEnumerator Parameters_AreSetOnTheController()
        {
            yield return null;

            var trigger = Action(AnimationAction.AnimationEffect.SetTrigger);
            trigger.parameterName = "Go";
            trigger.Execute();
            Assert.IsTrue(m_Animator.GetBool("Go"), "trigger");

            var boolean = Action(AnimationAction.AnimationEffect.SetBool);
            boolean.parameterName = "Open";
            boolean.boolValue = true;
            boolean.Execute();
            Assert.IsTrue(m_Animator.GetBool("Open"), "bool true");
            boolean.boolValue = false;
            boolean.Execute();
            Assert.IsFalse(m_Animator.GetBool("Open"), "bool false");

            var integer = Action(AnimationAction.AnimationEffect.SetInt);
            integer.parameterName = "Count";
            integer.intValue = 7;
            integer.Execute();
            Assert.AreEqual(7, m_Animator.GetInteger("Count"));

            var single = Action(AnimationAction.AnimationEffect.SetFloat);
            single.parameterName = "Speed";
            single.floatValue = 2.5f;
            single.Execute();
            Assert.AreEqual(2.5f, m_Animator.GetFloat("Speed"), 0.001f);
        }

        [UnityTest]
        public IEnumerator Stop_DisablesTheAnimator_AndAParameterTurnsItBackOn()
        {
            yield return null;

            Action(AnimationAction.AnimationEffect.Stop).Execute();
            Assert.IsFalse(m_Animator.enabled);

            var boolean = Action(AnimationAction.AnimationEffect.SetBool);
            boolean.parameterName = "Open";
            boolean.Execute();
            Assert.IsTrue(m_Animator.enabled);
        }

        [Test]
        public void OldData_BecomesAnEffect()
        {
            // The three states the old inspector could be in: Stop Animation ticked, a Clip To Play, a Trigger Name.
            var stop = Action(AnimationAction.AnimationEffect.SetBool);
            JsonUtility.FromJsonOverwrite("{\"m_LegacyStop\":1}", stop);
            stop.TryGetValidationWarning(out _);
            Assert.AreEqual(AnimationAction.AnimationEffect.Stop, stop.effect);

            var trigger = Action(AnimationAction.AnimationEffect.SetBool);
            JsonUtility.FromJsonOverwrite("{\"m_LegacyStop\":0,\"parameterName\":\"Play\"}", trigger);
            trigger.TryGetValidationWarning(out _);
            Assert.AreEqual(AnimationAction.AnimationEffect.SetTrigger, trigger.effect);
            Assert.AreEqual("Play", trigger.parameterName);

            var saved = Action(AnimationAction.AnimationEffect.SetBool);
            JsonUtility.FromJsonOverwrite("{\"m_LegacyStop\":-1}", saved);
            saved.TryGetValidationWarning(out _);
            Assert.AreEqual(AnimationAction.AnimationEffect.SetBool, saved.effect, "data saved since Effect existed is left alone");
        }

        [Test]
        public void Warnings_SayWhatIsMissing()
        {
            var action = Action(AnimationAction.AnimationEffect.SetBool);
            Assert.IsTrue(action.TryGetValidationWarning(out string message));
            StringAssert.Contains("Parameter Name", message);

            action.parameterName = "Open";
            Assert.IsFalse(action.TryGetValidationWarning(out _));

            action.effect = AnimationAction.AnimationEffect.PlayClip;
            Assert.IsTrue(action.TryGetValidationWarning(out message));
            StringAssert.Contains("Clip To Play", message);

            action.effect = AnimationAction.AnimationEffect.Stop;
            Assert.IsFalse(action.TryGetValidationWarning(out _));
        }
    }
}
