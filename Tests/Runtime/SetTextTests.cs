using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace JFCartier.Whenever.Tests
{
    public class SetTextTests : WheneverTestBase
    {
        // ---- The text ---------------------------------------------------------------------------------

        [Test]
        public void WritesAFixedText()
        {
            TextMeshPro label = MakeTmp();
            SetTextAction action = MakeAction(label.gameObject, "Welcome!");

            action.Execute();

            Assert.AreEqual("Welcome!", label.text);
        }

        [Test]
        public void WritesOnEachKindOfText()
        {
            TextMeshPro tmp = MakeTmp();
            var ui = Make("UI Text").AddComponent<Text>();
            var mesh = Make("Text Mesh").AddComponent<TextMesh>();

            MakeAction(tmp.gameObject, "a").Execute();
            MakeAction(ui.gameObject, "b").Execute();
            MakeAction(mesh.gameObject, "c").Execute();

            Assert.AreEqual("a", tmp.text, "TextMesh Pro");
            Assert.AreEqual("b", ui.text, "UI Text");
            Assert.AreEqual("c", mesh.text, "TextMesh");
        }

        [Test]
        public void ShowsTheValueOfEachKindOfVariable()
        {
            var number = MakeAsset<IntVariable>();
            number.RuntimeValue = 7;
            var ratio = MakeAsset<FloatVariable>();
            ratio.RuntimeValue = 2.5f;
            var flag = MakeAsset<BoolVariable>();
            flag.RuntimeValue = true;
            var word = MakeAsset<StringVariable>();
            word.RuntimeValue = "key";

            SetTextAction action = MakeAction(MakeTmp().gameObject, "{0} {1} {2} {3}", number, ratio, flag, word);

            Assert.AreEqual("7 2.5 true key", action.Compose());
        }

        [Test]
        public void ShowsAFloatWithAtMostTwoDecimalsAndNoCommaWhateverTheLanguage()
        {
            var ratio = MakeAsset<FloatVariable>();
            SetTextAction action = MakeAction(MakeTmp().gameObject, "{0}", ratio);

            ratio.RuntimeValue = 2f;
            Assert.AreEqual("2", action.Compose());
            ratio.RuntimeValue = 1f / 3f;
            Assert.AreEqual("0.33", action.Compose());
            ratio.RuntimeValue = -0.5f;
            Assert.AreEqual("-0.5", action.Compose());
        }

        [Test]
        public void TheVariablesGoInTheOrderOfTheList()
        {
            var first = MakeAsset<IntVariable>();
            first.RuntimeValue = 1;
            var second = MakeAsset<IntVariable>();
            second.RuntimeValue = 2;

            SetTextAction action = MakeAction(MakeTmp().gameObject, "{1} then {0}, {1} again", first, second);

            Assert.AreEqual("2 then 1, 2 again", action.Compose());
        }

        [Test]
        public void ABraceWithNoVariableBehindItIsLeftAsItIsAndNothingBreaks()
        {
            var number = MakeAsset<IntVariable>();
            number.RuntimeValue = 5;
            SetTextAction action = MakeAction(MakeTmp().gameObject, "{0} {1} {x} { } {", number);

            string composed = null;
            Assert.DoesNotThrow(() => composed = action.Compose());
            Assert.AreEqual("5 {1} {x} { } {", composed);
        }

        [Test]
        public void AnEmptyVariableSlotIsLeftAsItIs()
        {
            SetTextAction action = MakeAction(MakeTmp().gameObject, "Score: {0}", (Variable)null);
            Assert.AreEqual("Score: {0}", action.Compose());
        }

        // ---- Keep Updated -----------------------------------------------------------------------------

        [Test]
        public void KeepUpdatedFollowsTheVariablesAfterTheFirstRun()
        {
            var coins = MakeAsset<IntVariable>();
            TextMeshPro label = MakeTmp();
            SetTextAction action = MakeAction(label.gameObject, "Coins: {0}", coins);

            action.Execute();
            Assert.AreEqual("Coins: 0", label.text);

            coins.RuntimeValue = 1;
            Assert.AreEqual("Coins: 1", label.text);
            coins.RuntimeValue = 12;
            Assert.AreEqual("Coins: 12", label.text);
        }

        [Test]
        public void NothingIsWrittenBeforeTheActionRuns()
        {
            var coins = MakeAsset<IntVariable>();
            TextMeshPro label = MakeTmp();
            label.text = "untouched";
            MakeAction(label.gameObject, "Coins: {0}", coins);

            coins.RuntimeValue = 3;

            Assert.AreEqual("untouched", label.text);
        }

        [Test]
        public void KeepUpdatedWatchesEveryVariableInTheList()
        {
            var coins = MakeAsset<IntVariable>();
            var goal = MakeAsset<IntVariable>();
            goal.RuntimeValue = 10;
            TextMeshPro label = MakeTmp();
            MakeAction(label.gameObject, "{0}/{1}", coins, goal).Execute();

            goal.RuntimeValue = 20;
            Assert.AreEqual("0/20", label.text);
            coins.RuntimeValue = 4;
            Assert.AreEqual("4/20", label.text);
        }

        [Test]
        public void KeepUpdatedOffWritesOnce()
        {
            var coins = MakeAsset<IntVariable>();
            TextMeshPro label = MakeTmp();
            SetTextAction action = MakeAction(label.gameObject, "Coins: {0}", coins);
            action.keepUpdated = false;

            action.Execute();
            coins.RuntimeValue = 9;

            Assert.AreEqual("Coins: 0", label.text);
        }

        [Test]
        public void RunningTwiceDoesNotFollowTwice()
        {
            var coins = MakeAsset<IntVariable>();
            TextMeshPro label = MakeTmp();
            SetTextAction action = MakeAction(label.gameObject, "{0}", coins);

            action.Execute();
            action.Execute();
            action.gameObject.SetActive(false); // stops following: one subscription to remove, not two
            coins.RuntimeValue = 5;

            Assert.AreEqual("0", label.text);
        }

        [Test]
        public void StopsFollowingWhenItsObjectIsSwitchedOff()
        {
            var coins = MakeAsset<IntVariable>();
            TextMeshPro label = MakeTmp();
            SetTextAction action = MakeAction(label.gameObject, "Coins: {0}", coins);
            action.Execute();

            action.gameObject.SetActive(false);
            coins.RuntimeValue = 5;

            Assert.AreEqual("Coins: 0", label.text);
        }

        [Test]
        public void ADestroyedActionLeavesNothingBehind()
        {
            var coins = MakeAsset<IntVariable>();
            TextMeshPro label = MakeTmp();
            SetTextAction action = MakeAction(label.gameObject, "{0}", coins);
            action.Execute();

            Object.DestroyImmediate(action.gameObject);

            Assert.DoesNotThrow(() => coins.RuntimeValue = 5, "the Variable still called a destroyed Action");
        }

        [Test]
        public void ADestroyedTargetIsNotAnError()
        {
            var coins = MakeAsset<IntVariable>();
            TextMeshPro label = MakeTmp();
            SetTextAction action = MakeAction(label.gameObject, "{0}", coins);
            action.Execute();

            Object.DestroyImmediate(label.gameObject);

            Assert.DoesNotThrow(() => coins.RuntimeValue = 5);
            Assert.DoesNotThrow(() => action.Execute());
        }

        // ---- In a zone --------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator RunsInAZoneLikeAnyOtherAction()
        {
            var coins = MakeAsset<IntVariable>();
            coins.RuntimeValue = 3;
            TextMeshPro label = MakeTmp();
            ColliderEvent zone = MakeZone();
            SetTextAction action = zone.gameObject.AddComponent<SetTextAction>();
            action.target = label.gameObject;
            action.text = "Coins: {0}";
            action.variables.Add(coins);
            zone.Actions.Add(action);

            MakeMover(Vector3.zero);
            yield return Settle();

            Assert.AreEqual("Coins: 3", label.text);
        }

        [UnityTest]
        public IEnumerator ShowsAVariableChangedByAnotherAction()
        {
            // The usual HUD: one Action counts, another shows - no script in between.
            var coins = MakeAsset<IntVariable>();
            TextMeshPro label = MakeTmp();
            SetTextAction show = MakeAction(label.gameObject, "Coins: {0}", coins);
            show.Execute();

            ColliderEvent zone = MakeZone();
            var add = zone.gameObject.AddComponent<VariableAction>();
            add.targetVariable = coins;
            add.valueMode = ValueMode.Additive;
            add.intValue = 1;
            zone.Actions.Add(add);

            MakeMover(Vector3.zero);
            yield return Settle();

            Assert.AreEqual("Coins: 1", label.text);
        }

        // ---- Setup warnings ---------------------------------------------------------------------------

        [Test]
        public void WarnsAboutAWrongSetup()
        {
            SetTextAction action = MakeAction(null, "Hello");
            string message;
            Assert.IsTrue(action.TryGetValidationWarning(out message));
            StringAssert.Contains("Target is empty", message);

            action.target = Make("No text");
            Assert.IsTrue(action.TryGetValidationWarning(out message));
            StringAssert.Contains("no text", message);

            action.target = MakeTmp().gameObject;
            Assert.IsFalse(action.TryGetValidationWarning(out message), "a fixed text on a text is fine");

            action.text = "A: {0} B: {1}";
            action.variables.Add(MakeAsset<IntVariable>());
            Assert.IsTrue(action.TryGetValidationWarning(out message));
            StringAssert.Contains("{1}", message);

            action.variables.Add(MakeAsset<IntVariable>());
            Assert.IsFalse(action.TryGetValidationWarning(out message));
        }

        // ---- Variable.Changed -------------------------------------------------------------------------

        [Test]
        public void VariablesAnnounceAChangeOfValueAndOnlyThat()
        {
            var count = MakeAsset<IntVariable>();
            int raised = 0;
            count.Changed += () => raised++;

            count.RuntimeValue = 4;
            Assert.AreEqual(1, raised);

            count.RuntimeValue = 4; // the same value: nothing new
            Assert.AreEqual(1, raised);

            count.RuntimeValue = 5;
            Assert.AreEqual(2, raised);
        }

        [Test]
        public void EveryKindOfVariableAnnouncesAChange()
        {
            int raised = 0;
            var f = MakeAsset<FloatVariable>(); f.Changed += () => raised++; f.RuntimeValue = 1f;
            var b = MakeAsset<BoolVariable>(); b.Changed += () => raised++; b.RuntimeValue = true;
            var s = MakeAsset<StringVariable>(); s.Changed += () => raised++; s.RuntimeValue = "x";
            var i = MakeAsset<IntVariable>(); i.Changed += () => raised++; i.RuntimeValue = 1;

            Assert.AreEqual(4, raised);
        }

        [Test]
        public void AResetAnnouncesTheChangeBackToTheInitialValue()
        {
            var count = MakeAsset<IntVariable>();
            count.RuntimeValue = 8;
            int raised = 0;
            count.Changed += () => raised++;

            count.ResetRuntimeValue();

            Assert.AreEqual(1, raised);
            Assert.AreEqual(0, count.RuntimeValue);
        }

        // ---- Helpers ----------------------------------------------------------------------------------

        private TextMeshPro MakeTmp() => Make("TMP Text").AddComponent<TextMeshPro>();

        private SetTextAction MakeAction(GameObject target, string text, params Variable[] variables)
        {
            var action = Make("Set Text").AddComponent<SetTextAction>();
            action.target = target;
            action.text = text;
            action.variables.AddRange(variables);
            return action;
        }
    }
}
