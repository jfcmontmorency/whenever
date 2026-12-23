using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.Tests
{
    /// <summary>Conditions checked on their own.</summary>
    public class ConditionTests : WheneverTestBase
    {
        // A camera at eye height looking straight ahead (+Z), and a 3 m tall statue 3 m in front of it whose
        // pivot is at its feet.
        private LookingAtCondition MakeLookingAt(out Camera cam, out GameObject statue)
        {
            cam = Make("Camera", new Vector3(0f, 1.6f, 0f)).AddComponent<Camera>();
            cam.fieldOfView = 60f;

            statue = Make("Statue", new Vector3(0f, 0f, 3f));
            GameObject body = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            body.transform.SetParent(statue.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            body.transform.localScale = new Vector3(0.8f, 3f, 0.8f);

            var condition = Make("Watcher").AddComponent<LookingAtCondition>();
            condition.targetCamera = cam;
            condition.target = statue;
            return condition;
        }

        // Looking up at its head: the feet (the pivot) are off the bottom of the screen, the rest isn't.
        [UnityTest]
        public IEnumerator LookingAt_SeesAnyPartOfTheObject()
        {
            LookingAtCondition condition = MakeLookingAt(out Camera cam, out GameObject statue);
            cam.transform.LookAt(statue.transform.position + Vector3.up * 2.8f);
            yield return null;

            Assert.Greater(0f, cam.WorldToViewportPoint(statue.transform.position).y, "the test's pivot should be off screen");
            Assert.IsTrue(condition.Evaluate(), "not seen while most of it is on screen");
        }

        [UnityTest]
        public IEnumerator LookingAt_NotSeenWhenLookingAway()
        {
            LookingAtCondition condition = MakeLookingAt(out Camera cam, out _);
            cam.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return null;

            Assert.IsFalse(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator LookingAt_AWallHidesIt_ATriggerDoesNot()
        {
            LookingAtCondition condition = MakeLookingAt(out _, out _);

            GameObject zone = Make("Zone", new Vector3(0f, 1.5f, 1.5f));
            var box = zone.AddComponent<BoxCollider>();
            box.size = new Vector3(4f, 4f, 0.5f);
            box.isTrigger = true;
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(condition.Evaluate(), "hidden by a trigger");

            box.isTrigger = false;
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(condition.Evaluate(), "seen through a wall");
        }

        // Walking backwards, the player's own collider can be just ahead of the camera for a moment.
        [UnityTest]
        public IEnumerator LookingAt_TheViewersOwnBodyDoesNotHideIt()
        {
            LookingAtCondition condition = MakeLookingAt(out Camera cam, out _);

            GameObject player = Make("Player", new Vector3(0f, 0f, 0.7f));
            var character = player.AddComponent<CharacterController>();
            character.height = 1.8f;
            character.center = new Vector3(0f, 0.9f, 0f);
            GameObject shield = Track(GameObject.CreatePrimitive(PrimitiveType.Cube)); // a child of the player
            shield.transform.SetParent(player.transform, false);
            shield.transform.localPosition = new Vector3(0f, 1.5f, 0.5f);
            cam.transform.SetParent(player.transform, true);
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(condition.Evaluate(), "hidden by the player's own body");

            cam.transform.SetParent(null, true); // the same colliders, no longer the viewer's
            Assert.IsFalse(condition.Evaluate(), "seen through someone else");
        }
    }
}
