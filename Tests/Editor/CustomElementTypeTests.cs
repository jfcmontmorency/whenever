using System.Linq;
using JFCartier.Whenever.Editor;
using JFCartier.Whenever.Tests;
using NUnit.Framework;

namespace JFCartier.Whenever.Tests.Editor
{
    /// <summary>
    /// The "Add Action" / "Add Condition" lists come from TypeCache: an element written in another assembly shows
    /// up without anything being registered. (The elements are in Tests/Runtime/CustomElements.cs.)
    /// </summary>
    public class CustomElementTypeTests
    {
        [Test]
        public void CustomAction_IsInTheAddActionList()
        {
            CollectionAssert.Contains(ComponentTypeCache.ActionTypes, typeof(RecordAction));
            CollectionAssert.Contains(ComponentTypeCache.ActionTypes, typeof(RecordEnteringAction));
        }

        [Test]
        public void CustomCondition_IsInTheAddConditionList()
        {
            CollectionAssert.Contains(ComponentTypeCache.ConditionTypes, typeof(SwitchCondition));
        }

        [Test]
        public void CustomElements_AreNamedWithoutTheirSuffix()
        {
            Assert.AreEqual("Record", ComponentTypeCache.DisplayName(typeof(RecordAction)));
            Assert.AreEqual("Record Entering", ComponentTypeCache.DisplayName(typeof(RecordEnteringAction)));
            Assert.AreEqual("Switch", ComponentTypeCache.DisplayName(typeof(SwitchCondition)));
        }

        [Test]
        public void CustomElements_AreNotInTheOtherList()
        {
            Assert.IsFalse(ComponentTypeCache.ConditionTypes.Contains(typeof(RecordAction)));
            Assert.IsFalse(ComponentTypeCache.ActionTypes.Contains(typeof(SwitchCondition)));
        }
    }
}
