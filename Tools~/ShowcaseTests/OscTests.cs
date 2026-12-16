// Tests of the OSC sample (Samples~/OSC): the Action and the Condition over a real UDP socket on this computer, and
// the OSC scene played end to end - the pad sends, the network card carries it, the lamp lights. Same setup as
// ShowcaseTests: copy this folder into the project's Assets, import the OSC sample, then run the Play Mode tests.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using JFCartier.Whenever.Osc;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

namespace JFCartier.Whenever.ShowcaseTests
{
    public class OscTests
    {
        private readonly List<GameObject> m_Created = new List<GameObject>();
        private readonly List<UdpClient> m_Clients = new List<UdpClient>();
        private int m_Port;

        [SetUp]
        public void PickAPort()
        {
            // Away from 9001 (the scene's), and different every time so a slow socket close can't get in the way.
            m_Port = UnityEngine.Random.Range(20000, 40000);
        }

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in m_Created) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            foreach (UdpClient client in m_Clients) client.Close();
            m_Created.Clear();
            m_Clients.Clear();
        }

        // ---- The Action: what goes on the wire --------------------------------------------------------

        [UnityTest]
        public IEnumerator Action_SendsAFloatTheWayTheSpecSaysItShould()
        {
            UdpClient receiver = Receiver();
            OscSendAction action = Action("/a", OscSendAction.ValueType.Float);
            action.floatValue = 1f;
            action.Execute();

            // "/a" and ",f" are each padded with zeros to 4 bytes; 1.0f is 3F 80 00 00, big endian.
            byte[] expected = { (byte)'/', (byte)'a', 0, 0, (byte)',', (byte)'f', 0, 0, 0x3F, 0x80, 0, 0 };
            yield return Datagram(receiver, bytes => CollectionAssert.AreEqual(expected, bytes));
        }

        [UnityTest]
        public IEnumerator Action_SendsEachKindOfValue()
        {
            UdpClient receiver = Receiver();
            OscSendAction action = Action("/v", OscSendAction.ValueType.Int);

            action.intValue = -2;
            action.Execute();
            yield return Datagram(receiver, bytes => CollectionAssert.AreEqual(
                new byte[] { (byte)'/', (byte)'v', 0, 0, (byte)',', (byte)'i', 0, 0, 0xFF, 0xFF, 0xFF, 0xFE }, bytes));

            action.valueType = OscSendAction.ValueType.Bool;
            action.boolValue = true;
            action.Execute();
            yield return Datagram(receiver, bytes => CollectionAssert.AreEqual(
                new byte[] { (byte)'/', (byte)'v', 0, 0, (byte)',', (byte)'T', 0, 0 }, bytes));

            action.boolValue = false;
            action.Execute();
            yield return Datagram(receiver, bytes => CollectionAssert.AreEqual(
                new byte[] { (byte)'/', (byte)'v', 0, 0, (byte)',', (byte)'F', 0, 0 }, bytes));

            action.valueType = OscSendAction.ValueType.None;
            action.Execute();
            yield return Datagram(receiver, bytes => CollectionAssert.AreEqual(
                new byte[] { (byte)'/', (byte)'v', 0, 0, (byte)',', 0, 0, 0 }, bytes));
        }

        [UnityTest]
        public IEnumerator Action_PadsTextToAMultipleOfFourBytes()
        {
            UdpClient receiver = Receiver();
            OscSendAction action = Action("/abc", OscSendAction.ValueType.Text);
            action.textValue = "hi";
            action.Execute();

            // "/abc" is 4 characters, so it needs a whole extra zero word; "hi" fits in one word.
            yield return Datagram(receiver, bytes =>
            {
                Assert.AreEqual(8 + 4 + 4, bytes.Length);
                Assert.AreEqual("/abc", Encoding.ASCII.GetString(bytes, 0, 4));
                Assert.AreEqual("hi", Encoding.ASCII.GetString(bytes, 12, 2));
            });
        }

        [UnityTest]
        public IEnumerator Action_RunsInAZoneLikeAnyOther()
        {
            // Nothing in Whenever knows about OSC: the Action is one more item in the zone's list.
            UdpClient receiver = Receiver();
            var go = new GameObject("Zone");
            m_Created.Add(go);
            var watcher = go.AddComponent<ConditionWatcher>();
            var switchOn = go.AddComponent<OscTestSwitch>();
            var send = go.AddComponent<OscSendAction>();
            send.port = m_Port;
            send.address = "/zone";
            watcher.Conditions.Add(switchOn);
            watcher.Actions.Add(send);
            yield return null;

            switchOn.met = true;
            yield return Datagram(receiver, bytes => StringAssert.StartsWith("/zone", Encoding.ASCII.GetString(bytes)));
        }

        [Test]
        public void Action_WarnsAboutAWrongSetup()
        {
            OscSendAction action = Action("/x", OscSendAction.ValueType.None);
            string message;
            Assert.IsFalse(action.TryGetValidationWarning(out message), "the defaults are fine");

            action.host = " ";
            Assert.IsTrue(action.TryGetValidationWarning(out message));
            StringAssert.Contains("Host", message);
            action.host = "127.0.0.1";

            action.port = 0;
            Assert.IsTrue(action.TryGetValidationWarning(out message));
            StringAssert.Contains("Port", message);
            action.port = 9000;

            action.address = "no-slash";
            Assert.IsTrue(action.TryGetValidationWarning(out message));
            StringAssert.Contains("slash", message);
        }

        [Test]
        public void Action_ASendThatCannotBeDoneIsAWarningNotAnException()
        {
            OscSendAction action = Action("/x", OscSendAction.ValueType.None);
            action.port = 70000;

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[OSC\] Can't send"));
            Assert.DoesNotThrow(() => action.Execute());
            Assert.DoesNotThrow(() => action.Execute(), "and it warns only once");
        }

        // ---- The Condition ----------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Condition_FollowsTheLatestValue()
        {
            OscMessageCondition condition = Condition("/level");
            OscSendAction send = Action("/level", OscSendAction.ValueType.Float);
            Assert.IsFalse(condition.Evaluate(), "nothing received yet");

            yield return Send(send, 0.2f);
            Assert.IsFalse(condition.Evaluate());

            yield return Send(send, 0.9f);
            Assert.IsTrue(condition.Evaluate());
            Assert.IsTrue(condition.Evaluate(), "stays met while the value stays");

            yield return Send(send, 0.1f);
            Assert.IsFalse(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_UsesTheOperatorAndTheThreshold()
        {
            OscMessageCondition condition = Condition("/level");
            condition.operatorValue = ComparisonOperator.EqualTo;
            condition.threshold = 3f;
            OscSendAction send = Action("/level", OscSendAction.ValueType.Int);

            send.intValue = 3;
            send.Execute();
            yield return Settle();
            Assert.IsTrue(condition.Evaluate(), "an int value is compared too");

            send.intValue = 4;
            send.Execute();
            yield return Settle();
            Assert.IsFalse(condition.Evaluate());

            condition.operatorValue = ComparisonOperator.LessThan;
            send.valueType = OscSendAction.ValueType.Float;
            yield return Send(send, 2.5f);
            Assert.IsTrue(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_OnlyLooksAtItsOwnAddress()
        {
            OscMessageCondition condition = Condition("/mine");
            OscSendAction send = Action("/yours", OscSendAction.ValueType.Float);

            yield return Send(send, 1f);
            Assert.IsFalse(condition.Evaluate());

            send.address = "/Mine";
            yield return Send(send, 1f);
            Assert.IsFalse(condition.Evaluate(), "case matters");

            send.address = "/mine";
            yield return Send(send, 1f);
            Assert.IsTrue(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_ABriefPressIsNotMissed()
        {
            // A button that goes 1 then 0 between two frames: the value is 0 by the time the Condition looks, but
            // the press happened and counts once.
            OscMessageCondition condition = Condition("/button");
            OscSendAction send = Action("/button", OscSendAction.ValueType.Float);

            send.floatValue = 1f;
            send.Execute();
            send.floatValue = 0f;
            send.Execute();
            yield return Settle();

            Assert.IsTrue(condition.Evaluate(), "the press");
            Assert.IsFalse(condition.Evaluate(), "and then it is over");
        }

        [UnityTest]
        public IEnumerator Condition_UnderstandsBoolsAndABareMessage()
        {
            OscMessageCondition condition = Condition("/b");
            OscSendAction send = Action("/b", OscSendAction.ValueType.Bool);

            send.boolValue = true;
            send.Execute();
            yield return Settle();
            Assert.IsTrue(condition.Evaluate(), "true counts as 1");

            send.boolValue = false;
            send.Execute();
            yield return Settle();
            Assert.IsFalse(condition.Evaluate(), "false counts as 0");

            send.valueType = OscSendAction.ValueType.None;
            send.Execute();
            yield return Settle();
            Assert.IsTrue(condition.Evaluate(), "a message with no value counts as 1");
        }

        [UnityTest]
        public IEnumerator Condition_TextIsNotANumber()
        {
            OscMessageCondition condition = Condition("/name");
            OscSendAction send = Action("/name", OscSendAction.ValueType.Text);
            send.textValue = "hello";
            send.Execute();
            yield return Settle();
            Assert.IsFalse(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_ReadsWhatAnotherProgramSends()
        {
            // TouchDesigner, an Arduino: anything that sends a datagram to the port. Here, by hand: a bundle with two
            // messages (a float, then an int), the way a software that groups its messages would.
            OscMessageCondition condition = Condition("/second");
            byte[] first = Message("/first", ",f", 0x3F, 0x00, 0x00, 0x00);
            byte[] second = Message("/second", ",i", 0, 0, 0, 7);
            var bundle = new List<byte>(Encoding.ASCII.GetBytes("#bundle\0"));
            bundle.AddRange(new byte[8]); // time tag: now
            foreach (byte[] element in new[] { first, second })
            {
                bundle.AddRange(new byte[] { 0, 0, 0, (byte)element.Length });
                bundle.AddRange(element);
            }

            var outside = new UdpClient();
            m_Clients.Add(outside);
            outside.Send(bundle.ToArray(), bundle.Count, "127.0.0.1", m_Port);
            yield return Settle();

            Assert.IsTrue(condition.Evaluate(), "7 > 0.5");
        }

        [UnityTest]
        public IEnumerator Condition_IgnoresWhatIsNotOsc()
        {
            OscMessageCondition condition = Condition("/x");
            var outside = new UdpClient();
            m_Clients.Add(outside);
            byte[] text = Encoding.ASCII.GetBytes("hello there");
            outside.Send(text, text.Length, "127.0.0.1", m_Port);
            byte[] cut = Message("/x", ",f", 0x3F, 0x80, 0x00, 0x00);
            outside.Send(cut, cut.Length - 2, "127.0.0.1", m_Port); // cut short
            outside.Send(new byte[0], 0, "127.0.0.1", m_Port);
            yield return Settle();

            Assert.IsFalse(condition.Evaluate());
            Assert.IsFalse(condition.TryGetValidationWarning(out string _), "and the port keeps working");
        }

        [UnityTest]
        public IEnumerator Condition_TwoOnTheSamePortShareIt()
        {
            OscMessageCondition one = Condition("/one");
            OscMessageCondition two = Condition("/two");
            OscSendAction send = Action("/two", OscSendAction.ValueType.Float);
            yield return Send(send, 1f);

            Assert.IsFalse(one.Evaluate());
            Assert.IsTrue(two.Evaluate());
            Assert.IsFalse(one.TryGetValidationWarning(out string _));

            // The port stays open until the last one goes.
            UnityEngine.Object.DestroyImmediate(one.gameObject);
            send.address = "/two";
            yield return Send(send, 0.1f);
            Assert.IsFalse(two.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_AnOccupiedPortIsReportedNotThrown()
        {
            var occupant = new UdpClient(m_Port);
            m_Clients.Add(occupant);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[OSC\].*already used"));
            OscMessageCondition condition = Condition("/x");

            Assert.IsFalse(condition.Evaluate());
            Assert.IsTrue(condition.TryGetValidationWarning(out string message));
            StringAssert.Contains("already used", message);
            yield break;
        }

        [Test]
        public void Condition_GivesItsPortBackWhenDestroyed()
        {
            OscMessageCondition condition = Condition("/x");
            UnityEngine.Object.DestroyImmediate(condition.gameObject);

            // The port is free again, so a new socket can take it.
            m_Clients.Add(new UdpClient(m_Port));
        }

        [UnityTest]
        public IEnumerator Condition_NotInvertsIt()
        {
            // Invert is applied by the zone, so the Condition itself needs nothing to support it.
            var go = new GameObject("Watcher");
            m_Created.Add(go);
            var watcher = go.AddComponent<ConditionWatcher>();
            var condition = go.AddComponent<OscMessageCondition>();
            condition.port = m_Port;
            condition.Invert = true;
            watcher.Conditions.Add(condition);
            var flag = go.AddComponent<OscTestFlag>();
            watcher.Actions.Add(flag);

            // Nothing received = not met = inverted: it fires.
            yield return null;
            yield return null;
            Assert.IsTrue(flag.ran);
        }

        [Test]
        public void Condition_WarnsAboutAWrongSetup()
        {
            OscMessageCondition condition = new GameObject("Condition").AddComponent<OscMessageCondition>();
            m_Created.Add(condition.gameObject);
            string message;
            Assert.IsFalse(condition.TryGetValidationWarning(out message), "the defaults are fine");

            condition.address = "level";
            Assert.IsTrue(condition.TryGetValidationWarning(out message));
            StringAssert.Contains("slash", message);
            condition.address = "/level";

            condition.port = 70000;
            Assert.IsTrue(condition.TryGetValidationWarning(out message));
            StringAssert.Contains("Port", message);
        }

        // ---- The scene --------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Scene_TheLampFollowsMessagesFromOutside()
        {
            yield return LoadScene();
            Renderer lamp = GameObject.Find("Lamp").GetComponent<Renderer>();
            Assert.AreEqual("OSC Off", Name(lamp));

            // What TouchDesigner would do: a float to the port the scene listens on.
            var outside = new UdpClient();
            m_Clients.Add(outside);
            byte[] on = Message("/whenever/button", ",f", 0x3F, 0x80, 0, 0);
            outside.Send(on, on.Length, "127.0.0.1", 9001);
            yield return WaitUntil(() => Name(lamp) == "OSC Lamp On");

            byte[] off = Message("/whenever/button", ",f", 0, 0, 0, 0);
            outside.Send(off, off.Length, "127.0.0.1", 9001);
            yield return WaitUntil(() => Name(lamp) == "OSC Off");

            byte[] other = Message("/whenever/other", ",f", 0x3F, 0x80, 0, 0);
            outside.Send(other, other.Length, "127.0.0.1", 9001);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.AreEqual("OSC Off", Name(lamp), "another address does not light it");
        }

        [UnityTest]
        public IEnumerator Scene_HoldingSpaceLightsTheLampThroughTheNetwork()
        {
            var settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSettings saved = InputSystem.settings;
            InputSystem.settings = settings;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            try
            {
                yield return LoadScene();
                Renderer pad = GameObject.Find("Pad").GetComponent<Renderer>();
                Renderer lamp = GameObject.Find("Lamp").GetComponent<Renderer>();
                Assert.AreEqual("OSC Off", Name(pad));
                Assert.AreEqual("OSC Off", Name(lamp));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return WaitUntil(() => Name(lamp) == "OSC Lamp On");
                Assert.AreEqual("OSC Pad On", Name(pad), "the pad is lit while Space is held");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return WaitUntil(() => Name(lamp) == "OSC Off");
                Assert.AreEqual("OSC Off", Name(pad));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (saved != null) InputSystem.settings = saved;
            }
        }

        [UnityTest]
        public IEnumerator Scene_EveryConditionAndActionIsSetUp()
        {
            yield return LoadScene();
            var watchers = UnityEngine.Object.FindObjectsByType<ConditionWatcher>(FindObjectsSortMode.None);
            Assert.AreEqual(2, watchers.Length);

            foreach (ConditionWatcher watcher in watchers)
            {
                foreach (ConditionBase condition in watcher.Conditions)
                {
                    Assert.IsFalse(condition.TryGetValidationWarning(out string message), watcher.name + ": " + message);
                }

                foreach (ActionBase action in watcher.Actions.Concat(watcher.ExitActions))
                {
                    Assert.IsFalse(action.TryGetValidationWarning(out string message), watcher.name + ": " + message);
                }
            }
        }

        // ---- Helpers ----------------------------------------------------------------------------------

        private IEnumerator LoadScene()
        {
            LogAssert.ignoreFailingMessages = true;
#if UNITY_EDITOR
            string scene = AssetDatabase.FindAssets("OSC t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith("/OSC/OSC.unity"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LogAssert.ignoreFailingMessages = false;
            yield return null;

            // Port 9001 taken by another program on this computer: the lamp can't listen, so the test can't run.
            foreach (ConditionWatcher watcher in UnityEngine.Object.FindObjectsByType<ConditionWatcher>(FindObjectsSortMode.None))
            {
                foreach (ConditionBase condition in watcher.Conditions)
                {
                    if (condition.TryGetValidationWarning(out string message) && message.Contains("already used")) Assert.Inconclusive(message);
                }
            }
        }

        private static string Name(Renderer renderer)
        {
            string name = renderer.sharedMaterial.name;
            int instance = name.IndexOf(" (Instance)", StringComparison.Ordinal);
            return instance >= 0 ? name.Substring(0, instance) : name;
        }

        /// <summary>An Action aimed at this test's port.</summary>
        private OscSendAction Action(string address, OscSendAction.ValueType type)
        {
            var go = new GameObject("Sender");
            m_Created.Add(go);
            var action = go.AddComponent<OscSendAction>();
            action.port = m_Port;
            action.address = address;
            action.valueType = type;
            return action;
        }

        /// <summary>A Condition listening on this test's port. OnAwake is what the zone calls at the start.</summary>
        private OscMessageCondition Condition(string address)
        {
            var go = new GameObject("Condition");
            m_Created.Add(go);
            var condition = go.AddComponent<OscMessageCondition>();
            condition.port = m_Port;
            condition.address = address;
            condition.OnAwake();
            return condition;
        }

        private UdpClient Receiver()
        {
            var client = new UdpClient(new IPEndPoint(IPAddress.Loopback, m_Port));
            m_Clients.Add(client);
            return client;
        }

        private IEnumerator Send(OscSendAction action, float value)
        {
            action.floatValue = value;
            action.Execute();
            yield return Settle();
        }

        /// <summary>Waits for a datagram and hands its bytes to the check.</summary>
        private static IEnumerator Datagram(UdpClient receiver, Action<byte[]> check)
        {
            float until = Time.realtimeSinceStartup + 3f;
            while (receiver.Available == 0 && Time.realtimeSinceStartup < until) yield return null;
            if (receiver.Available == 0 && Time.realtimeSinceStartup >= until) Assert.Fail("nothing arrived");

            IPEndPoint from = null;
            check(receiver.Receive(ref from));
        }

        /// <summary>A short wait, long enough for a datagram sent to this computer to be there.</summary>
        private static IEnumerator Settle() => new WaitForSecondsRealtime(0.05f);

        private static IEnumerator WaitUntil(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 3f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(done(), "it never happened");
        }

        /// <summary>A hand-made OSC message: address, type tags, then the bytes of the value.</summary>
        private static byte[] Message(string address, string tags, params byte[] value)
        {
            var bytes = new List<byte>();
            foreach (string text in new[] { address, tags })
            {
                bytes.AddRange(Encoding.ASCII.GetBytes(text));
                do bytes.Add(0); while (bytes.Count % 4 != 0);
            }

            bytes.AddRange(value);
            return bytes.ToArray();
        }
    }

    /// <summary>A Condition that is met when a test says so.</summary>
    public sealed class OscTestSwitch : ConditionBase
    {
        public bool met;
        public override bool Evaluate() => met;
    }

    /// <summary>An Action that notes it ran.</summary>
    public sealed class OscTestFlag : ActionBase
    {
        public bool ran;
        public override void Execute() => ran = true;
    }
}
