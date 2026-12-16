// Tests of the OSC sample (Samples~/OSC): the codec, the sender and listener over a real UDP socket on this
// computer, the Action and the Condition, and the OSC scene played end to end - the pad sends, the network card
// carries it, the lamp lights. Same setup as ShowcaseTests: copy this folder into the project's Assets, import the
// OSC sample, then run the Play Mode tests.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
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
        private readonly List<OscListener> m_Listeners = new List<OscListener>();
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
            foreach (OscListener listener in m_Listeners) listener.Release();
            foreach (UdpClient client in m_Clients) client.Close();
            m_Created.Clear();
            m_Listeners.Clear();
            m_Clients.Clear();
        }

        // ---- The codec --------------------------------------------------------------------------------

        [Test]
        public void Codec_EncodesAFloatTheWayTheSpecSaysItShould()
        {
            // "/a" and ",f" are each padded with zeros to 4 bytes; 1.0f is 3F 80 00 00, big endian.
            byte[] expected = { (byte)'/', (byte)'a', 0, 0, (byte)',', (byte)'f', 0, 0, 0x3F, 0x80, 0, 0 };
            CollectionAssert.AreEqual(expected, OscCodec.Encode("/a", 1f));
        }

        [Test]
        public void Codec_PadsTextToAMultipleOfFourBytes()
        {
            // "/abc" is 4 characters, so it needs a whole extra zero word; "hi" fits in one word.
            byte[] bytes = OscCodec.Encode("/abc", "hi");
            Assert.AreEqual(0, bytes.Length % 4);
            Assert.AreEqual(8 + 4 + 4, bytes.Length); // "/abc\0\0\0\0" + ",s\0\0" + "hi\0\0"
        }

        [Test]
        public void Codec_ReadsBackWhatItWrote()
        {
            byte[] bytes = OscCodec.Encode("/mix", 7, 0.25f, "hello", true, false, -3);
            var read = new List<OscMessage>();

            Assert.AreEqual(1, OscCodec.Decode(bytes, bytes.Length, read));
            Assert.AreEqual("/mix", read[0].Address);
            CollectionAssert.AreEqual(new object[] { 7, 0.25f, "hello", true, false, -3 }, read[0].Arguments);
        }

        [Test]
        public void Codec_ReadsAMessageWithNoValue()
        {
            byte[] bytes = OscCodec.Encode("/bang");
            var read = new List<OscMessage>();

            Assert.AreEqual(1, OscCodec.Decode(bytes, bytes.Length, read));
            Assert.AreEqual(0, read[0].Arguments.Length);
        }

        [Test]
        public void Codec_OpensABundle()
        {
            byte[] one = OscCodec.Encode("/one", 1);
            byte[] two = OscCodec.Encode("/two", 2f);
            var bundle = new List<byte>();
            bundle.AddRange(new byte[] { (byte)'#', (byte)'b', (byte)'u', (byte)'n', (byte)'d', (byte)'l', (byte)'e', 0 });
            bundle.AddRange(new byte[8]); // time tag: now
            foreach (byte[] element in new[] { one, two })
            {
                bundle.AddRange(new byte[] { 0, 0, 0, (byte)element.Length });
                bundle.AddRange(element);
            }

            var read = new List<OscMessage>();
            Assert.AreEqual(2, OscCodec.Decode(bundle.ToArray(), bundle.Count, read));
            Assert.AreEqual("/one", read[0].Address);
            Assert.AreEqual("/two", read[1].Address);
        }

        [Test]
        public void Codec_IgnoresWhatIsNotOsc()
        {
            var read = new List<OscMessage>();
            byte[] text = System.Text.Encoding.ASCII.GetBytes("hello there");
            Assert.AreEqual(0, OscCodec.Decode(text, text.Length, read), "no slash, no address");
            Assert.AreEqual(0, OscCodec.Decode(new byte[0], 0, read));

            byte[] cut = OscCodec.Encode("/mix", 1, 2.5f);
            Assert.AreEqual(0, OscCodec.Decode(cut, cut.Length - 2, read), "a message cut short is dropped");
        }

        [Test]
        public void Codec_RefusesAValueOscCannotCarry()
        {
            Assert.Throws<ArgumentException>(() => OscCodec.Encode("/x", 1.5d));
        }

        [Test]
        public void Message_ReadsItsFirstValueAsANumber()
        {
            float value;
            Assert.IsTrue(new OscMessage("/a", 3).TryGetNumber(out value));
            Assert.AreEqual(3f, value);
            Assert.IsTrue(new OscMessage("/a", true).TryGetNumber(out value));
            Assert.AreEqual(1f, value);
            Assert.IsTrue(new OscMessage("/a", false).TryGetNumber(out value));
            Assert.AreEqual(0f, value);
            Assert.IsTrue(new OscMessage("/a").TryGetNumber(out value), "a bare message counts as 1");
            Assert.AreEqual(1f, value);
            Assert.IsFalse(new OscMessage("/a", "text").TryGetNumber(out value));
        }

        // ---- The network ------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Network_SenderAndListenerTalkOverUdp()
        {
            OscListener listener = Listen(m_Port);

            Assert.IsTrue(OscSender.Send("127.0.0.1", m_Port, new OscMessage("/hello", 42, "world")));
            yield return WaitForMessages(listener, 1);

            OscMessage message = listener.History.Last();
            Assert.AreEqual("/hello", message.Address);
            CollectionAssert.AreEqual(new object[] { 42, "world" }, message.Arguments);
            Assert.AreEqual(1, message.Serial);
        }

        [UnityTest]
        public IEnumerator Network_TwoUsersOfAPortShareOneListener()
        {
            OscListener first = Listen(m_Port);
            OscListener second = Listen(m_Port);
            Assert.AreSame(first, second);

            OscSender.Send("127.0.0.1", m_Port, new OscMessage("/shared"));
            yield return WaitForMessages(first, 1);
            Assert.AreEqual(1, second.History.Count);

            // The port stays open until the last user lets go.
            second.Release();
            m_Listeners.Remove(second);
            OscSender.Send("127.0.0.1", m_Port, new OscMessage("/still-open"));
            yield return WaitForMessages(first, 2);
        }

        [Test]
        public void Network_AnOccupiedPortIsReportedNotThrown()
        {
            var occupant = new UdpClient(m_Port);
            m_Clients.Add(occupant);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[OSC\].*already used"));
            OscListener listener = Listen(m_Port);

            StringAssert.Contains("already used", listener.Error);
            Assert.DoesNotThrow(() => listener.Poll());
        }

        [UnityTest]
        public IEnumerator Network_ReadsWhatAnotherProgramSends()
        {
            // TouchDesigner, an Arduino: anything that sends a datagram to the port.
            OscListener listener = Listen(m_Port);
            var other = new UdpClient();
            m_Clients.Add(other);
            byte[] bytes = OscCodec.Encode("/from/outside", 0.5f);
            other.Send(bytes, bytes.Length, "127.0.0.1", m_Port);

            yield return WaitForMessages(listener, 1);
            Assert.AreEqual("/from/outside", listener.History[0].Address);
        }

        // ---- The Action -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Action_SendsEachKindOfValue()
        {
            OscListener listener = Listen(m_Port);
            OscSendAction action = new GameObject("Sender").AddComponent<OscSendAction>();
            m_Created.Add(action.gameObject);
            action.port = m_Port;
            action.address = "/value";

            action.valueType = OscSendAction.ValueType.Float; action.floatValue = 0.75f; action.Execute();
            action.valueType = OscSendAction.ValueType.Int; action.intValue = 12; action.Execute();
            action.valueType = OscSendAction.ValueType.Bool; action.boolValue = true; action.Execute();
            action.valueType = OscSendAction.ValueType.Text; action.textValue = "go"; action.Execute();
            action.valueType = OscSendAction.ValueType.None; action.Execute();
            yield return WaitForMessages(listener, 5);

            CollectionAssert.AreEqual(new object[] { 0.75f }, listener.History[0].Arguments);
            CollectionAssert.AreEqual(new object[] { 12 }, listener.History[1].Arguments);
            CollectionAssert.AreEqual(new object[] { true }, listener.History[2].Arguments);
            CollectionAssert.AreEqual(new object[] { "go" }, listener.History[3].Arguments);
            Assert.AreEqual(0, listener.History[4].Arguments.Length);
        }

        [UnityTest]
        public IEnumerator Action_RunsInAZoneLikeAnyOther()
        {
            // Nothing in Whenever knows about OSC: the Action is one more item in the zone's list.
            OscListener listener = Listen(m_Port);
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
            yield return WaitForMessages(listener, 1);
            Assert.AreEqual("/zone", listener.History[0].Address);
        }

        [Test]
        public void Action_WarnsAboutAWrongSetup()
        {
            OscSendAction action = new GameObject("Sender").AddComponent<OscSendAction>();
            m_Created.Add(action.gameObject);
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
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[OSC\] Can't send"));
            Assert.IsFalse(OscSender.Send("127.0.0.1", 70000, new OscMessage("/x")), "no such port");
        }

        // ---- The Condition ----------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Condition_FollowsTheLatestValue()
        {
            OscMessageCondition condition = Condition("/level");
            condition.operatorValue = ComparisonOperator.GreaterThan;
            condition.threshold = 0.5f;

            Assert.IsFalse(condition.Evaluate(), "nothing received yet");

            yield return Send("/level", 0.2f);
            Assert.IsFalse(condition.Evaluate());

            yield return Send("/level", 0.9f);
            Assert.IsTrue(condition.Evaluate());
            Assert.IsTrue(condition.Evaluate(), "stays met while the value stays");

            yield return Send("/level", 0.1f);
            Assert.IsFalse(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_UsesTheOperatorAndTheThreshold()
        {
            OscMessageCondition condition = Condition("/level");
            condition.operatorValue = ComparisonOperator.EqualTo;
            condition.threshold = 3f;

            yield return Send("/level", 3);
            Assert.IsTrue(condition.Evaluate(), "an int value is compared too");

            yield return Send("/level", 4);
            Assert.IsFalse(condition.Evaluate());

            condition.operatorValue = ComparisonOperator.LessThan;
            yield return Send("/level", 2.5f);
            Assert.IsTrue(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_OnlyLooksAtItsOwnAddress()
        {
            OscMessageCondition condition = Condition("/mine");

            yield return Send("/yours", 1f);
            Assert.IsFalse(condition.Evaluate());

            yield return Send("/Mine", 1f);
            Assert.IsFalse(condition.Evaluate(), "case matters");

            yield return Send("/mine", 1f);
            Assert.IsTrue(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_ABriefPressIsNotMissed()
        {
            // A button that goes 1 then 0 between two frames: the value is 0 by the time the Condition looks, but
            // the press happened and counts once.
            OscMessageCondition condition = Condition("/button");
            OscListener listener = m_Listeners[0];

            OscSender.Send("127.0.0.1", m_Port, new OscMessage("/button", 1f));
            OscSender.Send("127.0.0.1", m_Port, new OscMessage("/button", 0f));
            yield return WaitForMessages(listener, 2);

            Assert.IsTrue(condition.Evaluate(), "the press");
            Assert.IsFalse(condition.Evaluate(), "and then it is over");
        }

        [UnityTest]
        public IEnumerator Condition_AMessageWithNoValueCountsAsOne()
        {
            OscMessageCondition condition = Condition("/bang");
            yield return Send("/bang");
            Assert.IsTrue(condition.Evaluate());
        }

        [UnityTest]
        public IEnumerator Condition_TextIsNotANumber()
        {
            OscMessageCondition condition = Condition("/name");
            yield return Send("/name", "hello");
            Assert.IsFalse(condition.Evaluate());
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
            condition.address = "/level";
            condition.Invert = true;
            watcher.Conditions.Add(condition);
            var flag = go.AddComponent<OscTestFlag>();
            watcher.Actions.Add(flag);
            yield return null;

            // Nothing received = not met = inverted: it fires.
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

        [Test]
        public void Condition_GivesItsPortBackWhenDestroyed()
        {
            OscMessageCondition condition = Condition("/x");
            OscListener listener = m_Listeners[0];
            listener.Release(); // the test's own claim; the Condition still holds one
            m_Listeners.Clear();
            UnityEngine.Object.DestroyImmediate(condition.gameObject);

            // The port is free again, so a new socket can take it.
            var again = new UdpClient(m_Port);
            m_Clients.Add(again);
        }

        // ---- The scene --------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Scene_TheLampFollowsMessagesFromOutside()
        {
            yield return LoadScene();
            OscMonitor monitor = UnityEngine.Object.FindFirstObjectByType<OscMonitor>();
            if (monitor.Text.Contains("already used")) Assert.Inconclusive("Port 9001 is used by another program.");
            Renderer lamp = GameObject.Find("Lamp").GetComponent<Renderer>();
            Assert.AreEqual("OSC Off", Name(lamp));

            // What TouchDesigner would do: a float to the port the scene listens on.
            var outside = new UdpClient();
            m_Clients.Add(outside);
            yield return Datagram(outside, OscCodec.Encode("/whenever/button", 1f));
            Assert.AreEqual("OSC Lamp On", Name(lamp));
            StringAssert.Contains("/whenever/button 1", monitor.Text);

            yield return Datagram(outside, OscCodec.Encode("/whenever/button", 0f));
            Assert.AreEqual("OSC Off", Name(lamp));

            yield return Datagram(outside, OscCodec.Encode("/whenever/other", 1f));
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
                OscMonitor monitor = UnityEngine.Object.FindFirstObjectByType<OscMonitor>();
                if (monitor.Text.Contains("already used")) Assert.Inconclusive("Port 9001 is used by another program.");
                Renderer pad = GameObject.Find("Pad").GetComponent<Renderer>();
                Renderer lamp = GameObject.Find("Lamp").GetComponent<Renderer>();
                Assert.AreEqual("OSC Off", Name(pad));
                Assert.AreEqual("OSC Off", Name(lamp));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return WaitUntil(() => Name(lamp) == "OSC Lamp On");
                Assert.AreEqual("OSC Pad On", Name(pad), "the pad is lit while Space is held");
                yield return WaitUntil(() => monitor.Text.Contains("/whenever/button 1"));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return WaitUntil(() => Name(lamp) == "OSC Off");
                Assert.AreEqual("OSC Off", Name(pad));
                yield return WaitUntil(() => monitor.Text.Contains("/whenever/button 0"));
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
        }

        private static string Name(Renderer renderer)
        {
            string name = renderer.sharedMaterial.name;
            int instance = name.IndexOf(" (Instance)", StringComparison.Ordinal);
            return instance >= 0 ? name.Substring(0, instance) : name;
        }

        private OscListener Listen(int port)
        {
            OscListener listener = OscListener.Acquire(port);
            m_Listeners.Add(listener);
            return listener;
        }

        /// <summary>A Condition in a watcher-less object, listening on this test's port. OnAwake is what the zone calls at the start.</summary>
        private OscMessageCondition Condition(string address)
        {
            var go = new GameObject("Condition");
            m_Created.Add(go);
            var condition = go.AddComponent<OscMessageCondition>();
            condition.port = m_Port;
            condition.address = address;
            condition.OnAwake();
            // The test's own claim on the port, to know when a datagram has arrived.
            Listen(m_Port);
            return condition;
        }

        /// <summary>Sends to this test's port and waits until it has arrived.</summary>
        private IEnumerator Send(string address, params object[] values)
        {
            OscListener listener = m_Listeners[0];
            long before = listener.Serial;
            OscSender.Send("127.0.0.1", m_Port, new OscMessage(address, values));
            yield return WaitForMessages(listener, before + 1);
        }

        private IEnumerator Datagram(UdpClient client, byte[] bytes)
        {
            client.Send(bytes, bytes.Length, "127.0.0.1", 9001);
            // The scene's watchers read the port in Update, and the lamp is then lit by the next one.
            for (int i = 0; i < 20; i++) yield return null;
        }

        private static IEnumerator WaitForMessages(OscListener listener, long total)
        {
            float until = Time.realtimeSinceStartup + 3f;
            while (listener.Serial < total && Time.realtimeSinceStartup < until)
            {
                listener.Poll();
                yield return null;
            }

            Assert.GreaterOrEqual(listener.Serial, total, "the message never arrived");
        }

        private static IEnumerator WaitUntil(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 3f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(done(), "it never happened");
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
